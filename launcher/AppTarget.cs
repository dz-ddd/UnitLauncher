using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Sequence;

/// <summary>Resolve the real client separately from a launcher stub and from hidden tray processes.</summary>
internal sealed class AppTarget
{
    readonly Destination _app;
    readonly string _folder;
    public readonly string PathToExe;

    // Prefer the stable client entry point even if a running child lives in a versioned directory.
    public AppTarget(Profile profile)
    {
        _app=profile.App;
        if (_app.Folder==null)
        {
            return;
        }
        string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string folder=Path.Combine(local,_app.Folder);
        string exe=_app.Name+".exe";
        PathToExe=profile.Override ?? Path.Combine(folder,exe);
        if (profile.Override==null && !File.Exists(PathToExe))
        {
            string shared=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),_app.Name,exe);
            if (File.Exists(shared))
            {
                PathToExe=shared;
            }
        }
        if (!Path.IsPathRooted(PathToExe) || !string.Equals(Path.GetFileName(PathToExe),exe,StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("请指定 "+exe+" 的完整路径。");
        }
        _folder=Path.GetDirectoryName(PathToExe);
    }

    // A missing installation can still be previewed in the editor.
    public void CheckInstalled()
    {
        if (PathToExe!=null && !File.Exists(PathToExe))
        {
            throw new FileNotFoundException("没有找到 "+PathToExe+"。请在启动台中选择实际安装位置。",PathToExe);
        }
    }

    // One activation request for a cold application or a tray-only client.
    public void Start()
    {
        if (_app.IsStore)
        {
            Desktop.Launch();
            return;
        }
        using var process=Process.Start(new ProcessStartInfo(PathToExe)
        {
            UseShellExecute=true,
            WorkingDirectory=_folder,
            WindowStyle=ProcessWindowStyle.Normal
        });
    }

    // Windows login is never a request to spawn Explorer or alter the shell.
    public IntPtr Find()
    {
        if (_app.IsLogin)
        {
            return Native.FindWindow("Shell_TrayWnd",null);
        }
        if (_app.IsStore)
        {
            return Desktop.FindWindow();
        }

        IntPtr best=IntPtr.Zero;
        long area=0;
        Native.EnumWindows((window,_) =>
        {
            long size=Native.ClientSize(window);
            if (size>area && Owns(window))
            {
                area=size;
                best=window;
            }
            return true;
        },IntPtr.Zero);
        return best;
    }

    // Match by executable path, including Google's app-<version> subdirectory.
    public bool Owns(IntPtr window)
    {
        if (_app.IsStore)
        {
            return window!=IntPtr.Zero && window==Desktop.FindWindow();
        }
        string image=Native.Image(window);
        if (string.Equals(image,PathToExe,StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        if (_app.Id!="gemini" || !string.Equals(Path.GetFileName(image),"Gemini.exe",StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
        string folder=Path.GetDirectoryName(image);
        return Path.GetFileName(folder).StartsWith("app-",StringComparison.OrdinalIgnoreCase)
            && string.Equals(Path.GetDirectoryName(folder),_folder,StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>Small Win32 boundary for passive window discovery. No process injection or UI scraping.</summary>
internal static class Native
{
    internal delegate bool Visitor(IntPtr hwnd,IntPtr state);
    [StructLayout(LayoutKind.Sequential)]
    struct Bounds { public int Left,Top,Right,Bottom; }

    [DllImport("user32.dll")] internal static extern bool EnumWindows(Visitor visitor,IntPtr state);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern IntPtr FindWindow(string type,string title);
    [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Bounds r);
    [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr h,out uint id);
    [DllImport("user32.dll")] internal static extern IntPtr GetWindow(IntPtr h,uint cmd);
    [DllImport("user32.dll")] internal static extern int GetWindowLongW(IntPtr h,int index);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int key,out int value,int size);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access,bool inherit,uint id);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr p,uint flags,StringBuilder path,ref int length);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessageTimeout(
        IntPtr h,uint message,IntPtr w,IntPtr l,uint flags,uint timeout,out IntPtr result);

    // A background window can still be on screen. DWM cloaks windows on other virtual desktops.
    internal static bool Displayed(IntPtr h) => h!=IntPtr.Zero && IsWindowVisible(h) && !IsIconic(h)
        && DwmGetWindowAttribute(h,14,out int cloak,4)==0 && cloak==0;

    // Ignore invisible, owned, system-cloaked and small utility windows. Keep minimized clients restorable.
    internal static long ClientSize(IntPtr h)
    {
        if (!IsWindowVisible(h) || GetWindow(h,4)!=IntPtr.Zero || (GetWindowLongW(h,-20)&0x80)!=0)
        {
            return 0;
        }
        if (DwmGetWindowAttribute(h,14,out int cloak,4)==0 && cloak!=0)
        {
            return 0;
        }
        if (IsIconic(h))
        {
            return 1;
        }
        if (!GetWindowRect(h,out Bounds rect))
        {
            return 0;
        }
        int w=rect.Right-rect.Left, height=rect.Bottom-rect.Top;
        return w<360 || height<250 ? 0:(long)w*height;
    }

    // Other windows may belong to protected processes or close while being enumerated.
    internal static string Image(IntPtr h)
    {
        GetWindowThreadProcessId(h,out uint id);
        var handle=OpenProcess(0x1000,false,id);
        if (handle==IntPtr.Zero)
        {
            return null;
        }
        try
        {
            var path=new StringBuilder(1024);
            int length=path.Capacity;
            return QueryFullProcessImageName(handle,0,path,ref length) ? path.ToString():null;
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    // WM_NULL only tests responsiveness. It cannot certify that remote content has finished loading.
    internal static bool Responding(IntPtr h) => h!=IntPtr.Zero && !IsIconic(h)
        && SendMessageTimeout(h,0,IntPtr.Zero,IntPtr.Zero,2,45,out _)!=IntPtr.Zero;
}

/// <summary>Readiness requires a continuous run of responsive probes against the same handle.</summary>
internal sealed class Stability
{
    IntPtr _last;
    double _since;

    // A hidden, replaced, or hung client starts a fresh observation interval.
    public bool Sample(IntPtr handle, bool responsive, double now)
    {
        if (!responsive || handle!=_last)
        {
            _since=now;
            _last=responsive ? handle:IntPtr.Zero;
            return false;
        }
        return now-_since>=.48;
    }
}

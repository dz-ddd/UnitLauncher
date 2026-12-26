using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Forms;
using System.ComponentModel;
using System.IO;

namespace Sequence;

internal static class Desktop
{
    // This ID comes from Get-StartApps. It is stable across Store package version updates.
    const string AppId = "OpenAI.Codex_2p2nqsd0c76g0!App";

    [ComImport, Guid("2E941141-7F97-4756-BA1D-9DECDE894A3D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IApplicationActivationManager
    {
        void ActivateApplication([MarshalAs(UnmanagedType.LPWStr)] string application,
            [MarshalAs(UnmanagedType.LPWStr)] string arguments, uint options, out uint processId);
    }
    [ComImport, Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C")]
    class ApplicationActivationManager { }

    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, ExactSpelling=true)]
    static extern int GetApplicationUserModelId(IntPtr handle, ref int size, StringBuilder id);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr window, int action);
    [DllImport("user32.dll",SetLastError=true)]
    static extern bool SetWindowPos(IntPtr window, IntPtr order, int x, int y, int w, int h, uint flags);

    public static IntPtr FindWindow()
    {
        foreach(var app in Process.GetProcessesByName("ChatGPT"))
        {
            using (app)
            {
                var window=app.MainWindowHandle;
                if(window==IntPtr.Zero) continue;
                // Verify package identity before bringing any same-named process to the front.
                var id=new StringBuilder(160);
                int n=id.Capacity;
                if(GetApplicationUserModelId(app.Handle,ref n,id)==0 && id.ToString()==AppId)
                    return window;
            }
        }
        return IntPtr.Zero;
    }

    public static void Launch()
    {
        var manager=(IApplicationActivationManager)new ApplicationActivationManager();
        manager.ActivateApplication(AppId,null,0,out _);
    }

    public static void CreateShortcut(string directory)
    {
        string home=AppDomain.CurrentDomain.BaseDirectory;
        string target=Path.Combine(home,"ChatGPT.EVA.exe");
        string path=Path.Combine(directory,"ChatGPT · EVA 启动.lnk");
        if(!File.Exists(target)) throw new FileNotFoundException("请把两个程序放在同一个目录。",target);
        // Never replace an existing shortcut, including one created by the user.
        if(File.Exists(path)) throw new IOException("已有同名快捷方式，未覆盖。\n"+path);
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
        dynamic link=shell.CreateShortcut(path);
        link.TargetPath=target;
        link.WorkingDirectory=home;
        link.IconLocation=target+",0";
        link.Description="播放同期启动动画并打开 ChatGPT";
        link.Save();
    }

    public static bool Focus(IntPtr window)
    {
        if(IsIconic(window)) ShowWindowAsync(window,9); // SW_RESTORE
        return SetForegroundWindow(window);
    }

    public static void Fit(Window overlay, IntPtr target)
    {
        var screen=target!=IntPtr.Zero ? Screen.FromHandle(target) : Screen.FromPoint(Cursor.Position);
        var b=screen.Bounds;
        // Use device pixels so an off-primary 150% monitor is covered too.
        if(!SetWindowPos(new WindowInteropHelper(overlay).Handle,new IntPtr(-1),
            b.Left,b.Top,b.Width,b.Height,0x0010))
            throw new Win32Exception(Marshal.GetLastWin32Error(),"无法将启动动画放到显示器 "+screen.DeviceName);
    }
}

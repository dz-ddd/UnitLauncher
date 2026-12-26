using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;

namespace Sequence;

/// <summary>One non-interactive frame per desktop session. Never attaches code or input to a client.</summary>
internal sealed class ArmorHost : Window
{
    const string Instance=@"Local\UnitLauncher.GptFrame";
    static readonly string State=Path.Combine(Program.Folder,"gpt-hud.txt");
    static readonly string InteriorState=Path.Combine(Program.Folder,"gpt-interior.txt");
    static readonly string Executable=typeof(ArmorHost).Assembly.Location;
    internal static string Selected => File.Exists(State) ? File.ReadAllText(State).Trim():string.Empty;
    readonly ArmorFrame _frame=new();
    readonly DispatcherTimer _timer=new(DispatcherPriority.Background);
    readonly IntPtr _handle;
    IntPtr _client;
    DateTime _nextScan,_modified,_nextConfig;
    WindowMotion _motion;
    int _second=-1;
    bool _portrait;

    [StructLayout(LayoutKind.Sequential)]
    struct Bounds { public int Left,Top,Right,Bottom; }
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd,int key,out Bounds rect,int size);
    [DllImport("user32.dll",SetLastError=true)] static extern int SetWindowLongW(IntPtr hwnd,int key,int value);

    // Set styles on our window alone. Layered + transparent forwards all mouse input to the desktop.
    internal ArmorHost()
    {
        Title="机甲启动台 · GPT HUD";
        WindowStyle=WindowStyle.None;
        ResizeMode=ResizeMode.NoResize;
        AllowsTransparency=true;
        Background=Brushes.Transparent;
        ShowInTaskbar=false;
        ShowActivated=false;
        Focusable=false;
        IsHitTestVisible=false;
        Topmost=false;
        Width=Height=1;
        Content=_frame;
        _handle=new WindowInteropHelper(this).EnsureHandle();
        const int extended=-20,passThrough=0x20,noActivate=0x08000000,toolWindow=0x80;
        int flags=Native.GetWindowLongW(_handle,extended)|passThrough|noActivate|toolWindow;
        SetWindowLongW(_handle,extended,flags);
        if ((Native.GetWindowLongW(_handle,extended)&flags)!=flags)
        {
            throw new Win32Exception("无法启用鼠标穿透，已取消装甲显示。");
        }
        _timer.Tick+=Observe;
        _timer.Interval=TimeSpan.FromMilliseconds(16);
        Closed+=(_,_)=>ReleaseMotion();
    }

    // A command line can select only a validated local template, never a path.
    internal static InterfaceTheme Resolve(string target,string id)
    {
        var issues=new List<string>();
        var choices=InterfaceTheme.Scan(target,issues,InterfaceTheme.BuiltIn,InterfaceTheme.Personal);
        return choices.FirstOrDefault(t=>t.Id==id) ??
            throw new InvalidDataException("找不到界面主题 "+id+"\n"+string.Join("\n",issues));
    }

    // Write the ID atomically. No system startup entry or client setting is changed.
    internal static void Select(InterfaceTheme theme)
    {
        if (theme!=null && (!theme.IsGpt || theme.Hud==null))
        {
            throw new ArgumentException("请选择带 HUD 的 ChatGPT 主题。");
        }
        string temp=State+"."+Guid.NewGuid().ToString("N");
        File.WriteAllText(temp,theme?.Id??string.Empty);
        if (File.Exists(State)) File.Replace(temp,State,null);
        else File.Move(temp,State);
    }

    // The frame outlives the picker and can follow a normal restart of ChatGPT.
    internal static void Resume()
    {
        if (Selected.Length==0) return;
        if (Mutex.TryOpenExisting(Instance,out var running))
        {
            running.Dispose();
            return;
        }
        using var child=Process.Start(new ProcessStartInfo(Executable,"--hud") { UseShellExecute=false });
    }

    // Run an independent tray controller. Closing the HUD never closes the underlying app.
    internal static int Run(Application app)
    {
        using var instance=new Mutex(true,Instance,out bool first);
        if (!first || Selected.Length==0) return 0;
        var host=new ArmorHost();
        using var icon=Drawing.Icon.ExtractAssociatedIcon(Executable);
        using var menu=new Forms.ContextMenuStrip();
        using var tray=new Forms.NotifyIcon { Icon=icon,Text="机甲启动台 · GPT HUD",ContextMenuStrip=menu };
        void Settings(object sender,EventArgs e)
        {
            using var panel=Process.Start(Executable,"--themes gpt");
        }
        menu.Items.Add("GPT 界面主题",null,Settings);
        var interior=new Forms.ToolStripMenuItem("显示窗口内装饰") {
            CheckOnClick=true,
            Checked=!File.Exists(InteriorState) || File.ReadAllText(InteriorState).Trim()!="off"
        };
        host._frame.EnableInterior(interior.Checked);
        interior.CheckedChanged+=(_,_)=>{
            host._frame.EnableInterior(interior.Checked);
            try { File.WriteAllText(InteriorState,interior.Checked ? "on":"off"); }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException)
            {
                tray.ShowBalloonTip(3000,"机甲启动台","本次切换已生效，无法保存偏好。",Forms.ToolTipIcon.Warning);
            }
        };
        menu.Items.Add(interior);
        menu.Items.Add("关闭装甲 HUD",null,(_,_)=>Select(null));
        tray.DoubleClick+=Settings;
        tray.Visible=true;
        host._timer.Start();
        try
        {
            return app.Run();
        }
        finally
        {
            host._timer.Stop();
            host._motion?.Dispose();
            tray.Visible=false;
        }
    }

    // Reserve only free space in the work area. Move the portrait to the left when the right is tight.
    internal static Thickness Rails(Drawing.Rectangle window,Drawing.Rectangle work,double dpi,bool portrait)
    {
        double left=Math.Max(0,(window.Left-work.Left)/dpi);
        double right=Math.Max(0,(work.Right-window.Right)/dpi);
        var rails=new Thickness(Math.Min(27,left),window.Top-work.Top>=36*dpi ? 36:0,
            Math.Min(27,right),work.Bottom-window.Bottom>=22*dpi ? 22:0);
        if (!portrait || window.Height/dpi<350 || Math.Max(left,right)<162) return rails;
        double span=Math.Min(242,Math.Max(170,window.Height/dpi*.3));
        if (right>=162) rails.Right=Math.Min(span,right);
        else rails.Left=Math.Min(span,left);
        return rails;
    }

    // Keep the verified window across focus changes. Only rediscover a hidden or replaced client.
    void Observe(object sender,EventArgs e)
    {
        var now=DateTime.UtcNow;
        if (now>=_nextConfig)
        {
            _nextConfig=now.AddMilliseconds(700);
            var changed=File.GetLastWriteTimeUtc(State);
            if (_modified!=changed)
            {
                var id=Selected;
                if (id.Length==0)
                {
                    _timer.Stop();
                    Application.Current.Shutdown();
                    return;
                }
                var theme=Resolve("gpt",id);
                if (theme.Hud==null) throw new InvalidDataException("此模板已移除 hud，请更换主题。");
                _frame.SetTheme(theme);
                _portrait=theme.Artwork!=null || theme.Hud.Portrait=="asuka";
                _modified=changed;
                ReleaseMotion();
            }
        }
        if (now>=_nextScan && (_client==IntPtr.Zero || !Native.IsWindowVisible(_client)))
        {
            _nextScan=now.AddMilliseconds(650);
            Track(Desktop.FindWindow());
            return;
        }
        Follow();
    }

    internal void Track(IntPtr client)
    {
        if (_client!=client)
        {
            ReleaseMotion();
            _client=client;
        }
        Follow();
    }

    // The event path avoids process discovery, theme I/O and WPF layout on ordinary moves.
    void Follow()
    {
        if (_motion!=null && !_motion.SameTarget) _client=IntPtr.Zero;
        if (!Native.Displayed(_client))
        {
            Conceal();
            return;
        }
        _motion??=new WindowMotion(_client,_handle,Follow);
        if (IsVisible && !_motion.MatchLayer())
        {
            Conceal();
            return;
        }
        var interval=TimeSpan.FromMilliseconds(_motion.Available && !_motion.Moving ? 90:16);
        if (_timer.Interval!=interval) _timer.Interval=interval;
        if (_motion.Translate(out var raw,out var scale)) return;
        if (raw.IsEmpty || DwmGetWindowAttribute(_client,9,out var b,16)!=0)
        {
            Conceal();
            return;
        }
        double dpi=scale/96.0;
        var client=Drawing.Rectangle.FromLTRB(b.Left,b.Top,b.Right,b.Bottom);
        if (dpi<=0 || client.Width<340*dpi || client.Height<220*dpi)
        {
            Conceal();
            return;
        }
        var work=Forms.Screen.FromHandle(_client).WorkingArea;
        var rails=Rails(client,work,dpi,_portrait);
        int Px(double dip) => (int)Math.Round(dip*dpi);
        var pos=Drawing.Rectangle.FromLTRB(b.Left-Px(rails.Left),b.Top-Px(rails.Top),
            b.Right+Px(rails.Right),b.Bottom+Px(rails.Bottom));
        _frame.SetRails(rails);
        if (!IsVisible)
        {
            Show();
            if (!_motion.MatchLayer())
            {
                Conceal();
                return;
            }
        }
        _motion.Place(raw,scale,pos);
        var now=DateTime.UtcNow;
        if (_second!=now.Second && rails.Bottom>0)
        {
            _second=now.Second;
            _frame.InvalidateVisual();
        }
    }

    void ReleaseMotion()
    {
        _motion?.Dispose();
        _motion=null;
    }

    // A minimized, hidden, cloaked or closed client must not leave a detached frame.
    void Conceal()
    {
        ReleaseMotion();
        if (IsVisible) Hide();
        _timer.Interval=TimeSpan.FromMilliseconds(100);
    }
}

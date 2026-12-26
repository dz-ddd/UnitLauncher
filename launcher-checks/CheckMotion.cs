using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Rectangle=System.Drawing.Rectangle;

namespace Sequence;

internal static partial class Checks
{
    [StructLayout(LayoutKind.Sequential)]
    struct MotionBounds { public int L,T,R,B; }
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd,out MotionBounds b);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd,IntPtr order,int x,int y,int w,int h,uint flags);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd,int command);

    static Window Sample() => new() {
            AllowsTransparency=true, WindowStyle=WindowStyle.None, ShowInTaskbar=false, ShowActivated=false,
            ResizeMode=ResizeMode.NoResize, IsHitTestVisible=false, Opacity=0, Width=400, Height=260, Left=140, Top=180
    };

    // Use the production HUD against our own inactive windows, never the user's client.
    static void CheckLayers()
    {
        var client=Sample();
        var cover=Sample();
        var hud=new ArmorHost { Opacity=0 };
        try
        {
            client.Show();
            cover.Show();
            var source=new WindowInteropHelper(client).Handle;
            var other=new WindowInteropHelper(cover).Handle;
            var frame=new WindowInteropHelper(hud).Handle;
            const uint previous=3;
            const uint zOnly=0x13; // No size, move or activation
            bool Above(IntPtr a,IntPtr b)
            {
                bool result=false;
                Native.EnumWindows((h,_)=>{
                    if (h==a) result=true;
                    return h!=a && h!=b;
                },IntPtr.Zero);
                return result;
            }
            bool Paired() => Native.IsWindowVisible(frame) && Native.GetWindow(source,previous)==frame;
            bool Normal() => (Native.GetWindowLongW(frame,-20)&8)==0;
            SetWindowPos(source,IntPtr.Zero,0,0,0,0,zOnly);
            SetWindowPos(other,IntPtr.Zero,0,0,0,0,zOnly);
            hud.Track(source);
            Require(Desktop.GetForegroundWindow()!=source && Paired() && Normal() && Above(other,frame),
                "inactive HUD above client and behind covering window");
            SetWindowPos(source,IntPtr.Zero,0,0,0,0,zOnly);
            hud.Track(source);
            Require(Paired() && Above(frame,other),"restore HUD order without moving the client");
            SetWindowPos(other,frame,0,0,0,0,zOnly);
            hud.Track(source);
            Require(Paired() && Above(other,frame),"interposed window remains above HUD");
            SetWindowPos(source,IntPtr.Zero,105,108,756,540,0x14);
            hud.Track(source);
            Require(Paired() && Normal() && Above(other,frame),"background resize preserves order");
            ShowWindow(source,7); // SW_SHOWMINNOACTIVE
            hud.Track(source);
            Require(!hud.IsVisible,"minimize hides HUD");
            ShowWindow(source,4); // SW_SHOWNOACTIVATE
            hud.Track(source);
            Require(Paired() && Normal(),"restore without focus reattaches HUD");
            client.Hide();
            hud.Track(source);
            Require(!hud.IsVisible,"hidden client hides HUD");
            client.Show();
            hud.Track(source);
            Require(Paired(),"reshow restores HUD");
            hud.Track(IntPtr.Zero);
            Require(!hud.IsVisible,"detach hides HUD");
        }
        finally
        {
            hud.Close();
            cover.Close();
            client.Close();
        }
    }

    // Two transparent test windows. No user input and no interaction with installed applications.
    static void CheckMotion()
    {
        var client=Sample();
        var shell=Sample();
        client.Show();
        shell.Show();
        try
        {
            var source=new WindowInteropHelper(client).Handle;
            var overlay=new WindowInteropHelper(shell).Handle;
            var response=new List<double>();
            var watch=new Stopwatch();
            DispatcherFrame loop=null;
            WindowMotion follow=null;
            int resized=0;
            void Track()
            {
                if (!follow.Translate(out var raw,out var dpi))
                {
                    resized++;
                    follow.Place(raw,dpi,Rectangle.FromLTRB(raw.Left-25,raw.Top-30,raw.Right+170,raw.Bottom+18));
                }
                if (loop==null) return;
                response.Add(watch.Elapsed.TotalMilliseconds);
                loop.Continue=false;
            }
            using var tracker=new WindowMotion(source,overlay,Track);
            follow=tracker;
            Require(follow.Available,"scoped window location notifications");
            Track();
            int aligned=0;
            const int steps=60;
            for (int i=0;i<steps;i++)
            {
                int x=180+(i<30 ? i:59-i)*11,y=155+i*2;
                var limit=new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(250) };
                loop=new DispatcherFrame();
                limit.Tick+=(_,_)=>loop.Continue=false;
                limit.Start();
                watch.Restart();
                if (!SetWindowPos(source,IntPtr.Zero,x,y,i<30 ? 420:460,260,0x14))
                    throw new InvalidOperationException("Test window placement");
                Dispatcher.PushFrame(loop);
                limit.Stop();
                loop=null;
                if (GetWindowRect(source,out var c) && GetWindowRect(overlay,out var o) &&
                    c.L-o.L==25 && c.T-o.T==30 && o.R-c.R==170 && o.B-c.B==18) aligned++;
            }
            Require(aligned==steps && response.Count==steps,"bidirectional movement and resize alignment");
            Require(resized<=5,"no repeated layout on translation");
            response.Sort();
            Console.WriteLine($"Position matches {aligned}/{steps}, full placements={resized}, median={response[steps/2]:F2}ms, p95={response[(int)(steps*.95)-1]:F2}ms");
        }
        finally
        {
            shell.Close();
            client.Close();
        }
    }
}

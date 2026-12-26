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

    // Two transparent test windows. No user input and no interaction with installed applications.
    static void CheckMotion()
    {
        static Window Sample() => new() {
            AllowsTransparency=true, WindowStyle=WindowStyle.None, ShowInTaskbar=false, ShowActivated=false,
            ResizeMode=ResizeMode.NoResize, IsHitTestVisible=false, Opacity=0, Width=400, Height=260, Left=140, Top=180
        };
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

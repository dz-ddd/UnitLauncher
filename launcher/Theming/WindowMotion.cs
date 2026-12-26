using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Rectangle=System.Drawing.Rectangle;

namespace Sequence;

/// <summary>Follow just one top-level window. All notifications run in the launcher's own message loop.</summary>
internal sealed class WindowMotion : IDisposable
{
    const uint MoveStart=0x000A, MoveEnd=0x000B, Location=0x800B;
    const uint NoSize=1, KeepOrder=4, NoActivate=16, KeepOwner=0x200;
    readonly IntPtr _target,_frame,_location,_drag;
    readonly EventHandlerProc _handler;
    readonly Dispatcher _dispatcher=Dispatcher.CurrentDispatcher;
    readonly Action _update;
    DispatcherOperation _pending;
    Rectangle _raw,_position;
    uint _dpi;
    bool _disposed,_dragging;
    long _lastMotion;

    [StructLayout(LayoutKind.Sequential)]
    struct Bounds { public int L,T,R,B; }
    delegate void EventHandlerProc(IntPtr hook,uint kind,IntPtr hwnd,int obj,int child,uint thread,uint time);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint process);
    [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint first,uint last,IntPtr module,
        EventHandlerProc callback,uint process,uint thread,uint options);
    [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr hook);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd,out Bounds rect);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);
    [DllImport("user32.dll",SetLastError=true)] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);

    internal WindowMotion(IntPtr target,IntPtr frame,Action update)
    {
        _target=target;
        _frame=frame;
        _update=update;
        _handler=Signal;
        var thread=GetWindowThreadProcessId(target,out uint process);
        if (thread==0 || process==0) return;
        // WINEVENT_OUTOFCONTEXT. No DLL or code in the target, no cursor or keyboard access.
        _location=SetWinEventHook(Location,Location,IntPtr.Zero,_handler,process,thread,0);
        _drag=SetWinEventHook(MoveStart,MoveEnd,IntPtr.Zero,_handler,process,thread,0);
    }

    internal bool Available => _location!=IntPtr.Zero;
    internal bool Moving => _dragging || DateTime.UtcNow.Ticks<_lastMotion+TimeSpan.TicksPerMillisecond*90;

    // Collapse bursts and reentrant notifications. Read the current rectangle, never replay stale coordinates.
    void Signal(IntPtr hook,uint kind,IntPtr hwnd,int obj,int child,uint thread,uint time)
    {
        if (_disposed || hwnd!=_target || obj!=0 || child!=0) return;
        if (kind==MoveStart) _dragging=true;
        if (kind==MoveEnd)
        {
            _dragging=false;
            _lastMotion=0;
        }
        else _lastMotion=DateTime.UtcNow.Ticks;
        if (_pending!=null) return;
        _pending=_dispatcher.BeginInvoke(DispatcherPriority.Send,new Action(() =>
        {
            _pending=null;
            if (!_disposed) _update();
        }));
    }

    // During a drag the invisible resize borders stay constant. Apply the physical-pixel delta
    // directly to our already composed window. Recalculate side selection only when settled.
    internal bool Translate(out Rectangle raw,out uint dpi)
    {
        dpi=GetDpiForWindow(_target);
        raw=Rectangle.Empty;
        if (dpi==0 || !GetWindowRect(_target,out var b)) return false;
        raw=Rectangle.FromLTRB(b.L,b.T,b.R,b.B);
        if (_position.IsEmpty || raw.Size!=_raw.Size || dpi!=_dpi || !Moving) return false;
        var next=_position;
        next.Offset(raw.X-_raw.X,raw.Y-_raw.Y);
        Place(raw,dpi,next);
        return true;
    }

    internal void Place(Rectangle raw,uint dpi,Rectangle next)
    {
        if (_position!=next)
        {
            bool moveOnly=next.Size==_position.Size;
            uint flags=NoActivate|KeepOwner|(moveOnly ? NoSize|KeepOrder:0);
            if (!SetWindowPos(_frame,new IntPtr(-1),next.X,next.Y,next.Width,next.Height,flags))
                throw new Win32Exception(Marshal.GetLastWin32Error(),"无法定位装甲窗口");
            _position=next;
        }
        _raw=raw;
        _dpi=dpi;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed=true;
        _pending?.Abort();
        if (_location!=IntPtr.Zero) UnhookWinEvent(_location);
        if (_drag!=IntPtr.Zero) UnhookWinEvent(_drag);
    }
}

using System;
using System.Diagnostics;
using System.IO;
using System.Media;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using static System.Math;

namespace Sequence;

/// <summary>A real alpha cutout reveals the desktop or the window below, never a stored screenshot.</summary>
internal sealed class ScreenFilm : FrameworkElement
{
    readonly Film _art=new();
    readonly Profile _profile;
    double _time, _reveal;

    // An embedded preview starts on a representative action frame.
    public ScreenFilm(Profile profile)
    {
        _profile=profile;
        _time=profile.Skin.Poster;
        ClipToBounds=true;
    }

    // Scrubbing and real-time playback share the very same paths and clock units.
    public void Seek(double seconds,double reveal=0)
    {
        _time=seconds;
        _reveal=reveal;
        Opacity=1-reveal*reveal;
        InvalidateVisual();
    }

    // Cut the animated exit out of the original full-resolution composition.
    protected override void OnRender(DrawingContext dc)
    {
        Rect bounds=new(0,0,ActualWidth,ActualHeight);
        bool cut=_reveal>0 && _profile.Skin.Id!="red";
        if (cut)
        {
            dc.PushClip(Aperture(bounds,_profile.Skin.Id,_reveal));
        }
        _art.DrawFrame(dc,ActualWidth,ActualHeight,_profile,_time);
        if (cut)
        {
            dc.Pop();
        }
    }

    // Twin doors, a spherical lens and a lifting orbital horizon have different reveal silhouettes.
    internal static Geometry Aperture(Rect b,string id,double progress)
    {
        var shapes=new GeometryGroup { FillRule=FillRule.EvenOdd };
        shapes.Children.Add(new RectangleGeometry(b));
        double w=b.Width, h=b.Height;
        double r=Sqrt(w*w+h*h);
        double scale=Min(w/1600,h/900);
        Geometry opening=id switch
        {
            "lift" => new RectangleGeometry(new Rect(.5*w*(1-progress),-1,w*progress,h+2)),
            "twin" => new EllipseGeometry(new Point(.28*w,.5*h),.9*r*progress,.9*r*progress),
            "halo" => new EllipseGeometry(new Point(.5*w+(Film.HaloX-800)*scale,.5*h+(Film.HaloY-450)*scale),
                1.2*r*progress,.82*r*progress),
            _ => new EllipseGeometry(new Point(.5*w,.33*h),1.2*r*progress,.82*r*progress)
        };
        shapes.Children.Add(opening);
        return shapes;
    }
}

/// <summary>Full-screen, single-use transparent overlay. The target continues booting below it.</summary>
internal sealed class Playback : Window
{
    internal const double Fade=.64;
    const double ExtraWait=7, ClickWindow=2.4;
    readonly Profile _profile;
    readonly AppTarget _target;
    readonly ScreenFilm _screen;
    readonly Stopwatch _clock=new();
    readonly Stability _stable=new();
    readonly DispatcherTimer _probe=new() { Interval=TimeSpan.FromMilliseconds(145) };
    readonly DispatcherTimer _limit=new(DispatcherPriority.Normal);
    readonly SoundPlayer _sound;
    readonly IntPtr _initial;
    readonly double _holdAt;
    readonly bool _preview;
    readonly bool _client;
    readonly Border _prompt;
    readonly Action<string> _log;
    IntPtr _window;
    bool _ready, _activeOnce, _closing;
    readonly Action _onFirstFrame;
    IntPtr _overlay;
    bool _observedFocus;
    double _focusRequest=-1;
    double _fadeStart=-1, _last, _longest;
    int _frames;
    string _reason="closed";
    Task _start=Task.CompletedTask;
    public Exception Failure;
    public bool Switched;

    // The caller validates the executable before covering any part of the desktop.
    public Playback(Profile profile,bool preview,Action<string> log,IntPtr ownerScreen,Action onFirstFrame)
    {
        _profile=profile;
        _preview=preview;
        _log=log;
        _onFirstFrame=onFirstFrame;
        _target=new AppTarget(profile);
        _client=!preview && !profile.App.IsLogin;
        if (_client)
        {
            _target.CheckInstalled();
        }
        _initial=preview ? ownerScreen:_target.Find();
        _window=_initial;
        _ready=preview;
        _holdAt=(profile.Skin.Length-Fade)/profile.Rate;
        Title="机甲启动台 · "+profile.App.Name;
        WindowStyle=WindowStyle.None;
        ResizeMode=ResizeMode.NoResize;
        AllowsTransparency=true;
        Background=Brushes.Transparent;
        ShowInTaskbar=false;
        Topmost=true;
        Cursor=Cursors.None;
        _screen=new ScreenFilm(profile);
        _prompt=new Border
        {
            Background=new SolidColorBrush(Color.FromArgb(246,19,20,29)),
            BorderBrush=(Brush)new BrushConverter().ConvertFromInvariantString(profile.App.Color),
            BorderThickness=new Thickness(1), CornerRadius=new CornerRadius(6),
            Padding=new Thickness(26,12,26,12), Margin=new Thickness(0,0,0,46),
            VerticalAlignment=VerticalAlignment.Bottom, HorizontalAlignment=HorizontalAlignment.Center,
            Child=new TextBlock { Text="单击进入 "+profile.App.Name,FontSize=19,Foreground=Brushes.White },
            Visibility=Visibility.Collapsed
        };
        Content=new Grid { Children={ _screen,_prompt } };
        _screen.Seek(0);
        if (profile.Sound)
        {
            _sound=Audio(profile);
        }
        SourceInitialized+=(_,_)=>
        {
            _overlay=new WindowInteropHelper(this).Handle;
            Desktop.Fit(this,_initial==IntPtr.Zero ? ownerScreen:_initial);
        };
        ContentRendered+=Begin;
        PreviewMouseDown+=ClickFilm;
        PreviewKeyDown+=(_,e)=>
        {
            if (e.Key==Key.Escape || e.Key==Key.Space)
            {
                End("skip");
            }
        };
        _probe.Tick+=Probe;
        // Composition events can stop entirely during screen power transitions.
        _limit.Interval=TimeSpan.FromSeconds(profile.Skin.Length/profile.Rate+ExtraWait+ClickWindow+1);
        _limit.Tick+=(_,_)=>End("deadline");
        Loaded+=(_,_)=>_limit.Start();
        Closed+=Finish;
    }

    // All embedded clips are 48 kHz mono PCM16. Change the rate and byte rate together.
    internal static SoundPlayer Audio(Profile profile)
    {
        string file=profile.Skin.Id+".wav";
        using var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(file)
            ?? throw new FileNotFoundException("没有找到主题音效 "+file);
        using var buffer=new MemoryStream();
        stream.CopyTo(buffer);
        var bytes=buffer.ToArray();
        int rate=(int)Round(48000*profile.Rate);
        BitConverter.GetBytes(rate).CopyTo(bytes,24);
        BitConverter.GetBytes(rate*2).CopyTo(bytes,28);
        var audio=new SoundPlayer(new MemoryStream(bytes,false));
        audio.Load();
        return audio;
    }

    // Wait for the overlay's first frame before starting another application.
    void Begin(object sender,EventArgs e)
    {
        ContentRendered-=Begin;
        Activate();
        _activeOnce=Desktop.GetForegroundWindow()==_overlay;
        _onFirstFrame?.Invoke();
        _clock.Start();
        _sound?.Play();
        CompositionTarget.Rendering+=Frame;
        if (_client && _initial==IntPtr.Zero)
        {
            _start=Task.Run(_target.Start);
        }
        _probe.Start();
        _log($"start preview={_preview} initial={_initial} request={_client && _initial==IntPtr.Zero} size={ActualWidth}x{ActualHeight} overlay={_overlay} active={_activeOnce}");
    }

    // Observe a stable responsive top-level window. Do not steal focus back after an explicit switch.
    void Probe(object sender,EventArgs e)
    {
        if (_start.IsFaulted)
        {
            Failure=_start.Exception.GetBaseException();
            End("launch-error");
            return;
        }
        var active=Desktop.GetForegroundWindow();
        if (active==_overlay || (_client && active==_window && active!=IntPtr.Zero))
        {
            _activeOnce=true;
        }
        else if (_activeOnce && active!=IntPtr.Zero && (!_client || !_target.Owns(active)))
        {
            Switched=true;
            End("switched");
            return;
        }
        if (_fadeStart>=0 && _client && active==_window)
        {
            _observedFocus=true;
        }
        if (_preview || _fadeStart>=0)
        {
            return;
        }
        var next=_target.Find();
        if (next!=_window)
        {
            _focusRequest=-1;
            _prompt.Visibility=Visibility.Collapsed;
            Cursor=Cursors.None;
            if (next!=IntPtr.Zero)
            {
                Desktop.Fit(this,next);
            }
        }
        _window=next;
        if (_client && _window!=IntPtr.Zero && Native.IsIconic(_window))
        {
            Desktop.Focus(_window);
        }
        _ready=_stable.Sample(_window,Native.Responding(_window),_clock.Elapsed.TotalSeconds);
        // Keep Escape routed to this overlay until the actual transition.
        if (_client && active==_window && active!=IntPtr.Zero && _focusRequest<0)
        {
            Activate();
        }
    }

    // A genuine click supplies a foreground activation opportunity when background launch was denied.
    void ClickFilm(object sender,MouseButtonEventArgs e)
    {
        e.Handled=true;
        if (_prompt.IsVisible)
        {
            Desktop.Focus(_window);
            return;
        }
        End("skip");
    }

    // Wait for the observable foreground change, not just the return value of SetForegroundWindow.
    bool AwaitFocus(double now)
    {
        if (!_client || !_ready)
        {
            return false;
        }
        if (_focusRequest<0)
        {
            _focusRequest=now;
            if (Desktop.GetForegroundWindow()!=_window)
            {
                Desktop.Focus(_window);
            }
        }
        double waited=now-_focusRequest;
        if (Desktop.GetForegroundWindow()==_window || waited>=ClickWindow)
        {
            return false;
        }
        if (waited>.18 && !_prompt.IsVisible)
        {
            Cursor=Cursors.Hand;
            _prompt.Visibility=Visibility.Visible;
            _log("activation-pending");
        }
        return true;
    }

    // Continue the ambient motion during slow starts. Do not replay any audio cues.
    void Frame(object sender,EventArgs e)
    {
        double now=_clock.Elapsed.TotalSeconds;
        _frames++;
        _longest=Max(_longest,now-_last);
        _last=now;
        double t=now*_profile.Rate;
        if (now<_holdAt)
        {
            _screen.Seek(t);
            return;
        }
        if (_fadeStart<0)
        {
            if ((!_ready && now<_holdAt+ExtraWait) || AwaitFocus(now))
            {
                _screen.Seek(_profile.Skin.Length-Fade+.13*Sin((now-_holdAt)*2));
                return;
            }
            _prompt.Visibility=Visibility.Collapsed;
            _fadeStart=now;
            _observedFocus=_client && _window!=IntPtr.Zero && Desktop.GetForegroundWindow()==_window;
            _log(FormattableString.Invariant($"handoff at={now:F3} target={_window} ready={_ready} focus={_observedFocus} foreground={Desktop.GetForegroundWindow()}"));
        }
        double exit=(now-_fadeStart)*_profile.Rate;
        if (exit>=Fade)
        {
            End(!_ready ? "timeout":_client && !_observedFocus ? "background":"complete");
            return;
        }
        _screen.Seek(_profile.Skin.Length-Fade+exit,Film.Reveal(exit,Fade));
    }

    // Stop only this play session, leaving any activated client intact.
    void End(string reason)
    {
        if (_closing)
        {
            return;
        }
        _closing=true;
        _reason=reason;
        Close();
    }

    // Every path, including Alt+F4, detaches the static rendering event.
    void Finish(object sender,EventArgs e)
    {
        _clock.Stop();
        _probe.Stop();
        _limit.Stop();
        CompositionTarget.Rendering-=Frame;
        if (_sound!=null)
        {
            _sound.Stop();
            _sound.Stream.Dispose();
            _sound.Dispose();
        }
        _log(FormattableString.Invariant($"end={_reason} total={_clock.Elapsed.TotalSeconds:F3} frames={_frames} gap={_longest:F3} focusedDuringExit={_observedFocus}"));
    }

    // ShowDialog can restore its previous active window. Check final focus after its message loop exits.
    public void Run()
    {
        ShowDialog();
        if (Failure!=null)
        {
            throw new InvalidOperationException(_profile.App.Name+" 启动失败。",Failure);
        }
        _start.GetAwaiter().GetResult();
        if (_client && !Switched)
        {
            var handle=_target.Find();
            if ((_observedFocus || _reason=="skip") && handle!=IntPtr.Zero && Desktop.GetForegroundWindow()!=handle)
            {
                Desktop.Focus(handle);
            }
            _log($"return target={handle} foreground={Desktop.GetForegroundWindow()}");
        }
    }
}

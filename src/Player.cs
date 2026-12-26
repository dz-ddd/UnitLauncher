using System;
using System.Diagnostics;
using System.IO;
using System.Media;
using System.Reflection;
using System.Windows;
using System.Windows.Input;
using System.ComponentModel;
using System.Windows.Media;
using System.Windows.Threading;

namespace Sequence;

internal sealed class Surface : FrameworkElement
{
    readonly Film film;
    double time;
    public Surface(Film film) => this.film=film;
    public void Seek(double t)
    {
        time=t;
        InvalidateVisual();
    }
    protected override void OnRender(DrawingContext dc) =>
        film.Paint(dc,ActualWidth,ActualHeight,time);
}

internal sealed class Player : Window
{
    readonly Options options;
    readonly Surface surface;
    readonly Stopwatch clock=new();
    readonly SoundPlayer audio;
    readonly bool launching;
    readonly DispatcherTimer deadline = new(DispatcherPriority.Normal);
    readonly Action<string> report;
    bool switchedAway;
    bool activeAtStart;
    int frames;
    double last, maxGap;

    public Player(Options options, IntPtr target, bool launching, Action<string> report=null)
    {
        this.options=options;
        this.launching=launching;
        this.report=report;
        Title="ChatGPT · 同期启动";
        WindowStyle=WindowStyle.None;
        ResizeMode=ResizeMode.NoResize;
        ShowInTaskbar=false;
        AllowsTransparency=true;
        Background=Brushes.Transparent;
        Topmost=true;
        Cursor=Cursors.None;
        Content=surface=new Surface(options.Art);
        if(options.Sound) audio=PrepareAudio(options.Seconds);
        SourceInitialized+=(_,_)=>Desktop.Fit(this,target);
        ContentRendered+=Start;
        PreviewMouseDown+=(_,e)=>{ e.Handled=true; Close(); };
        PreviewKeyDown+=(_,e)=>{
            if (e.Key==Key.Escape || e.Key==Key.Space) Close();
        };
        // Render notifications can pause on session lock or when the monitor goes to sleep.
        deadline.Interval=TimeSpan.FromSeconds(options.Seconds+.25);
        deadline.Tick+=(_,_)=>Close();
        Loaded+=(_,_)=>deadline.Start();
        Closed+=Finish;
    }

    static SoundPlayer PrepareAudio(double seconds)
    {
        // The embedded clip is our own 48 kHz mono PCM16 WAV. Changing its two rate fields
        // keeps switch transients on the cue points even for a custom playback time.
        using var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("switch.wav");
        using var buffer=new MemoryStream();
        input.CopyTo(buffer);
        byte[] pcm=buffer.ToArray();
        int rate=(int)Math.Round(48000*Film.Duration/seconds);
        BitConverter.GetBytes(rate).CopyTo(pcm,24);
        BitConverter.GetBytes(rate*2).CopyTo(pcm,28);
        var player=new SoundPlayer(new MemoryStream(pcm,false));
        player.Load();
        return player;
    }

    void Start(object sender, EventArgs e)
    {
        ContentRendered-=Start;
        activeAtStart=Activate();
        clock.Start();
        audio?.Play();
        CompositionTarget.Rendering+=Tick;
    }

    void Tick(object sender, EventArgs e)
    {
        double now=clock.Elapsed.TotalSeconds;
        double t=now*Film.Duration/options.Seconds;
        if(t>=Film.Duration) { Close(); return; }
        maxGap=Math.Max(maxGap,now-last);
        last=now;
        frames++;
        surface.Seek(t);
        surface.Opacity=Film.Opacity(t);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if(e.Cancel) return;
        clock.Stop();
        if(!launching || switchedAway) return;
        // Request the handoff while our window still owns focus. Do not override a user switch.
        var target=Desktop.FindWindow();
        if (target==IntPtr.Zero) return; // A slow cold launch will present its own window later.
        bool accepted=IsActive && Desktop.Focus(target);
        Handoff=$", target={target}, requestAccepted={accepted}";
    }

    public string Handoff { get; private set; }="";

    void Finish(object sender, EventArgs e)
    {
        CompositionTarget.Rendering-=Tick;
        deadline.Stop();
        if(audio!=null)
        {
            audio.Stop();
            audio.Stream.Dispose();
            audio.Dispose();
        }
        report?.Invoke(FormattableString.Invariant($"playback={clock.Elapsed.TotalSeconds:F3}, frames={frames}, longestFrame={maxGap:F3}, dpi={VisualTreeHelper.GetDpi(surface).PixelsPerInchX}, size={ActualWidth}x{ActualHeight}, tier={RenderCapability.Tier>>16}, activeAtStart={activeAtStart}, switchedAway={switchedAway}"));
    }

    protected override void OnDeactivated(EventArgs e)
    {
        base.OnDeactivated(e);
        if(!clock.IsRunning) return;
        // Cold activation may put the new desktop window above us. Only re-activate for that window.
        Dispatcher.BeginInvoke(new Action(()=>{
            if(!clock.IsRunning || IsActive) return;
            IntPtr active=Desktop.GetForegroundWindow();
            if(launching && active!=IntPtr.Zero && active==Desktop.FindWindow())
            {
                Activate();
                return;
            }
            switchedAway=true;
            Close();
        }),DispatcherPriority.Background);
    }
}

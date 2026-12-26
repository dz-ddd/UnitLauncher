using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Windows.Input;
using System.Xml.Linq;

namespace Sequence;

/// <summary>Non-destructive checks using an isolated settings file and a throwaway shortcut.</summary>
internal static partial class Checks
{
    // Exercise the real buttons from inside the test application, with no synthetic OS input.
    static int Exercise(Destination target)
    {
        var app=new Application { ShutdownMode=ShutdownMode.OnExplicitShutdown };
        var profiles=Destination.All.Select(d=>new Profile(d) { Sound=false,Rate=1.5 }).ToArray();
        var hub=new Hub(profiles);
        int index=Array.IndexOf(Destination.All,target);
        var host=new AppTarget(profiles[index]);
        if (!target.IsLogin && host.Find()==IntPtr.Zero)
        {
            Console.WriteLine("Skipped. No existing window for "+target.Name);
            return 2;
        }
        hub.ContentRendered+=Start;
        void Start(object sender,EventArgs e)
        {
            hub.ContentRendered-=Start;
            hub.Dispatcher.BeginInvoke(new Action(()=>
            {
                ((RadioButton)hub.Targets.Children[index]).IsChecked=true;
                IntPtr handle=new WindowInteropHelper(hub).Handle;
                Console.WriteLine($"hub={handle} foreground={Desktop.GetForegroundWindow()}");
                if (target.IsLogin)
                {
                    var skip=new DispatcherTimer { Interval=TimeSpan.FromSeconds(1.2) };
                    skip.Tick+=(_,_) =>
                    {
                        skip.Stop();
                        var overlay=app.Windows.OfType<Playback>().Single();
                        var source=PresentationSource.FromVisual(overlay);
                        overlay.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,source,Environment.TickCount,Key.Escape)
                            { RoutedEvent=Keyboard.PreviewKeyDownEvent });
                    };
                    skip.Start();
                }
                hub.Primary.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Console.WriteLine($"hubVisible={hub.IsVisible} state={hub.WindowState} target={host.Find()} foreground={Desktop.GetForegroundWindow()}");
                hub.Close();
                app.Shutdown();
            }),DispatcherPriority.ApplicationIdle);
        }
        return app.Run(hub);
    }

    // Keep check failures visible to the command-line runner.
    static void Require(bool condition,string name)
    {
        if(!condition)
        {
            throw new InvalidOperationException("Failed "+name);
        }
        Console.WriteLine("PASS "+name);
    }

    // Exercise the application assembly that also ships as the standalone launcher.
    static void RunChecks()
    {
        var app=new Application();
        var dir=Directory.CreateDirectory(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"sandbox"));
        string xml=Path.Combine(dir.FullName,Guid.NewGuid()+".xml");
        var profiles=Profile.Load(xml);
        Require(string.Join(",",profiles.Select(p=>p.Skin.Unit))=="01,02,00,06","four independent defaults");
        var stable=new Stability();
        var a=new IntPtr(10);
        var b=new IntPtr(11);
        Require(!stable.Sample(a,true,0) && !stable.Sample(a,true,.3) && stable.Sample(a,true,.6)
            && !stable.Sample(b,true,.8) && !stable.Sample(b,false,1.3) && !stable.Sample(b,true,1.4)
            && stable.Sample(b,true,2),"handle change and hung client reset readiness");
        string shortcut=Path.Combine(dir.FullName,Guid.NewGuid()+".lnk");
        Shortcuts.SetLogin(shortcut,true);
        Require(Shortcuts.IsOurs(shortcut),"isolated login registration");
        bool protectedFile=false;
        try { Shortcuts.SetLogin(shortcut,true); }
        catch(IOException) { protectedFile=true; }
        Require(protectedFile,"refuse to overwrite existing shortcut");
        Shortcuts.SetLogin(shortcut,false);
        Require(!File.Exists(shortcut),"isolated login removal");
        var hub=new Hub(profiles);
        CheckInterfaces();
        foreach(var profile in profiles)
        {
            int i=Array.IndexOf(profiles,profile);
            ((RadioButton)hub.Targets.Children[i]).IsChecked=true;
            hub.Timeline.Value=profile.Skin.Poster;
            var element=(FrameworkElement)hub.Content;
            var size=new Size(1024,690);
            element.Measure(size);
            element.Arrange(new Rect(size));
            element.UpdateLayout();
            File.WriteAllBytes(Output+"hub-"+profile.App.Id+".png",
                Png(Bitmap(1024,690,d=>d.DrawRectangle(new VisualBrush(element),null,new Rect(size)))));
            Require(hub.SkinName.Text==profile.Skin.Name && hub.Monitor.ActualWidth==704,profile.App.Name+" selection and 16:9 layout");
            Require((hub.AppThemes.Visibility==Visibility.Visible)==(i==1 || i==3),profile.App.Name+" client theme visibility");
            var target=new AppTarget(profile);
            target.CheckInstalled();
            var handle=target.Find();
            Console.WriteLine($"{profile.App.Name} entry={target.PathToExe} hwnd={handle} responsive={Native.Responding(handle)}");
            var film=new Film();
            foreach(var theme in Theme.For(profile.App))
            {
                profile.Skin=theme;
                var visual=new DrawingVisual();
                for (int j=0;j<=Math.Round(theme.Length*60);j++)
                {
                    using var dc=visual.RenderOpen();
                    film.DrawFrame(dc,1920,1080,profile,j/60.0);
                }
                using var audio=Playback.Audio(profile);
                Require(audio.IsLoadCompleted && audio.Stream.Length==44+Math.Round(theme.Length*96000),
                    profile.App.Id+"/"+theme.Id+" complete timeline and PCM duration");
                if (theme.Id=="red")
                {
                    continue;
                }
                var area=new Rect(0,0,1920,1080);
                var clip=ScreenFilm.Aperture(area,theme.Id,1);
                Require(!clip.FillContains(new Point(20,20)) && !clip.FillContains(new Point(1900,1050)),
                    theme.Id+" final reveal");
                if (profile.App.Id=="antigravity" && theme.Id=="halo")
                {
                    foreach (var screen in new[]{new Size(1920,1080),new Size(3440,1440),new Size(1080,1920)})
                    {
                        var bounds=new Rect(screen);
                        var scale=Math.Min(screen.Width/1600,screen.Height/900);
                        var core=new Point(screen.Width/2+(Film.HaloX-800)*scale,screen.Height/2+(Film.HaloY-450)*scale);
                        var start=ScreenFilm.Aperture(bounds,"halo",.02);
                        var end=ScreenFilm.Aperture(bounds,"halo",1);
                        Require(!start.FillContains(core) && start.FillContains(new Point(24,24)) &&
                            !end.FillContains(new Point(1,screen.Height-1)) &&
                            !end.FillContains(new Point(screen.Width-1,1)),"halo core reveal "+screen);
                    }
                }
            }
        }
        Profile.Save(xml,profiles);
        profiles[2].Skin=Theme.All[0];
        profiles[2].Sound=false;
        profiles[2].Rate=1.25;
        Profile.Save(xml,profiles);
        var reloaded=Profile.Load(xml);
        Require(!reloaded[2].Sound && reloaded[2].Skin.Id=="lift" && reloaded[2].Rate==1.25
            && reloaded[3].Skin.Id=="halo" && reloaded[3].Sound,"persisted overrides stay per application");
        bool rejected=false;
        try { new Profile(profiles[0].App,XElement.Parse("<windows theme='red'/>")); }
        catch(InvalidDataException) { rejected=true; }
        Require(rejected,"GPT lettering restricted to ChatGPT");
        File.Delete(xml);
        hub.Close();
    }
}

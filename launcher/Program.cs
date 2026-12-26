using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;

namespace Sequence;

/// <summary>Common settings, preview and launch entry points for all applications.</summary>
internal static class Program
{
    public static readonly string Folder=Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"UnitLauncher");
    public static readonly string Config=Path.Combine(Folder,"profiles.xml");
    static readonly string Log=Path.Combine(Folder,"playback.log");

    // Each shortcut uses the same profile and executable as the graphical launcher.
    [STAThread]
    public static int Main(string[] args)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            var profiles=Profile.Load(Config);
            var app=new Application { ShutdownMode=ShutdownMode.OnExplicitShutdown };
            if (args.Length>0 && args[0]=="--hud")
            {
                if (args.Length==2)
                {
                    ArmorHost.Select(ArmorHost.Resolve("gpt",args[1]));
                }
                return ArmorHost.Run(app);
            }
            if (args.Length==1 && args[0]=="--hud-off")
            {
                ArmorHost.Select(null);
                return 0;
            }
            if (args.Length==2 && args[0]=="--install-antigravity")
            {
                ThemeFiles.Publish(ArmorHost.Resolve("antigravity",args[1]),NativeThemes.Plugins);
                return 0;
            }
            if (args.Length==0)
            {
                ArmorHost.Resume();
                app.ShutdownMode=ShutdownMode.OnMainWindowClose;
                return app.Run(new Hub(profiles));
            }
            if (args.Length==2 && args[0]=="--themes" && InterfaceTheme.Supports(args[1]))
            {
                if (args[1]=="gpt") ArmorHost.Resume();
                var client=profiles.Single(x=>x.App.Id==args[1]);
                app.ShutdownMode=ShutdownMode.OnMainWindowClose;
                return app.Run(new ThemeWindow(client) {
                    ShowInTaskbar=true,WindowStartupLocation=WindowStartupLocation.CenterScreen });
            }
            if (args.Length<2 || (args[0]!="--launch" && args[0]!="--preview"))
            {
                throw new ArgumentException("用法  UnitLauncher.exe [--launch | --preview] windows|gpt|gemini|antigravity [--mute]\n或  UnitLauncher.exe --themes gpt|antigravity");
            }
            var chosen=Destination.Parse(args[1]);
            var p=profiles.Single(x=>x.App==chosen);
            if (args.Contains("--mute"))
            {
                p.Sound=false;
            }
            Play(p,args[0]=="--preview",IntPtr.Zero);
            return 0;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.GetBaseException().Message,"机甲启动台",MessageBoxButton.OK,MessageBoxImage.Warning);
            return 1;
        }
    }

    // Protect the desktop from two overlapping full-screen clips, including from different shortcuts.
    public static void Play(Profile profile,bool preview,IntPtr owner,Action onFirstFrame=null)
    {
        using var mutex=new Mutex(true,@"Local\UnitLauncher.Film",out bool first);
        if (!first)
        {
            return;
        }
        void Write(string line)
        {
            string tag=profile.App.Id+"/"+profile.Skin.Id;
            File.AppendAllText(Log,$"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {tag} {line}\r\n");
        }
        var player=new Playback(profile,preview,Write,owner,onFirstFrame);
        player.Run();
        if (!preview && profile.App.Id=="gpt")
        {
            ArmorHost.Resume();
        }
    }
}

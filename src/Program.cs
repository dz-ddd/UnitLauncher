using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace Sequence;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        try
        {
            var app=new Application { ShutdownMode=ShutdownMode.OnExplicitShutdown };
            var options=Options.Load();
            if(Array.IndexOf(args,"--settings")>=0 || Path.GetFileNameWithoutExtension(Environment.GetCommandLineArgs()[0])=="预览与设置")
            {
                app.ShutdownMode=ShutdownMode.OnMainWindowClose;
                return app.Run(new Editor(options));
            }

            bool preview=Array.IndexOf(args,"--preview")>=0;
            bool diagnostics=Array.IndexOf(args,"--diagnose")>=0;
            using var mutex=new Mutex(true,@"Local\ChatGPT.EVA.Sequence",out var first);
            if(!first) return 0;
            if(Array.IndexOf(args,"--mute")>=0) options.Sound=false;
            var window=preview?IntPtr.Zero:Desktop.FindWindow();
            string log=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"playback.log");
            Action<string> record=null;
            if(diagnostics) record=details=>File.WriteAllText(log,$"preview={preview}, existing={window}, {details}");
            var player=new Player(options,window,!preview,record);
            Task activation=Task.CompletedTask;
            if(window!=IntPtr.Zero) Desktop.Focus(window);
            else if(!preview) activation=Task.Run(Desktop.Launch);
            player.ShowDialog();
            activation.GetAwaiter().GetResult();
            if(diagnostics) File.AppendAllText(log,$"{player.Handoff}, foreground={Desktop.GetForegroundWindow()}");
            return 0;
        }
        catch(Exception error)
        {
            MessageBox.Show("无法启动动画。请检查同目录下的 sequence.xml 和已安装的 ChatGPT 桌面版。\n\n"+
                error.GetBaseException().Message,"ChatGPT · 同期启动",MessageBoxButton.OK,MessageBoxImage.Error);
            return 1;
        }
    }
}

using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Sequence;

static class Verify
{
    static void Require(bool condition, string name)
    {
        if(!condition) throw new InvalidOperationException("Failed: "+name);
        Console.WriteLine("PASS "+name);
    }

    static void Snapshot(Editor editor, string path)
    {
        var root=(FrameworkElement)editor.Content;
        var size=new Size(editor.Width,editor.Height);
        root.Measure(size);
        root.Arrange(new Rect(size));
        root.UpdateLayout();
        var bitmap=new RenderTargetBitmap((int)size.Width,(int)size.Height,96,96,PixelFormats.Pbgra32);
        bitmap.Render(root);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using var output=File.Create(path);
        png.Save(output);
    }

    [STAThread]
    static int Main()
    {
        try { Run(); return 0; }
        catch(Exception error)
        {
            Console.WriteLine(error.GetBaseException().Message);
            Console.WriteLine(error.GetBaseException().StackTrace);
            return 1;
        }
    }
    static void Run()
    {
        var app=new Application();
        var original=new Options();
        var editor=new Editor(original);
        Directory.CreateDirectory("preview");
        Snapshot(editor,"preview/settings.png");
        Require(editor.Monitor.ActualWidth==592 && editor.Monitor.ActualHeight==333,"16:9 editor");
        editor.MainText.Text="";
        Snapshot(editor,"preview/empty.png");
        editor.MainText.Text="Terminal";
        editor.SmallText.Text="欢迎回来";
        editor.Unit.Text="X7";
        editor.Speed.Value=5.2;
        editor.Audio.IsChecked=false;
        ((RadioButton)editor.Swatches.Children[1]).IsChecked=true;
        editor.Timeline.Value=6.35;
        Snapshot(editor,"preview/custom.png");
        // This test writes only next to Verify.exe under tests/bin, never to the player directory.
        editor.Commit.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var actual=Options.Load();
        Require(actual.Art.Title=="Terminal" && actual.Art.Caption=="欢迎回来" && actual.Art.Unit=="X7","custom text");
        Require(actual.Art.Accent==Options.Palette[1] && actual.Seconds==5.2 && !actual.Sound,"color, speed and mute");
        actual.Art.Unit="X%";
        bool rejected=false;
        try { actual.Check(); } catch(ArgumentException) {rejected=true;}
        Require(rejected,"reject invalid unit");
        string trial=Directory.CreateDirectory(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
            "shortcut-"+Guid.NewGuid().ToString("N"))).FullName;
        Desktop.CreateShortcut(trial);
        Require(Directory.GetFiles(trial,"*.lnk").Length==1,"create isolated shortcut");
        bool preserved=false;
        try { Desktop.CreateShortcut(trial); } catch(IOException) {preserved=true;}
        Require(preserved,"do not overwrite shortcut");
        using(var input=new HwndSource(new HwndSourceParameters("Input test") { WindowStyle=0, Width=1, Height=1 }))
        {
            bool closed=false;
            var skip=new Player(new Options { Seconds=5.2 }, IntPtr.Zero,false);
            skip.Closed+=(_,_)=>closed=true;
            skip.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,input,0,Key.Escape)
                            { RoutedEvent=Keyboard.PreviewKeyDownEvent });
            Require(closed,"Esc closes player");
            var click=new Player(new Options { Sound=false }, IntPtr.Zero,false);
            closed=false;
            click.Closed+=(_,_)=>closed=true;
            click.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Left)
                             { RoutedEvent=Mouse.PreviewMouseDownEvent });
            Require(closed,"click closes player");
        }
        var film=new Film();
        var scene=new DrawingVisual();
        for(int i=0;i<=432;i++)
        {
            using var dc=scene.RenderOpen();
            film.Paint(dc,1920,1080,i/60.0);
        }
        Require(Film.Opacity(6.75)==1 && Film.Opacity(7.2)==0,"433 time samples and final fade");
        Console.WriteLine("Local ChatGPT HWND: "+Desktop.FindWindow());
    }
}

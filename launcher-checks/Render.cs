using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Sequence;

/// <summary>Exercises the production vector timeline without touching the user's startup items.</summary>
internal static partial class Checks
{
    const string Output = "preview/Units/";

    // Generate the icon once and keep the deterministic contact sheets separate from GPT exports.
    [STAThread]
    public static int Main(string[] args)
    {
        try
        {
            Directory.CreateDirectory(Output);
            if (args.Length==1 && args[0]=="motion")
            {
                var app=new Application { ShutdownMode=ShutdownMode.OnExplicitShutdown };
                CheckMotion();
                CheckLayers();
                app.Shutdown();
                return 0;
            }
            if (args.Length==2 && args[0]=="sheet")
            {
                Sheet(new Profile(Destination.Parse(args[1])));
                return 0;
            }
            if (args.Length==2 && args[0]=="export-ui")
            {
                ExportThemes(Path.GetFullPath(args[1]));
                return 0;
            }
            if (args.Length==1 && args[0]=="ui")
            {
                var app=new Application { ShutdownMode=ShutdownMode.OnExplicitShutdown };
                CheckInterfaces();
                app.Shutdown();
                return 0;
            }
            if (args.Length==2 && args[0]=="exercise")
            {
                return Exercise(Destination.Parse(args[1]));
            }
            if (args.Length==1 && args[0]=="test")
            {
                RunChecks();
                return 0;
            }
            if (args.Length==0)
            {
                Icon();
                foreach(var app in Destination.All)
                {
                    Sheet(new Profile(app));
                }
                return 0;
            }
            foreach(string id in args.Skip(1))
            {
                Export(args[0],new Profile(Destination.Parse(id)));
            }
            return 0;
        }
        catch(Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    // Render one WPF drawing at the requested native resolution.
    static BitmapSource Bitmap(int width,int height,Action<DrawingContext> draw)
    {
        var visual=new DrawingVisual();
        using(var d=visual.RenderOpen())
        {
            draw(d);
        }
        var result=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
        result.Render(visual);
        return result;
    }

    // Use lossless sampling for checking typography, seams and framing.
    static byte[] Png(BitmapSource image)
    {
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var memory=new MemoryStream();
        encoder.Save(memory);
        return memory.ToArray();
    }

    // Four distinct temporal samples at one third of a typical monitor size.
    static void Sheet(Profile p)
    {
        double[] cues={.73,p.Skin.Length*.27,p.Skin.Poster,p.Skin.Length-.92};
        var film=new Film();
        var bitmap=Bitmap(1440,810,d =>
        {
            for (int i=0;i<4;i++)
            {
                d.PushTransform(new TranslateTransform(720*(i%2),405*(i/2)));
                film.DrawFrame(d,720,405,p,cues[i]);
                d.Pop();
            }
        });
        File.WriteAllBytes(Output+p.App.Id+".png",Png(bitmap));
    }

    // Multi-resolution Win32 icon uses DPI-specific PNG frames.
    static void Icon()
    {
        int[] sizes={16,24,32,48,64,128,256};
        using var writer=new BinaryWriter(File.Create("launcher/unit.ico"));
        writer.Write((short)0);
        writer.Write((short)1);
        writer.Write((short)sizes.Length);
        int offset=6+16*sizes.Length;
        foreach(int size in sizes)
        {
            byte[] png=Png(Bitmap(size,size,d=>new Film().Icon(d,size)));
            writer.Write((byte)size);
            writer.Write((byte)size);
            writer.Write((short)0);
            writer.Write((short)1);
            writer.Write((short)32);
            writer.Write(png.Length);
            writer.Write(offset);
            var header=writer.BaseStream.Position;
            writer.BaseStream.Position=offset;
            writer.Write(png);
            offset+=png.Length;
            writer.BaseStream.Position=header;
        }
    }

    // Offline export contains no desktop pixels. It dissolves to black in place of the live reveal.
    static void Export(string ffmpeg,Profile p)
    {
        const int width=1920,height=1080,fps=60;
        var film=new Film();
        string wav=p.Skin.Id=="red" ? "src/switch.wav":"launcher/Sounds/"+p.Skin.Id+".wav";
        var options=new ProcessStartInfo(ffmpeg,
            "-v error -y -f rawvideo -pix_fmt bgra -s 1920x1080 -framerate 60 -i pipe:0 -i "+wav+
            " -c:v libx264 -threads 6 -preset fast -crf 16 -pix_fmt yuv420p -c:a aac -b:a 160k -movflags +faststart "+Output+p.App.Id+".mp4")
            { UseShellExecute=false, RedirectStandardInput=true, CreateNoWindow=true };
        using var encoder=Process.Start(options);
        using(var pipe=encoder.StandardInput.BaseStream)
        {
            byte[] buffer=new byte[width*height*4];
            for (int i=0;i<(int)Math.Round(fps*p.Skin.Length);i++)
            {
                double t=i/(double)fps;
                var bitmap=Bitmap(width,height,d=>
                {
                    d.DrawRectangle(Brushes.Black,null,new Rect(0,0,width,height));
                    double opening=Film.Reveal(t-p.Skin.Length+Playback.Fade,Playback.Fade);
                    d.PushOpacity(1-opening*opening);
                    bool cut=opening>0 && p.Skin.Id!="red";
                    if (cut)
                    {
                        d.PushClip(ScreenFilm.Aperture(new Rect(0,0,width,height),p.Skin.Id,opening));
                    }
                    film.DrawFrame(d,width,height,p,t);
                    if (cut)
                    {
                        d.Pop();
                    }
                    d.Pop();
                });
                bitmap.CopyPixels(buffer,width*4,0);
                pipe.Write(buffer,0,buffer.Length);
            }
        }
        encoder.WaitForExit();
        if (encoder.ExitCode!=0)
        {
            throw new InvalidOperationException(p.App.Name+" video export failed.");
        }
        Console.WriteLine("Rendered "+p.App.Name);
    }
}

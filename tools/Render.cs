using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Sequence;

static class Render
{
    static readonly Film film = new();

    [STAThread]
    static int Main(string[] args)
    {
        Directory.CreateDirectory("preview");
        if(args.Length==0)
        {
            foreach(double t in new[]{.34,.9,1.83,2.75,3.81,4.8,5.28,6.34})
                File.WriteAllBytes($"preview/frame-{(int)Math.Round(t*100):000}.png", Png(Frame(1280,720,t)));
            Icon();
            return 0;
        }
        int fps=60, width=1920, height=1080;
        var start=new ProcessStartInfo(args[0],"-v error -y -f rawvideo -pix_fmt bgra -s 1920x1080 -framerate 60 -i pipe:0 -i src/switch.wav -c:v libx264 -threads 8 -preset fast -crf 15 -pix_fmt yuv420p -c:a aac -b:a 160k -movflags +faststart preview/ChatGPT-EVA.mp4")
            { UseShellExecute=false, RedirectStandardInput=true, CreateNoWindow=true };
        using var encoder=Process.Start(start);
        using (var pipe=encoder.StandardInput.BaseStream) {
            byte[] buffer=new byte[width*height*4];
            for(int i=0;i<fps*Film.Duration;i++)
            {
                Frame(width,height,i/(double)fps).CopyPixels(buffer,width*4,0);
                pipe.Write(buffer,0,buffer.Length);
                if(i%60==0) Console.WriteLine("Frame "+i);
            }
        }
        encoder.WaitForExit();
        return encoder.ExitCode;
    }

    static BitmapSource Frame(int w, int h, double time)
    {
        var visual=new DrawingVisual();
        using (var g=visual.RenderOpen())
        {
            if(w==h) film.PaintIcon(g,w);
            else
            {
                g.DrawRectangle(Brushes.Black,null,new Rect(0,0,w,h));
                g.PushOpacity(Film.Opacity(time));
                film.Paint(g,w,h,time);
                g.Pop();
            }
        }
        var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        bmp.Render(visual);
        return bmp;
    }
    static byte[] Png(BitmapSource frame)
    {
        using var buffer=new MemoryStream();
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(frame));
        png.Save(buffer);
        return buffer.ToArray();
    }
    static void Icon()
    {
        var sizes=new[]{16,24,32,48,64,128,256};
        using var writer=new BinaryWriter(File.Create("src/core.ico"));
        writer.Write((short)0);
        writer.Write((short)1);
        writer.Write((short)sizes.Length);
        int offset=6+sizes.Length*16;
        foreach(int size in sizes)
        {
            byte[] png=Png(Frame(size,size,0));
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
}

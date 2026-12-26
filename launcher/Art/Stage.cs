using System;
using System.Windows;
using System.Windows.Media;
using static System.Math;

namespace Sequence;

/// <summary>Extra films share the original vector drawing toolkit and its font and brush caches.</summary>
internal sealed partial class Film
{
    // Paint the selected motif in its own timebase. The live window reveals the desktop independently.
    public void DrawFrame(DrawingContext dc, double width, double height, Profile p, double time)
    {
        Title = p.App.Name;
        Unit = p.Skin.Unit;
        if (p.Skin.Draw == null)
        {
            Paint(dc, width, height, time);
            return;
        }
        g = dc;
        Box(0,0,width,height,Black);
        Move(width/2,height/2);
        Zoom(Min(width/1600,height/900));
        Move(-800,-450);
        Crop(0,0,1600,900);
        p.Skin.Draw(this,time,p.App.Id);
        ScanLines();
        Pop(4);
        g = null;
    }

    // The same optical curve drives the real overlay and the offline preview.
    public static double Reveal(double elapsed, double interval) => Ease(elapsed,0,interval);

    // One scalable insignia per application, reused across all interchangeable motifs.
    void Insignia(string id, double r, string color)
    {
        Zoom(r/100);
        switch (id)
        {
            case "windows":
                for (int i=0; i<4; i++)
                {
                    Turn(i*90);
                    Box(5,5,82,82,color);
                    Pop();
                }
                break;
            case "gemini":
                g.DrawGeometry(Ink(color),null,Spark);
                break;
            case "antigravity":
                g.DrawGeometry(Ink(color),null,Arch);
                break;
            case "gpt":
                Emblem(0,0,99,color);
                break;
        }
        Pop();
    }

    static readonly Geometry Spark = Seal(Geometry.Parse(
        "M 0,-105 C 9,-40 40,-9 105,0 C 40,9 9,40 0,105 C -9,40 -40,9 -105,0 C -40,-9 -9,-40 0,-105 Z"));
    static readonly Geometry Arch = Seal(Geometry.Parse(
        "M -103,52 C -56,38 -62,-78 0,-78 C 62,-78 56,38 103,52 L 92,71 C 20,60 27,-24 0,-24 C -27,-24 -20,60 -92,71 Z"));

    // Mark the endpoints and split the loading strip into registration marks.
    void Progress(double y, double u, string on, string off)
    {
        for (int i=0; i<90; i++)
        {
            Box(260+12*i,y,8,i%5==0 ? 16:10,i < u*90 ? on:off);
        }
    }

    // Render repeated slanted hazard tape without allocating a geometry per hatch.
    void Tape(double x, double y, double w, double h, double pitch, double phase, string color)
    {
        Crop(x,y,w,h);
        var path = Path(p =>
        {
            for (double i=x-h-pitch+phase%pitch; i<x+w; i+=pitch)
            {
                p.BeginFigure(new Point(i,y+h),true,true);
                p.LineTo(new Point(i+pitch*.56,y+h),true,false);
                p.LineTo(new Point(i+h+pitch*.56,y),true,false);
                p.LineTo(new Point(i+h,y),true,false);
            }
        });
        g.DrawGeometry(Ink(color),null,path);
        Pop();
    }

    // A single mechanical flash rather than a frame-rate dependent strobe.
    void Pulse(double t, double start, double end, double x, double y, string light)
    {
        if (t <= start || t >= end)
        {
            return;
        }
        double u=Step(t,start,end);
        Alpha(Pow(1-u,2));
        Glow(x,y,1470*u+90,930*u+40,light,"#00FFFFFF");
        Glow(x,y,1280,135*(1-u),"#fffefa","#00FFFFFF");
        Pop();
    }

    // A detached three-slat stamp serves as the launcher icon.
    public void Icon(DrawingContext dc, double size)
    {
        g = dc;
        Zoom(size/128);
        Shape("#171423",4,27,27,4,124,4,124,101,101,124,4,124);
        for (int i=0; i<3; i++)
        {
            double x=14+i*25;
            Shape(i==2 ? "#baff64":"#b995ff",x,94,x+29,34,x+47,34,x+18,94);
        }
        Pop();
        g = null;
    }
}

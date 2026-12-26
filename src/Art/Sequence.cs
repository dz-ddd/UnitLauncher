using System;
using System.Windows;
using System.Windows.Media;
using static System.Math;

namespace Sequence;

internal sealed partial class Film
{
    // All cues share one clock. The player fades its window, the exporter fades against black.
    public static double Opacity(double t) => 1 - Ease(t, 6.78, Duration);

    public void Paint(DrawingContext drawing, double width, double height, double time)
    {
        g = drawing;
        Box(0,0,width,height,Black);
        double scale=Min(width/1600,height/900);
        Move(width/2,height/2);
        Zoom(scale);
        Move(-800,-450);
        Crop(0,0,1600,900);
        Box(0,0,1600,900,Night);
        if (time < 1.4) Standby(time);
        else if (time < 5.10) Synchronize(time);
        else Online(time);
        if (time > 1.19 && time < 1.64) Shutter(time-1.19,.21,.24,false);
        if (time > 4.89 && time < 5.43) Shutter(time-4.89,.21,.33,true);
        ScanLines();
        Pop(4);
        g=null;
    }

    Geometry scan;
    void ScanLines()
    {
        scan ??= Path(p =>
        {
            for(double y=.5;y<900;y+=4)
            {
                p.BeginFigure(new Point(0,y),false,false);
                p.LineTo(new Point(1600,y),true,false);
            }
        });
        g.DrawGeometry(null,Stroke("#15000000",1),scan);
    }

    void Shutter(double t, double stop, double open, bool diagonal)
    {
        Move(800,450);
        if(diagonal) Turn(-16);
        double r= t<=stop ? 1-Pow(t/stop,2) : Hit(t,stop,stop+open);
        for(int i=0;i<2;i++)
        {
            Turn(i*180);
            Move(0,r*700);
            Box(-1000,-1,2000,780,Black);
            Box(-1000,0,2000,9,Red);
            Stripes(-1000,16,2000,30,48,150*t,diagonal?Red:Accent);
            Box(-1000,53,2000,2,Accent);
            Pop(2);
        }
        Pop(diagonal?2:1);
    }

    void Standby(double t)
    {
        double k=Hit(t,.035,.42);
        double slit = 1.1+449*Ease(t,.12,.44);
        Crop(800-800*k,450-slit,1600*k,2*slit);
        Glow(800,450,1140,690,"#541109","#00080909");
        Alpha(.82);
        Honeycomb(t);
        Pop();
        for(int i=0;i<2;i++)
        {
            Move(800,450);
            Turn(180*i);
            double y=-296-67*Hit(t,.14,.56);
            Box(-800,y,1600,3,Red);
            Stripes(-800,y+10,1600,37,70,t*105,Red);
            Box(-800,y+54,1600,3,Red);
            Pop(2);
        }
        double z=1+.17*(1-Hit(t,.17,.6))+.028*t;
        Move(800,450);
        Zoom(z);
        Label("C H A T G P T    /    S Y S T E M    B O O T", -245,-225,490,19,Cream);
        Line(-564,-216,-277,-216,Red,2);
        Line(277,-216,564,-216,Red,2);
        string text="起動準備";
        for(int i=0;i<4;i++)
        {
            double a=Hit(t,.15+i*.052,.46+i*.052);
            Alpha(a);
            double x=-553+289*i;
            Label(text[i].ToString(),x,-151-(1-a)*95,239,288,Red,Mincho,4);
            Pop();
        }
        Alpha(Ease(t,.37,.53));
        Box(-566,187,1132,3,Red);
        Box(-566,197,1132,47,Red);
        Label("S T A N D   B Y",-146,205,292,30,Black,Heavy);
        Label("UNIT  /  "+Unit,-545,212,129,16,Black);
        Label("PHASE   1 / 3",396,212,153,16,Black);
        Pop(3);
        if(t<.41)
        {
            Alpha(1-Ease(t,.12,.41));
            Box(0,448,1600,4,Cream);
            Glow(800,450,1000,45,"#ffff7610","#00ff1000");
            Pop();
        }
        Pop();
    }

    void Honeycomb(double t)
    {
        const double r=62;
        for (int row=-5;row<=5;row++)
        for (int col=-9;col<=9;col++)
        {
            double x=1.5*r*col, y=r*Sqrt(3)*(row+(col&1)*.5);
            Move(800+x,450+y);
            double wave=Abs(Sqrt(x*x+y*y)-t*675);
            if (wave<124)
            {
                Alpha(.41*(1-wave/124));
                Polygon(6,r-3,0,Red);
                Pop();
            }
            Polygon(6,r-3,0,"#501a10",1.5);
            Pop();
        }
    }

    // Six paths meet around a hexagonal aperture. Each petal arrives on its own radial track.
    static readonly Geometry petal = Path(p =>
    {
        p.BeginFigure(new Point(0,25.404),false,false);
        p.LineTo(new Point(-55,-6.351),true,false);
        p.LineTo(new Point(-55,-45),true,false);
        p.ArcTo(new Point(24.53,-73.86),new Size(45,45),0,false,SweepDirection.Clockwise,true,true);
    });

    void Emblem(double x, double y, double r, string c, double open=0)
    {
        Move(x,y);
        Zoom(r/100);
        for(int i=0;i<6;i++)
        {
            Turn(i*60);
            Move(0,-open*88);
            g.DrawGeometry(null,Stroke(c,13.5),petal);
            Pop(2);
        }
        Pop(2);
    }

    public void PaintIcon(DrawingContext drawing, double size)
    {
        g=drawing;
        Zoom(size/256);
        Move(128,128);
        Polygon(8,134,22.5,Black);
        Polygon(8,124,22.5,Red,11);
        Polygon(8,103,22.5,Accent,4);
        Emblem(0,0,79,Cream);
        Pop(2);
        g=null;
    }
}

using System.Windows;
using System.Windows.Media;
using static System.Math;

namespace Sequence;

/// <summary>Two offset photon trails fuse into an optical lens with a ceramic shutter.</summary>
internal sealed partial class Film
{
    const string Amber = "#FFAC23", Sun = "#FF6115", Milk = "#FFF4DC", Graphite = "#241D1D";

    // A stage light rolls across the backing as the lens slides to its final position.
    public void Twin(double t,string id)
    {
        double open=Hit(t,0,.62), merge=Ease(t,.55,2.13);
        double fire=Hit(t,2.02,2.53), slide=Ease(t,3.27,4.13);
        double cx=800-351*slide, cy=439+11*slide;
        Box(0,0,1600,900,"#141014");
        Glow(800,455,1040,900,"#82310A","#00141014");
        for (int i=0;i<46;i++)
        {
            Line(i*48-500,900,i*48,0,"#2FFF8C24");
        }
        Alpha(fire);
        Box(0,0,1600,900,"#FFECCB");
        Glow(800,394,1210,883,"#FFFFFC","#00FFB333");
        for (int i=0;i<29;i++)
        {
            Line(i*60,0,i*60,900,"#1A9A5B2C");
            Line(0,i*60,1600,i*60,"#1A9A5B2C");
        }
        Shape(Amber,0,0,226,0,660,900,0,900);
        Shape(Sun,0,0,147,0,581,900,0,900);
        Shape(Amber,1600,900,1445,900,1600,598);
        Pop();
        if (t<3.93)
        {
            Alpha(open*(1-slide));
            OpticData(merge,t,fire>.52);
            Pop();
        }
        Move(cx,cy);
        Zoom(.65+.35*open+.18*Sin(fire*PI)+.04*slide);
        Optics(t,fire);
        if (merge<1)
        {
            OrbitLights(t,merge);
        }
        if (fire>0)
        {
            Alpha(fire);
            Zoom(.42+.58*fire+.035*Sin(t*5));
            Glow(0,0,228,228,"#FFFFEA","#00FF7C10");
            Insignia(id,161,Milk);
            Pop(2);
        }
        Pop(2);
        if (slide>0)
        {
            Alpha(slide);
            Move(122*(1-slide),0);
            Box(869,252,126,39,Graphite);
            Label("UNIT 00",885,263,94,17,Milk);
            Label("OPTICAL  LINK",1025,263,191,19,Graphite);
            Label(Title,858,338,653,Title.Length>9 ? 116:153,Graphite,Serif,2);
            Box(872,545,602,3,Graphite);
            Label("双星同期",872,589,269,66,Sun,Mincho,5);
            Label("L I N K   /   O K",1205,627,246,19,Graphite);
            Pop(2);
        }
        string c=fire>.51 ? Graphite:Milk;
        Tape(54,50,88,28,20,0,c);
        Label("OPTICAL    LAB   /   00",166,55,285,19,c);
        Label(Title.ToUpperInvariant(),1309,49,237,30,c,Heavy);
        Line(54,100,1546,100,c,2);
        Line(54,794,1546,794,c,2);
        Label("OSC   ·   02",55,831,158,18,c);
        Progress(829,Step(t,0,3.76),c,"#806B3A1A");
        Label("ESC   SKIP",1406,832,137,18,c);
        Pulse(t,2.04,2.85,800,440,Milk);
    }

    // Opposed optical calibration marks with independently moving waveform traces.
    void OpticData(double ratio,double t,bool bright)
    {
        string c=bright ? Graphite:Amber;
        for (int side=0;side<2;side++)
        {
            Move(76+1169*side,0);
            Label(side==0 ? "00":"光学",0,250,side==0 ? 210:234,134,c,side==0 ? Heavy:Mincho,2);
            Label(side==0 ? "BINARY   /   A":"BINARY   /   B",3,426,204,22,c);
            Line(1,485,279,485,c,2);
            for(int i=0;i<45;i++)
            {
                double u=i/44.0;
                double height=6+52*Pow(Sin(u*PI),2)*(.5+.5*Sin(24*u-8*t+side*(1-ratio)*PI));
                Box(5+i*6,569-height,3,2*height,c);
            }
            Line(1,652,279,652,c,2);
            Pop();
        }
    }

    // Each iris leaf runs on an inclined guide; outer index rings turn in opposite directions.
    void Optics(double t,double fire)
    {
        Disc(0,0,325,"#2A1D17");
        Ring(336,Amber,2);
        Ring(321,Sun,5);
        Marks(303,144,11,t*11,Milk,2);
        Marks(296,24,19,t*11,Amber,4);
        for (int i=0;i<12;i++)
        {
            Turn(30*i-19*t-33*fire);
            Arc(283,0,25,i%3==0 ? Milk:Amber,8);
            Arc(283,26,1.7,Amber,8);
            Pop();
        }
        Disc(0,0,269,Graphite);
        g.PushClip(new EllipseGeometry(new Point(),268,268));
        Turn(38*t+16*fire);
        for(int i=0;i<9;i++)
        {
            Turn(i*40);
            Move(0,-70*fire);
            Shape("#AA3F10",-60,-230,159,-285,233,-182,32,-108,-150,-131);
            Shape(i%3==0 ? Milk:Amber,-72,-258,139,-299,207,-191,23,-120,-122,-137);
            Wire(Sun,3,-121,-138,22,-121,207,-191);
            Box(-28,-209,36,5,Graphite);
            Pop(2);
        }
        Pop(2);
        double r=111+88*fire;
        Disc(0,0,r+9,Graphite);
        Ring(r+3,Amber,2);
        Disc(0,0,r-7,"#291616");
        Alpha(fire);
        Disc(0,0,r-7,Sun);
        Glow(0,-76,160,141,"#FFE392","#00FFB23F");
        Pop();
        for (int i=0;i<4;i++)
        {
            Turn(i*90);
            Shape(Amber,-31,-341,31,-341,0,-309);
            Pop();
        }
    }

    // Positions along the trail sample the same trajectory with a time offset.
    static Point BinaryPosition(double t, int side)
    {
        double m=Ease(t,.5,2.10);
        double a=-.31+t*2.9+2.85*m+PI*side;
        double r=(1-m)*(448-62*Hit(t,.13,.57));
        return new Point(r*Cos(a),.8*r*Sin(a));
    }

    // Light falls off along a pair of counterposed comet tails.
    void OrbitLights(double t,double merge)
    {
        for(int i=0;i<2;i++)
        {
            string color=i==0 ? "#FFD456":"#FF6D16";
            var line=Path(p =>
            {
                p.BeginFigure(BinaryPosition(t,i),false,false);
                for(int j=1;j<=70;j++)
                {
                    p.LineTo(BinaryPosition(Max(0,t-j*.006),i),true,false);
                }
            });
            g.DrawGeometry(null,Stroke(color,4),line);
            Point a=BinaryPosition(t,i);
            Glow(a.X,a.Y,101,101,color,"#00FFAE04");
            Disc(a.X,a.Y,20+15*merge,Milk);
            Cross(a.X,a.Y,43,Milk,1.7);
        }
    }
}

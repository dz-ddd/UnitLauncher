using System.Windows;
using System.Windows.Media;
using static System.Math;

namespace Sequence;

/// <summary>Orbital gyroscope with separate front and back passes and perspective-correct trails.</summary>
internal sealed partial class Film
{
    const string Gold = "#FFC858", Ice = "#85DBFF", Deep = "#060E23", Cobalt = "#2051A5";

    const string HullBlue="#102C59", EdgeBlue="#4A91D8", Alloy="#214D8A", Cyan="#5BF2FF", Signal="#62FFD4";
    const string InkBlue="#030919", Porcelain="#F2F8FF";
    const double Engage=1.30, Release=4.46;
    internal const double HaloX=1278, HaloY=337;

    // The two cuts take place under a closed pair of armored doors.
    public void Halo(double t,string id)
    {
        Box(0,0,1600,900,Deep);
        Glow(800,440,999,760,"#133E82","#00060E23");
        Starfield(t);
        if (t<Engage) HaloBoot(t);
        else if (t<Release) HaloLink(t,id);
        else HaloOnline(t,id);
        BlastDoors(t,Engage,0);
        BlastDoors(t,Release,-14);
        Pulse(t,Release,5.07,800,450,"#85CFFF");
    }

    // A slit opens across the launch bay. Each character hits its own stop.
    void HaloBoot(double t)
    {
        var start=Hit(t,.018,.32);
        var h=2+448*Ease(t,.095,.40);
        Crop(800*(1-start),450-h,1600*start,2*h);
        Move(800,450);
        Turn(12-10*t);
        Ring(256,Alloy,2);
        Ring(285,EdgeBlue,1);
        Marks(294,120,13,0,EdgeBlue,2);
        Marks(326,72,32,0,Alloy,2);
        Alpha(.58);
        DrawClamps(46-29*Hit(t,.07,.60),0);
        Pop(3);
        for (int i=0;i<2;i++)
        {
            Move(800,450);
            Turn(i*180);
            Move(0,313+44*Hit(t,.12,.64));
            Box(-800,-32,1600,100,InkBlue);
            Box(-800,-32,1600,3,Gold);
            Tape(-800,-20,1600,45,82,132*t,Gold);
            Line(-800,36,800,36,Gold,3);
            Box(-800,53,1600,8,Alloy);
            Pop(3);
        }
        Move(800,450);
        Zoom(1+.10*(1-Hit(t,.14,.55))+.019*t);
        Box(-610,-178,1220,360,"#C0030919");
        var boot=Title.ToUpperInvariant()+"   /   SYSTEM BOOT";
        Box(-273,-243,546,46,"#ED060E23");
        Label(boot,-261,-231,522,22,Porcelain);
        for(int i=0;i<2;i++)
        {
            double x=i==0 ? -587:289;
            Line(x,-220,x+298,-220,Ice,2);
            Tape(x,-214,298,8,17,0,EdgeBlue);
        }
        const string caption="引力反转";
        for (int i=0;i<4;i++)
        {
            double k=Hit(t,.12+.055*i,.48+.055*i);
            double x=-571+296*i;
            Alpha(k);
            Label(caption[i].ToString(),x+4,-153-(1-k)*100+6,253,293,Cobalt,Mincho,6);
            Label(caption[i].ToString(),x,-153-(1-k)*100,253,293,Gold,Mincho,6);
            Pop();
        }
        Alpha(Ease(t,.32,.52));
        Box(-586,188,1172,3,Ice);
        Shape(Ice,-586,200,586,200,564,251,-565,251);
        Label("STAND   BY",-139,210,278,31,InkBlue,Heavy);
        Label("MARK  /  "+Unit,-539,218,142,17,InkBlue);
        Label("PHASE     01 / 03",354,218,185,17,InkBlue);
        Pop(4);
        if(t<.41)
        {
            Alpha(1-Ease(t,.07,.41));
            Glow(800,450,1100,40,Cyan,"#0085DBFF");
            Box(0,448,1600,4,Porcelain);
            Pop();
        }
    }

    // The clamps close in three opposed pairs. The gyro is drawn in depth order between the jaws.
    void HaloLink(double t,string id)
    {
        double entry=Hit(t,Engage,1.92);
        double load=.32*Ease(t,1.36,2.12)+.35*Ease(t,2.03,3.12)+.33*Ease(t,3.03,4.19);
        double squeeze=Ease(t,3.91,4.30);
        DockGrid();
        Move(800,448);
        Zoom(.78+.22*entry-.05*squeeze);
        Glow(0,0,452,439,"#204E9F","#00060E23");
        Disc(0,0,299,InkBlue);
        Ring(304,Alloy,6);
        Ring(288,Ice,1);
        Marks(292,180,7,-t*8,Ice,1.7);
        Marks(306,36,13,-8*t,Gold,3);
        Turn(90*load+t*24);
        for (int i=0;i<3;i++) Arc(272,i*120,94,EdgeBlue,6);
        Pop();
        Arc(283,-90,359.98*load,load>=1 ? Signal:Gold,6);

        double a=t-Engage;
        double tilt=45+22*Sin(2.42*a);
        double pitch=50*Cos(1.64*a);
        double spin=56*a+322*Ease(t,1.76,Release);
        Turn(-22+13*Sin(a*1.35));
        Orbit(250,tilt,spin,false,true);
        Orbit(215,pitch,-spin*.8,false,false);
        Pop();
        Zoom(.765+.07*squeeze);
        Orb(id,t,entry);
        Pop();
        Turn(-22+13*Sin(a*1.35));
        Orbit(215,pitch,-spin*.8,true,false);
        Orbit(250,tilt,spin,true,true);
        Pop();
        DrawClamps(36*(1-entry)-10*squeeze,t);
        Pop(2);
        HaloTelemetry(t,load,entry);
        HaloRails(load);
    }

    // The right-hand drive keeps rotating during a slow cold start, without replaying the doors.
    void HaloOnline(double t,string id)
    {
        double age=t-Release;
        double k=Hit(age,.025,.61);
        double x=HaloX+169*(1-k);
        Glow(x,HaloY,872,855,"#145CB2","#00060E23");
        Move(x,HaloY);
        Zoom(1.005+.33*(1-k)+.028*age);
        Turn(-10+7*age);
        Disc(0,0,318,InkBlue);
        Marks(369,180,10,0,EdgeBlue,2);
        Ring(352,EdgeBlue,3);
        Ring(284,Gold,5);
        Marks(263,120,14,-30*age,Ice,3);
        DrawClamps(5+14*k,Release);
        Disc(0,0,250,Gold);
        Glow(-52,-64,289,289,"#FFFFFBD2","#00FFA71E");
        g.PushClip(new EllipseGeometry(new Point(),250,250));
        for (int i=-5;i<=5;i++)
        {
            double y=44*i;
            Line(-253,y,253,y,"#5997572E",1.2);
        }
        for (int i=0;i<10;i++)
            g.DrawEllipse(null,Stroke("#5997572E",1.2),new Point(),250*Abs(Sin(i*PI/10+.19*age)),250);
        Pop();
        Turn(10-7*age);
        Insignia(id,165,InkBlue);
        Pop(4);
        double slide=Hit(age,.045,.53);
        Move(75-96*(1-slide),0);
        Alpha(slide);
        Tape(0,80,83,23,19,0,Gold);
        Label("MARK   /   "+Unit,102,80,157,23,Gold);
        Line(281,80,281,103,Ice,2);
        Label("ORBITAL  DRIVE",301,84,163,16,Ice);
        Label("重力解放",0,198,572,134,Gold,Mincho,5);
        Alpha(Ease(age,.18,.37));
        Label("S Y S T E M   O N L I N E",3,367,405,24,Ice);
        Pop();
        Crop(-12,408,942*Hit(age,.14,.55),298);
        double w=Min(812,Title.Length*126);
        Label(Title,0,438,w,Title.Length>=10 ? 188:224,Porcelain,Serif,1.25);
        Pop();
        Alpha(Ease(age,.35,.52));
        Line(0,743,1448,743,EdgeBlue,2);
        Label("BOOT SEQUENCE   /   03",3,776,253,17,Ice);
        Disc(1138,784,7,Signal);
        Label("ALL SYSTEMS GO",1160,775,185,18,Porcelain);
        Tape(1370,775,78,19,14,t*22,Gold);
        Pop(3);
    }

    // Rotating inner sphere with latitudes, a rim light, and a level symbol.
    void Orb(string id,double t,double enter)
    {
        Glow(0,0,306,306,"#1585FF","#000A40A0");
        Disc(0,0,175,"#050D29");
        Ring(174,Ice,2);
        Glow(-37,-41,149,149,"#494395FF","#000D3274");
        for (int i=0;i<12;i++)
        {
            double x=173*Abs(Sin(i*PI/12+.45*t));
            g.DrawEllipse(null,Stroke("#664A83EA",1.5),new Point(),x,173);
        }
        for(int i=-5;i<=5;i++)
        {
            double h=i*30, w=Sqrt(173*173-h*h);
            Line(-w,h,w,h,"#665786DB",1.3);
        }
        Ring(190,Gold,2);
        Marks(197,90,8,t*12,Ice,1.7);
        Arc(215,-62*t,92,Gold,5);
        Arc(215,-62*t+180,92,Gold,5);
        Glow(0,0,163,163,"#FF031942","#00082046");
        Insignia(id,116*enter,"#FDFAEA");
    }

    // Project a circular orbit onto an inclined plane. Rear arcs disappear behind the core.
    static Point Project(double r,double a,double tilt)
    {
        double z=r*Sin(a*D)*Sin(tilt*D);
        double scale=1750/(1750-z);
        return new Point(r*Cos(a*D)*scale,r*Sin(a*D)*Cos(tilt*D)*scale);
    }

    // Draw two structural rails, segmented luminous panels and a travelling beacon.
    void Orbit(double r,double tilt,double spin,bool front,bool brass)
    {
        string color=brass ? Gold:Ice;
        double start=front==(tilt>=0) ? 0:180;
        double end=start+180;
        Geometry Rail(double radius,double a,double b) => Path(p =>
        {
            p.BeginFigure(Project(radius,a,tilt),false,false);
            for (double k=a+2;k<b;k+=2)
            {
                p.LineTo(Project(radius,k,tilt),true,false);
            }
            p.LineTo(Project(radius,b,tilt),true,false);
        });
        Alpha(front ? 1:.56);
        var ring=Rail(r,start,end);
        g.DrawGeometry(null,Stroke(Deep,15),ring);
        g.DrawGeometry(null,Stroke(brass ? "#925529":"#1767B4",8),ring);
        g.DrawGeometry(null,Stroke(color,1.8),Rail(r+15,start,end));
        g.DrawGeometry(null,Stroke(color,1.4),Rail(r-15,start,end));
        for(double j=start-30+spin%30;j<end;j+=30)
        {
            double a=Max(start,j), b=Min(end,j+22);
            if(b<=a)
            {
                continue;
            }
            g.DrawGeometry(null,Stroke(color,5),Rail(r,a,b));
            Point p=Project(r,a,tilt);
            Disc(p.X,p.Y,4,"#FCF6CE");
        }
        double beacon=(spin%360+360)%360;
        if (beacon>=start && beacon<end)
        {
            Point p=Project(r,beacon,tilt);
            Glow(p.X,p.Y,83,83,color,"#00FFFCF8");
            Disc(p.X,p.Y,8,Milk);
        }
        Pop();
    }

    // Each particle moves towards the camera at constant depth velocity until it crosses the near plane.
    void Starfield(double t)
    {
        double run=.14*t+.69*Ease(t,2.48,4.65)+.23*Hit(t,4.46,5.38);
        double streak=Ease(t,2.57,4.53)*(1-Ease(t,4.5,5.46));
        Move(800,450);
        Turn(t*4);
        for(int band=0;band<3;band++)
        {
            var path=Path(p =>
            {
                for(int j=band;j<360;j+=3)
                {
                    double a=j*137.508*D;
                    double z=1-(j*.71828183+run)%1;
                    double r=100+37*(j%8);
                    double v=r/(z+.05);
                    double tail=r/(z+.052+.085*streak);
                    if (v<140 || tail>993)
                    {
                        continue;
                    }
                    double x=Cos(a), y=Sin(a);
                    p.BeginFigure(new Point(tail*x,tail*y),false,false);
                    p.LineTo(new Point((v+2)*x,(v+2)*y),true,false);
                }
            });
            g.DrawGeometry(null,Stroke(band==0 ? "#CBFFC75F":band==1 ? "#5C74ACFF":"#AACBEAFF",1+band*.45),path);
        }
        Pop(2);
    }
}

using System.Windows;
using System.Windows.Media;
using static System.Math;

namespace Sequence;

internal sealed partial class Film
{
    void Online(double time)
    {
        double t=time-5.1;
        double s=Hit(t,.015,.79);
        Box(0,0,1600,900,Black);
        Glow(1220,360,990,1100,"#5f0a00","#00101211");
        Move(1278+135*(1-s),338);
        Zoom(1.25-.25*s+.036*t);
        Turn(-8+1.5*t);
        Ring(375,"#aa2815",1.4);
        Ring(389,"#8a1c10",1.2);
        Ring(465,"#72180e",1);
        Marks(380,180,5,0,Red,1.6);
        Marks(391,36,11,0,Red,2.2);
        Arc(389,117,33,Red,5);
        Arc(389,251,68,Red,5);
        Arc(389,13,34,Red,5);
        Disc(0,0,354,Red);
        Glow(-82,-104,520,520,Accent,"#00ff3500");
        g.PushClip(new EllipseGeometry(new Point(),354,354));
        for (int i=-7;i<=7;i++) {
            double y=47*i;
            Line(-360,y,360,y,"#39a30d00",1);
        }
        for(int i=0;i<11;i++) {
            double a=PI*(i/11.0+t*.028);
            g.DrawEllipse(null,Stroke("#459e1300",1),new Point(),354*Abs(Sin(a)),354);
        }
        Pop();
        Turn(8-1.5*t);
        Emblem(0,0,218+18*(1-s),Black);
        Pop(4);

        double slide=1-Hit(t,.12,.62);
        Move(79-92*slide,0);
        Alpha(1-slide);
        Label("NEURAL  INTERFACE",1,74,206,18,Cream);
        Box(226,74,2,18,Red);
        Label("UNIT  "+Unit,247,74,82,18,Red);
        double w=Min(690,Caption.Length*103);
        Label(Caption,3,214,w,127,Red,Mincho,5);
        Alpha(Ease(t,.27,.39));
        Label("S Y S T E M    O N L I N E",6,374,367,21,Cream);
        Pop();
        double reveal=Hit(t,.17,.67);
        Crop(-29,413,1220*reveal,304);
        Label(Title,-2,443,944,247,Cream,Serif,1.25);
        Pop();
        Alpha(Ease(t,.44,.66));
        Line(0,750,1440,750,"#b6331c",2);
        Label("BOOT SEQUENCE   /   03",2,775,219,15,Red);
        Disc(1185,783,6,Green);
        Label("ALL SYSTEMS GO",1206,775,161,16,Cream);
        Stripes(1382,774,58,18,12,t*13,Red);
        Pop(3);
    }
}

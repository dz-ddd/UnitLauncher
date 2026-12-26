using System;
using System.Windows;
using System.Windows.Media;
using static System.Math;

namespace Sequence;

internal sealed partial class Film
{
    void Core(double time, double ratio)
    {
        double t=time-1.4, enter=Hit(t,0,.69), lockIn=Ease(time,4.42,4.79);
        double spin=(1-Pow(1-ratio,2))*145-145;
        Move(800,445);
        Zoom(.75+.25*enter+.11*Pow(Step(time,4.7,5.12),3));
        Glow(0,0,490,490,"#d0aa2000","#00f54904");
        Turn(22.5);
        Polygon(8,344,0,"#63260b",2);
        Polygon(8,337,0,Accent,2);
        Polygon(8,322,0,"#9b3b10",1.3);
        Pop();

        Turn(spin*.48);
        Marks(275,180,9,0,Accent,1.75);
        Marks(272,36,18,0,Orange,3);
        Ring(268,Accent,1.5);
        Ring(295,"#aa4c17");
        for(int i=0;i<8;i++)
        {
            Turn(i*45);
            Arc(295,-17,34,Accent,6);
            Arc(295,18,2,Accent,6);
            Arc(295,21,1,Accent,6);
            Pop();
        }
        Pop();

        // The six blades draw inwards, then interlock around the aperture.
        for(int i=0;i<6;i++)
        {
            Turn(-30+60*i-spin*.32);
            Move(0,-32*(1-enter)+16*lockIn);
            Shape("#1c0c08",-101,-231, -30,-263,74,-246,106,-216,71,-194,-27,-215);
            Wire(Accent,3,-102,-230,-31,-261,74,-244,100,-219);
            Wire("#b64312",1.6,-87,-229,-28,-251,77,-234);
            Shape(lockIn>.66?Green:Accent,-35,-239,34,-239,19,-224,-20,-224);
            for (int j=0;j<4;j++) Line(46+j*6,-235,37+j*6,-224,Orange,2.4);
            Pop(2);
        }
        string status=lockIn>.6 ? Green:Orange;
        Ring(212,"#b54b15",2);
        Ring(202,"#522310",4);
        Arc(202,-90,ratio*359.99,status,7);
        Turn(-90+360*ratio);
        Disc(202,0,5.5,Cream);
        Pop();

        // A rotating latitude / longitude grid is projected onto the circular core.
        Disc(0,0,189,"#240806");
        Glow(0,0,190,190,"#ca2406","#4e0b05");
        Turn(-27+t*3);
        for(int i=0;i<14;i++) {
            double rx=188*Abs(Sin(PI*(i/14.0+t*.103)));
            g.DrawEllipse(null,Stroke("#71ff6928",1.2),new Point(),rx,188);
        }
        for(int i=-8;i<=8;i++)
        {
            double y=21*i, len=Sqrt(188*188-y*y);
            Line(-len,y,len,y,"#71ff6928",1.1);
        }
        Pop();
        Glow(0,0,182,182,"#ff270200","#00000000");
        Ring(188,"#ff4212",2.3);
        double assemble=Hit(t,.33,1.93);
        Alpha(enter);
        Turn(spin*.4);
        Emblem(0,0,123+7*lockIn,Cream,1-assemble);
        Pop(2);

        double scan=-186+372*(t*.49%1);
        double half=Sqrt(188*188-scan*scan);
        Alpha(1-lockIn);
        Glow(0,scan,half*1.23,22,"#b8ffac45","#00ff4600");
        Line(-half,scan,half,scan,"#ffe384",2);
        Pop();
        // Opposed index clamps give a visible stop on the final beat.
        for(int i=0;i<4;i++)
        {
            Turn(i*90);
            Move(0,-315-63*(1-enter)+24*lockIn);
            Shape(Black,-59,-16,59,-16,40,9,-40,9);
            Shape(status,-56,-12,56,-12,41,2,-41,2);
            Shape(status,-16,9,16,9,0,25);
            Box(-29,-9,58,8,Night);
            Pop(2);
        }
        if(time>4.62)
        {
            double burst=Step(time,4.62,5.02);
            Alpha(1-burst);
            Ring(170+burst*263,Green,3);
            Glow(0,0,410,410,"#61ffffb2","#00ffcc43");
            Pop();
        }
        Pop(2);
    }
}

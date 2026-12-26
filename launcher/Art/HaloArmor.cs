using System;
using System.Windows.Media;
using static System.Math;

namespace Sequence;

internal sealed partial class Film
{
    DrawingGroup _jaw,_door,_grid;

    // Build the riveted hardware once. Moving an assembly only changes its transform.
    void Hardware(ref DrawingGroup part,Action draw)
    {
        if (part==null)
        {
            var scene=new DrawingGroup();
            var previous=g;
            try
            {
                using var layer=scene.Open();
                g=layer;
                draw();
            }
            finally { g=previous; }
            part=Seal(scene);
        }
        g.DrawDrawing(part);
    }

    void Fastener(double x,double y,double r)
    {
        Disc(x,y,r+2,InkBlue);
        Disc(x,y,r,EdgeBlue);
        Disc(x,y+1,r*.78,HullBlue);
        Line(x-r*.55,y+r*.36,x+r*.55,y-r*.36,Ice,1.5);
    }

    // Upper half of a split pressure door. The lower blade has the same travel in reverse.
    void DoorPlate()
    {
        Box(-1020,0,2040,762,InkBlue);
        Box(-1020,0,2040,8,Ice);
        Box(-1020,14,2040,41,Gold);
        Tape(-1020,14,2040,41,76,0,InkBlue);
        Line(-1020,62,1020,62,Gold,2);
        Box(-1020,75,2040,620,HullBlue);
        for (int i=-3;i<=3;i++)
        {
            double x=i*328;
            Shape(Deep,x-160,77,x+160,77,x+160,674,x-160,674);
            Shape(Alloy,x-151,91,x+105,91,x+152,138,x+152,653,x-151,653);
            Wire(EdgeBlue,3,x-151,649,x-151,91,x+105,91,x+152,138);
            Shape(HullBlue,x-144,170,x-91,116,x+90,116,x+132,158,x+132,654,x-144,654);
            Box(x-83,140,166,420,InkBlue);
            Box(x-58,149,116,399,Alloy);
            for(int j=0;j<11;j++) Box(x-56,165+j*33,112,13,Deep);
            Fastener(x-127,117,10);
            Fastener(x+120,167,10);
        }
        Shape(InkBlue,-316,72,-246,164,246,164,316,72);
        Shape(EdgeBlue,-300,72,-238,153,238,153,300,72);
        Shape(HullBlue,-292,72,-233,147,233,147,292,72);
        Label("MARK  /  "+Unit,-103,92,206,36,Ice,Heavy);
    }

    void BlastDoors(double t,double cut,double tilt)
    {
        double age=t-cut;
        if(age<=-.19 || age>=.29) return;
        double open=age<0 ? 1-Pow((age+.19)/.19,2):Hit(age,0,.29);
        Move(800,450);
        Turn(tilt);
        for (int i=0;i<2;i++)
        {
            Turn(180*i);
            Move(0,open*680-1);
            Hardware(ref _door,DoorPlate);
            Pop(2);
        }
        Pop(2);
    }

    // A stepped cobalt casting, inset piston, brass jaw and a recessed status lamp.
    void Jaw()
    {
        Shape(InkBlue,-89,-360,89,-360,116,-325,102,-279,49,-244,-49,-244,-102,-279,-116,-325);
        Shape(Alloy,-85,-355,85,-355,110,-324,96,-285,44,-251,-44,-251,-96,-285,-110,-324);
        Wire(EdgeBlue,3,-103,-306,-110,-324,-85,-355,85,-355,110,-324);
        for (int i=0;i<2;i++)
        {
            g.PushTransform(new ScaleTransform(i==0 ? 1:-1,1));
            Shape(HullBlue,52,-345,78,-345,101,-321,90,-292,54,-271,35,-288);
            Wire(Ice,1.6,52,-345,78,-345,101,-321);
            Shape(EdgeBlue,44,-260,95,-294,91,-284,45,-254);
            Fastener(76,-319,8);
            Line(51,-298,56,-321,EdgeBlue,4);
            Line(58,-291,62,-304,EdgeBlue,3);
            Pop();
        }
        Shape(InkBlue,-47,-354,47,-354,41,-310,25,-281,-25,-281,-41,-310);
        Box(-31,-342,62,34,Alloy);
        for(int n=0;n<3;n++) Box(-30,-340+11*n,60,5,EdgeBlue);
        Shape("#C88127",-57,-282,57,-282,34,-242,-34,-242);
        Shape(Gold,-57,-282,57,-282,35,-252,-35,-252);
        Line(-55,-281,55,-281,Porcelain,3);
        Tape(-26,-276,52,16,12,0,InkBlue);
        Shape(InkBlue,-25,-300,25,-300,20,-287,-20,-287);
    }

    // Independent opposing pairs arrive in sequence and settle against their travel stops.
    void DrawClamps(double separation,double t)
    {
        for(int i=0;i<6;i++)
        {
            int pair=i%3;
            double lockAt=pair==0 ? 2.12:pair==1 ? 3.12:4.19;
            double contact=t<=0 ? 0:Ease(t,lockAt-.34,lockAt);
            double rebound=4*Sin(PI*Step(t,lockAt,lockAt+.14));
            Turn(30+i*60);
            Move(0,19-separation-27*(1-contact)-rebound);
            Hardware(ref _jaw,Jaw);
            Box(-17,-297,34,7,t>=lockAt ? Signal:Gold);
            if (t>=lockAt && t<lockAt+.28)
            {
                Alpha(1-Ease(t,lockAt,lockAt+.28));
                Glow(0,-246,95,38,Cyan,"#0085DBFF");
                Pop();
            }
            Pop(2);
        }
    }

    void DockGrid()
    {
        Hardware(ref _grid,()=>
        {
            for (int x=0;x<=1600;x+=50) Line(x,82,x,814,"#50336295");
            for (int y=98;y<814;y+=50) Line(0,y,1600,y,"#50336295");
            for (int x=100;x<1600;x+=100)
                for (int y=148;y<810;y+=100) Cross(x,y,4,Alloy);
            Line(800,48,800,860,EdgeBlue);
            Line(0,448,1600,448,EdgeBlue);
            for(int i=0;i<2;i++)
            {
                g.PushTransform(new MatrixTransform(i==0 ? 1:-1,0,0,1,i==0 ? 0:1600,0));
                Line(402,448,478,448,Ice,2);
                for (int j=0;j<=34;j++)
                {
                    double y=159+17*j;
                    Line(11,y,j%5==0 ? 33:21,y,j%5==0 ? Gold:EdgeBlue,2);
                }
                Pop();
            }
        });
    }
}

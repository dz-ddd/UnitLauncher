using System.Windows;
using System.Windows.Media;
using static System.Math;

namespace Sequence;

/// <summary>A rail-mounted industrial lock. Opposing actuators close, charge, and release in sequence.</summary>
internal sealed partial class Film
{
    const string Lime = "#B9FF54", Violet = "#AC7DFF", Steel = "#513778", Hull = "#100D1A";

    // A quick mechanical head and a slower camera move keep the bay in continuous motion.
    public void Lift(double t, string id)
    {
        double engage=Hit(t,.82,1.72), unlock=Ease(t,4.05,4.85), load=Ease(t,1.2,3.96);
        Box(0,0,1600,900,Hull);
        Glow(800,450,980,820,"#573990","#00100d1a");
        Move(800,450);
        Zoom(1.27-.27*engage+.028*Sin(t*2));
        for (int i=-13;i<14;i++)
        {
            Line(i*72,-500,i*72,500,"#32482D61");
            Line(-930,i*72,930,i*72,"#32482D61");
        }
        for (int i=0;i<2;i++)
        {
            Turn(i*180);
            Move(850*(1-Hit(t,.13+.28*i,.46+.28*i))+460*unlock,0);
            BayDoor(t);
            Pop(2);
        }
        Pop(2);
        double dock=Ease(t,4.08,4.94);
        Move(800+416*dock,450-4*dock);
        Zoom((.5+.5*engage)*(.94-.065*dock));
        Alpha(engage);
        LockCore(t,id,load,unlock);
        Pop(3);
        if (t<1.55)
        {
            LiftIntro(t);
        }
        if (t>=1.03 && t<4.42)
        {
            Alpha(engage*(1-Ease(t,3.92,4.42)));
            Banks(t,load);
            Pop();
        }
        if (t>4.24)
        {
            double slide=Hit(t,4.24,5.23);
            Alpha(slide);
            Move(-360*(1-slide),0);
            Shape("#EB100C19",0,0,759,0,889,130,889,742,731,900,0,900);
            Wire(Violet,4,759,0,889,130,889,742,731,900);
            Label("01",64,123,256,200,Violet,Heavy);
            Label("初号機",357,156,178,46,Lime,Mincho,3);
            Label("PRIMARY SYSTEM",360,226,277,27,Cream);
            Tape(69,356,718,18,25,0,Lime);
            Label(Title,64,433,724,Title.Length>9 ? 114:149,Cream,"Segoe UI",1);
            Label("接続完了",71,634,274,69,Lime,Mincho,4);
            Label("S E S S I O N    R E A D Y",391,679,353,19,Violet);
            Pop(2);
        }
        Box(0,0,1600,72,Hull);
        Box(0,822,1600,78,Hull);
        Line(46,72,1554,72,Violet,2);
        Line(46,822,1554,822,Violet,2);
        Label("S Y S T E M    /    0 1",49,32,266,17,Lime);
        Label(Title.ToUpperInvariant(),1268,28,282,27,Violet,Heavy);
        Label("POWER  BUS",48,853,139,16,Cream);
        Progress(850,load,Lime,Steel);
        Label("ESC    SKIP",1405,852,147,17,Cream);
        Pulse(t,1.29,1.67,800,450,"#ddbcff");
        Pulse(t,4.09,4.83,800,450,Lime);
    }

    // The two thick titanium wings slide in from opposite directions.
    void BayDoor(double t)
    {
        Shape("#332447",292,-504,1130,-504,1130,510,349,510,349,197,216,71,216,-227,292,-303);
        Shape("#624299",325,-490,1000,-490,1000,-305,548,-305,362,-105,250,-105,250,-205,325,-288);
        Shape("#8C5FCF",325,-479,1000,-479,1000,-432,430,-432,250,-162,250,-205,325,-288);
        Shape("#191128",311,-96,469,-266,1020,-266,1020,263,469,263,311,96);
        Shape("#100D19",459,-219,989,-219,989,221,459,221,355,105,355,-96);
        Shape("#312246",400,391,525,268,1100,268,1100,500,400,500);
        Wire(Violet,3,340,496,340,221,199,79,199,-233,286,-321,286,-494);
        Wire("#B289FC",2,991,-296,517,-296,449,-225);
        Tape(486,-352,415,27,43,15*t,Lime);
        Tape(500,276,415,13,19,0,Steel);
        for (int j=0;j<8;j++)
        {
            double x=476+j*58;
            Disc(x,316,7,Hull);
            Line(x-3,318,x+3,314,Violet,2);
            Line(x,-382,x+40,-382,Hull,6);
        }
    }

    // Brief full-frame mechanical identifier at power-on.
    void LiftIntro(double t)
    {
        double enter=Hit(t,.02,.44), leave=Ease(t,.88,1.43);
        Alpha(enter*(1-leave));
        Move(800,450);
        Zoom(1.28-.28*enter+.36*leave);
        Shape("#F10C0912",-655,-216,535,-216,653,-96,653,216,-533,216,-655,94);
        Label("01",-550,-155,322,297,Violet,Heavy);
        Label("起動命令",-165,-127,687,166,Lime,Mincho,4);
        Tape(-160,69,674,20,28,t*144,Violet);
        Label("P O W E R    O N    /    "+Title.ToUpperInvariant(),-160,114,665,22,Cream);
        Pop(3);
    }

    // Eight cams nest around a pane grid. Each cam has its own travel and locking stop.
    void LockCore(double t, string id, double load, double unlock)
    {
        Polygon(8,380,22.5,Hull);
        Polygon(8,379,22.5,Violet,3);
        Polygon(8,361,22.5,Steel,12);
        double spin=90*(1-load)-45*unlock;
        Turn(spin);
        Marks(297,144,13,0,Violet,2.7);
        Marks(286,24,24,0,Lime,3);
        Ring(284,Steel,3);
        Pop();
        Glow(0,0,273,273,"#7941bd","#00000000");
        Polygon(8,263,22.5,Violet,3);
        for (int i=0;i<8;i++)
        {
            Turn(i*45+spin*.5);
            double seat=Hit(t,1.39+.165*i,1.85+.165*i);
            Move(0,-46*(1-seat)-37*unlock);
            Shape("#392450",-120,-295,-94,-342,95,-342,119,-295,80,-312,-80,-312);
            Shape(seat<.97 ? Steel:Violet,-121,-278,-93,-318,93,-318,121,-278,83,-241,-79,-241);
            Shape("#1A132C",-93,-279,-77,-300,77,-300,94,-278,69,-259,-69,-259);
            Box(-57,-286,114,12,load*8>=i+1 ? Lime:Steel);
            Wire(Cream,2,-117,-278,-92,-315,93,-315);
            Shape( load*8>=i+1 ? Lime:Steel,-18,-230,18,-230,0,-212);
            Pop(2);
        }
        Disc(0,0,206,"#150D20");
        Ring(201,Violet,2);
        Arc(194,-90,load*359.99,Lime,7);
        Alpha(.22+.78*load);
        Glow(0,0,198,198,"#78468933","#00100d1a");
        Zoom(.81+.19*load);
        Insignia(id,133,Lime);
        Pop(2);
        if (load<1)
        {
            double y=(load*2-1)*146;
            Line(-153,y,153,y,Cream,2);
            Glow(0,y,194,15,"#C4DDFE92","#00BBFF77");
        }
    }

    // Mechanical bus meters advance in twelve discrete pairs.
    void Banks(double t,double load)
    {
        for(int k=0;k<2;k++)
        {
            Move(k==0 ? 65:1252,0);
            Label(k==0 ? "主電源":"拘束具",8,300,206,65,Violet,Mincho,4);
            Label(k==0 ? "PRIMARY POWER":"RELEASE BUS",10,392,188,19,Cream);
            for (int j=0;j<12;j++)
            {
                double x=11+j*20;
                Box(x,449,14,74,load*12>=j+1 ? Lime:Steel);
                Box(x,535,14,3,Violet);
            }
            Label(k==0 ? "A   /   01":"B   /   02",13,566,104,17,Cream);
            Disc(236,574,7,Sin(t*10)>0 ? Lime:Steel);
            Pop();
        }
    }
}

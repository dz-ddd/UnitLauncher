using System.Globalization;
using System.Windows;
using static System.Math;

namespace Sequence;

internal sealed partial class Film
{
    // The top badge and bottom load strip are pinned to the physical frame of the display.
    void HaloRails(double load)
    {
        Box(0,0,1600,82,InkBlue);
        Box(0,815,1600,85,InkBlue);
        for (int i=0;i<2;i++)
        {
            double y=i==0 ? 0:900;
            g.PushTransform(new System.Windows.Media.MatrixTransform(1,0,0,i==0 ? 1:-1,0,y));
            Line(0,81,1600,81,EdgeBlue,3);
            for (int j=0;j<2;j++)
            {
                g.PushTransform(new System.Windows.Media.MatrixTransform(j==0 ? 1:-1,0,0,1,j==0 ? 0:1600,0));
                Shape(Alloy,0,0,514,0,493,14,54,14,13,55,13,80,0,80);
                Line(56,12,368,12,Ice,2);
                Fastener(23,18,7);
                Pop();
            }
            Pop();
        }
        Tape(46,32,64,29,18,0,Gold);
        Label(Title.ToUpperInvariant(),129,30,Min(264,Title.Length*25),33,Porcelain,Heavy);
        Label("ORBITAL DRIVE",422,44,150,15,Ice);
        Shape(Gold,612,0,988,0,949,65,651,65);
        Shape(HullBlue,621,0,979,0,944,56,656,56);
        Label("M A R K    /    "+Unit,690,20,220,23,Gold);
        Label("SEQUENCE    02 / 03",1266,38,227,18,Ice);
        Disc(1529,47,9,Signal);
        Label("FIELD    /    "+Unit,46,848,158,19,Gold);
        Label("ESC   SKIP",1410,848,137,19,Ice);
        const int cells=78;
        for(int j=0;j<cells;j++)
        {
            bool on=j<load*cells;
            Box(218+15*j,843,11,27,on ? (load>=1 ? Signal:Gold):Alloy);
            if(j%6==0) Box(218+15*j,832,11,4,Ice);
        }
    }

    // Power, guidance and field lock use the same three stops as the physical actuators.
    void HaloTelemetry(double t,double load,double entry)
    {
        Alpha(entry);
        double offset=(1-entry)*207;
        Move(-offset,0);
        Wire(Ice,2,57,227,387,227,456,296,508,296);
        Disc(508,296,5,Gold);
        Label("同步率",56,137,191,68,Gold,Mincho,5);
        Label("FIELD SYNC",270,183,117,18,Ice);
        string n=((int)Round(1000*load)).ToString("0000",CultureInfo.InvariantCulture);
        string color=load>=1 ? Signal:Porcelain;
        for (int i=0;i<3;i++)
        {
            if (i==0 && n[i]=='0') continue;
            var inset=n[i]=='1' ? 15:0;
            Label(n[i].ToString(),53+i*81+inset,263,73-inset,142,color,Heavy);
        }
        Box(297,389,16,16,color);
        Label(n[3].ToString(),330,329,46,76,color,Heavy);
        Label("%",327,262,54,49,Gold,Heavy);
        FieldTrace(t,load);
        Pop();

        Move(offset,0);
        Wire(Ice,2,1543,227,1213,227,1144,296,1092,296);
        Disc(1092,296,5,Gold);
        Label("系统联锁",1214,137,244,68,Gold,Mincho,5);
        Label("SYS",1484,182,57,19,Ice);
        Interlock(260,1,"供能",t,2.12);
        Interlock(399,2,"轨道",t,3.12);
        Interlock(538,3,"引力场",t,4.19);
        Tape(1214,683,328,15,24,-t*47,Gold);
        Label("LOCK STATUS",1215,720,133,15,Ice);
        Label("03 PAIRS",1447,720,94,15,Ice);
        Pop(2);
    }

    void Interlock(int y,int i,string title,double t,double at)
    {
        bool ready=t>=at;
        string signal=ready ? Signal:Gold;
        Move(1214,y);
        Shape(InkBlue,0,19,19,0,328,0,328,95,308,115,0,115);
        Wire(ready ? Signal:EdgeBlue,2,0,19,19,0,328,0,328,95,308,115,0,115,0,19);
        Shape(signal,6,22,22,6,85,6,85,109,6,109);
        Label("0"+i,17,26,57,63,InkBlue,Heavy);
        Label(title,106,14,title.Length*24,23,Ice,Mincho,4);
        Label(ready ? "LOCKED":"WAIT",104,49,ready ? 147:100,45,signal,Heavy);
        double k=Ease(t,at-.73,at);
        for(int j=0;j<5;j++) Box(282,80-j*16,24,11,j<5*k ? signal:Alloy);
        Pop();
    }

    void FieldTrace(double t,double load)
    {
        Move(56,500);
        Box(0,0,330,197,InkBlue);
        Box(0,0,330,33,Ice);
        Label("FLUX   /   A - 06",11,8,182,16,InkBlue);
        Tape(249,6,71,21,13,0,InkBlue);
        for (int i=0;i<=10;i++) Line(i*33,42,i*33,187,HullBlue);
        for (int j=0;j<=4;j++) Line(0,42+36*j,330,42+36*j,HullBlue);
        for (int channel=0;channel<2;channel++)
        {
            var path=Path(ctx=>
            {
                for(int i=0;i<=160;i++)
                {
                    double u=i/160.0;
                    double angle=17*u-t*8;
                    double wobble=channel*(1-load)*2.2;
                    double y=114+Sin(PI*u)*39*(Sin(angle+wobble)+.48*(1-load)*Sin(5*angle+2*wobble));
                    if (i==0) ctx.BeginFigure(new Point(0,y),false,false);
                    else ctx.LineTo(new Point(u*330,y),true,false);
                }
            });
            g.DrawGeometry(null,Stroke(channel==0 ? Gold:Signal,2.8),path);
        }
        double scan=330*((t*.58)%1);
        Line(scan,42,scan,186,Ice,1.5);
        Line(0,197,330,197,Ice,2);
        Label("WAVEFORM",1,220,98,15,Ice);
        Label("200 ms",257,220,70,15,Ice);
        Pop();
    }
}

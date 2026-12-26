using System;
using System.Windows;
using static System.Math;

namespace Sequence;

internal sealed partial class Film
{
    void Synchronize(double time)
    {
        double t=time-1.4;
        double ratio=.32*Ease(time,1.49,2.28)+.34*Ease(time,2.17,3.18)+.34*Ease(time,3.1,4.68);
        double inPlace=Hit(t,.04,.53);
        Glow(800,445,990,720,"#391309","#00090708");
        for(int i=0;i<32;i++) Line(i*50,80,i*50,811,"#24170f",.9);
        for(int i=0;i<15;i++) Line(0,96+i*50,1600,96+i*50,"#24170f",.9);
        for(int i=1;i<16;i++)
        for(int j=1;j<8;j++) Cross(i*100,46+100*j,3,"#713012");
        Line(800,80,800,812,Accent);
        Line(0,445,1600,445,"#a93a0c");
        Core(time,ratio);

        double offset=(1-inPlace)*175;
        Alpha(inPlace);
        Move(-offset,0);
        Readout(t,ratio);
        Pop();
        Move(offset,0);
        Channels(time);
        Pop(2);
        Rail(t,ratio);
    }

    void Rail(double t, double ratio)
    {
        Box(0,0,1600,80,Black);
        Box(0,810,1600,90,Black);
        Line(46,79,1554,79,Accent,2);
        Line(46,810,1554,810,Accent,2);
        Stripes(48,27,68,31,19,0,Accent);
        Label("CHATGPT",134,27,176,31,Accent,Serif,2);
        Label("NEURAL  INTERFACE",338,38,192,15,Accent);
        Label("SEQUENCE    02 / 03",1297,34,209,17,Accent);
        Disc(1541,42,9,Green);
        Label("S Y N C H R O N I Z A T I O N",637,34,326,14,Cream);
        Label("UNIT  /  "+Unit,49,840,140,20,Accent);
        Label("ESC   SKIP",1410,840,141,20,Accent);
        int count=78;
        for (int i=0;i<count;i++)
        {
            string color=i<count*ratio ? (ratio>=1 ? Green : Accent) : "#3e1e11";
            Box(218+i*15,838,11,24,color);
        }
    }

    void Readout(double t, double ratio)
    {
        const int x=57;
        Wire(Accent,2,x,231,380,231,444,295,502,295);
        Disc(502,295,5,Accent);
        Label("同期率",x,147,176,65,Accent,Mincho,5);
        Label("SYNC RATIO",254,183,124,19,Accent);
        string digits=((int)(ratio*1000)).ToString("0000");
        string c=ratio>=1 ? Green : Cream;
        for(int i=0;i<3;i++) {
            if(i==0 && digits[0]=='0') continue;
            int inset=digits[i]=='1' ? 13 : 0;
            Label(digits[i].ToString(),x+82*i+inset,260,74-inset,142,c,Heavy);
        }
        Box(305,385,16,17,c);
        Label(digits[3].ToString(),332,322,42,80,c,Heavy);
        Label("%",328,260,52,49,Accent,Heavy);

        Box(x,495,325,31,Accent);
        Label("SIGNAL    /    A - 01",x+9,503,206,15,Black);
        Stripes(316,500,56,20,12,0,Black);
        for(int i=0;i<=4;i++) Line(x,538+i*33,x+325,538+i*33,"#5a3117");
        for(int i=0;i<=10;i++) Line(x+i*32.5,538,x+i*32.5,670,"#5a3117");
        var trace=Path(p =>
        {
            for(int i=0;i<=180;i++) {
                double u=i/180.0;
                double phase=u*18-t*9;
                double amp=Sin(u*PI)*(25+8*Sin(t*4));
                double y=604+amp*(Sin(phase)+(.8-.72*ratio)*Cos(phase*4.75)+.2*Sin(phase*9.6));
                Point pt=new(x+325*u,y);
                if(i==0) p.BeginFigure(pt,false,false);
                else p.LineTo(pt,true,false);
            }
        });
        g.DrawGeometry(null,Stroke(Green,2.5),trace);
        Line(x,687,x+325,687,Accent,2);
        Label("WAVEFORM",x,705,89,12,Accent);
        Label("2 0 0   m s",294,705,87,12,Accent);
    }

    void Channels(double time)
    {
        Wire(Accent,2,1543,231,1220,231,1156,295,1098,295);
        Disc(1098,295,5,Accent);
        Label("接続系統",1220,147,238,65,Accent,Mincho,5);
        Label("SYS",1487,182,55,20,Accent);
        Channel(time,272,"01","INPUT",2.16);
        Channel(time,403,"02","CORE",3.13);
        Channel(time,534,"03","OUTPUT",4.67);
        Stripes(1219,672,324,13,20,-time*34,Accent);
        Label("LINK  STATUS",1220,705,126,12,Accent);
        Label("3 CHANNELS",1438,705,104,12,Accent);
    }

    void Channel(double time, double y, string id, string name, double latch)
    {
        bool ok=time>=latch;
        string c=ok ? Green : Accent;
        Move(1220,y);
        Shape(Black,0,18,18,0,323,0,323,88,305,106,0,106);
        Wire(c,2,0,18,18,0,323,0,323,88,305,106,0,106,0,18);
        Shape(c,5,20,20,5,84,5,84,101,5,101);
        Label(id,16,23,56,60,Black,Heavy);
        Label(name,103,16,name.Length*12,15,c);
        Label(ok?"LOCKED":"WAIT",101,45,ok?146:102,42,c,Heavy);
        Alpha(ok?1:.3+.7*Abs(Sin(time*7)));
        for(int j=0;j<4;j++) Box(281,18+j*18,21,14,c);
        Pop(2);
    }
}

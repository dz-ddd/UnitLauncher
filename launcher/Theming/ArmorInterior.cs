using System;
using System.Windows;
using System.Windows.Media;

namespace Sequence;

public sealed partial class ArmorFrame
{
    ImageBrush _armorArt;
    bool _interiorEnabled=true;

    // Independent from the outer rails, so a plain reading surface is one tray click away.
    internal void EnableInterior(bool enabled)
    {
        if (_interiorEnabled==enabled) return;
        _interiorEnabled=enabled;
        _cache=null;
        InvalidateVisual();
    }

    // The source stays unmodified. Fade each still toward the center and away from the
    // toolbar and input field. The HUD window never receives clicks or inspects the text.
    static void Decal(DrawingContext d,ImageBrush art,Rect rect,bool left)
    {
        if (art==null) return;
        var center=new Point(left ? .36:.65,.39);
        var mask=new RadialGradientBrush {
            Center=center,GradientOrigin=center,RadiusX=.64,RadiusY=.60,
            GradientStops=new GradientStopCollection {
                new GradientStop(Color.FromArgb(left ? (byte)52:(byte)62,255,255,255),0),
                new GradientStop(Color.FromArgb(left ? (byte)37:(byte)48,255,255,255),.54),
                new GradientStop(Color.FromArgb(17,255,255,255),.80),
                new GradientStop(Colors.Transparent,1)
            }
        };
        var ends=new LinearGradientBrush(new GradientStopCollection {
            new GradientStop(Colors.Transparent,0),new GradientStop(Colors.White,.145),
            new GradientStop(Colors.White,.83),new GradientStop(Colors.Transparent,1)
        },90);
        d.PushOpacityMask(ends);
        d.PushOpacityMask(mask);
        d.DrawRectangle(art,null,rect);
        d.Pop();
        d.Pop();
    }

    void Interior(DrawingContext d,double w,double h)
    {
        if (w<330 || h<215) return;
        d.PushClip(new RectangleGeometry(new Rect(1,1,w-2,h-2)));
        double mid=h*.49;
        double right=Math.Min(w*.394,h*.66);
        double left=Math.Min(w*.277,h*.49);
        var red=((SolidColorBrush)_red).Color;
        Color Tint(byte a) => Color.FromArgb(a,red.R,red.G,red.B);
        var wash=new LinearGradientBrush(new GradientStopCollection {
            new GradientStop(Tint(24),0),new GradientStop(Tint(5),.24),
            new GradientStop(Tint(0),.46),new GradientStop(Tint(6),.76),
            new GradientStop(Tint(22),1)
        },0);
        Box(d,wash,1,35,w-2,h-36);
        Decal(d,_picture,new Rect(0,mid-left*.78,left,left*1.66),true);
        Decal(d,_armorArt,new Rect(w-right,mid-right*.68,right,right*1.5),false);
        DrawScope(d,w*.505,mid,Math.Min(.207*w,.293*h));

        // Narrow registration lines below the title bar leave all menu labels and buttons uncovered.
        for(int i=0;i<2;i++)
        {
            d.PushTransform(new MatrixTransform(i==0 ? 1:-1,0,0,1,i==0 ? 0:w,0));
            d.PushOpacity(.62);
            Plate(d,_red,0,35,w*.295,35,w*.295-8,38,w*.14,38,w*.14-5,42,0,42);
            Plate(d,_edge,0,35,w*.14,35,w*.14-4,37,0,37);
            Stripes(d,w*.31,35,(int)Math.Min(8,w*.085/10),4,_gold);
            Box(d,_red,w*.39,35,w*.11,1);
            Plate(d,_red,0,h-5,w*.18,h-5,w*.18+6,h,0,h);
            Box(d,_edge,0,h-6,w*.103,1);
            d.Pop();
            d.PushOpacity(.38);
            for (int n=-15;n<=15;n++)
            {
                double tick=n%5==0 ? 9:4;
                Box(d,n%5==0 ? _gold:_edge,2,mid+n*h*.018,tick,1);
            }
            Plate(d,_edge,1,mid-9,11,mid,1,mid+9);
            d.Pop();
            d.Pop();
        }
        d.Pop();
    }

    // One cached, open-center rangefinder. No continuously moving features behind the text.
    void DrawScope(DrawingContext d,double x,double y,double radius)
    {
        d.PushTransform(new TranslateTransform(x,y));
        d.PushOpacity(.086);
        d.DrawEllipse(null,new Pen(_red,1.2),new Point(),radius,radius);
        d.DrawEllipse(null,new Pen(_edge,1),new Point(),radius*.87,radius*.87);
        d.DrawEllipse(null,new Pen(_red,1.6),new Point(),radius*.625,radius*.625);
        for (int i=0;i<120;i++)
        {
            double length=i%10==0 ? 15:i%5==0 ? 9:4;
            d.PushTransform(new RotateTransform(i*3));
            Box(d,i%5==0 ? _gold:_edge,-.65,-radius-2-length,1.3,length);
            if(i%15==0)
            {
                double r=radius*.87;
                Plate(d,_red,-10,-r,10,-r,0,-r+12);
                Box(d,_red,-1,-radius*.75,2,radius*.27);
            }
            d.Pop();
        }
        for(int i=0;i<4;i++)
        {
            d.PushTransform(new RotateTransform(90*i));
            double r=radius*.91;
            var arc=new StreamGeometry();
            using(var path=arc.Open())
            {
                path.BeginFigure(new Point(-r*.6,-r*.8),false,false);
                path.ArcTo(new Point(r*.6,-r*.8),new Size(r,r),0,false,SweepDirection.Clockwise,true,false);
            }
            d.DrawGeometry(null,new Pen(_red,4),arc);
            d.Pop();
        }
        d.Pop();
        d.Pop();
    }
}

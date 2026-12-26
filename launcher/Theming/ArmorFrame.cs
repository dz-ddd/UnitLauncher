using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace Sequence;

/// <summary>Click-through artwork, external armor rails and a still pilot identification plate.</summary>
public sealed partial class ArmorFrame : FrameworkElement
{
    internal static readonly Thickness Sample=new(26,36,198,22);
    ArmorStyle _style;
    Brush _red,_edge,_gold,_green;
    ImageBrush _picture;
    Thickness _rails;
    double _scale;
    DrawingGroup _cache;
    Size _size;
    readonly Brush _black=Paint("#100F14"),_steel=Paint("#35323A"),_white=Paint("#FFF2DC"),
        _shadow=Paint("#4D0B14"),_line=Paint("#71616A");

    // The preview draws the same asset at half size, with a transparent opening for the sample UI.
    internal void SetTheme(InterfaceTheme theme,bool miniature=false)
    {
        _style=theme.Hud;
        _scale=miniature ? .5:1;
        _red=Paint(_style.Armor);
        _edge=Paint(theme.Dark["accent"]);
        _gold=Paint(theme.Dark["skill"]);
        _green=Paint(theme.Dark["added"]);
        _picture=_style.PortraitBrush(theme.Artwork);
        _armorArt=theme.ArmorArtwork!=null ? _style.PortraitBrush(theme.ArmorArtwork):null;
        RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);
        _cache=null;
        _rails=Sample;
        InvalidateVisual();
    }

    // The layout engine specifies available space on each side, in display-independent pixels.
    internal void SetRails(Thickness margins)
    {
        // A window translation leaves all of the drawing commands and the aperture unchanged.
        if (_rails==margins) return;
        _rails=margins;
        _cache=null;
        InvalidateVisual();
    }

    static Brush Paint(string hex) => new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));

    // Cache the entire still drawing. Only the clock text changes between repaints.
    protected override void OnRender(DrawingContext dc)
    {
        if (_style==null || ActualWidth<100 || ActualHeight<80) return;
        var size=new Size(ActualWidth/_scale,ActualHeight/_scale);
        dc.PushTransform(new ScaleTransform(_scale,_scale));
        if (_cache==null || size!=_size)
        {
            _size=size;
            _cache=new DrawingGroup();
            using (var frame=_cache.Open())
            {
                DrawShell(frame,size.Width,size.Height);
            }
            _cache.Freeze();
        }
        dc.DrawDrawing(_cache);
        double width=size.Width-_rails.Left-_rails.Right;
        if (_rails.Bottom>=18 && width>=530)
        {
            Label(dc,DateTime.Now.ToString("HH:mm:ss",CultureInfo.InvariantCulture),
                _rails.Left+width/2+62,size.Height-_rails.Bottom/2,12,_white);
        }
        dc.Pop();
    }

    // Polygons are expressed in local plate coordinates and mirrored for opposite rails.
    static void Plate(DrawingContext d,Brush fill,params double[] xy)
    {
        var g=new StreamGeometry();
        using (var ctx=g.Open())
        {
            ctx.BeginFigure(new Point(xy[0],xy[1]),true,true);
            for (int i=2;i<xy.Length;i+=2)
            {
                ctx.LineTo(new Point(xy[i],xy[i+1]),true,false);
            }
        }
        g.Freeze();
        d.DrawGeometry(fill,null,g);
    }

    static void Box(DrawingContext d,Brush color,double x,double y,double w,double h)
    {
        if (w>0 && h>0) d.DrawRectangle(color,null,new Rect(x,y,w,h));
    }

    // Center engraved labels and shrink a long template name to its instrument bay.
    static void Label(DrawingContext d,string text,double x,double y,double size,Brush color,double max=180)
    {
        if (string.IsNullOrEmpty(text)) return;
        var font=new Typeface(new FontFamily("Consolas"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal);
        var run=new FormattedText(text,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,font,size,color,1);
        if (run.Width>max) run.SetFontSize(size*max/run.Width);
        d.DrawText(run,new Point(x-run.Width/2,y-run.Height/2));
    }

    // Alternating safety stripes are drawn without textures or raster scaling.
    void Stripes(DrawingContext d,double x,double y,int count,double height,Brush color)
    {
        for (int i=0;i<count;i++,x+=10)
        {
            Plate(d,color,x,y+height,x+5,y,x+10,y,x+5,y+height);
        }
    }

    // Beveled fasteners, lit on their top edge.
    void Bolt(DrawingContext d,double x,double y)
    {
        d.DrawEllipse(_black,new Pen(_edge,1),new Point(x,y),4.1,4.1);
        d.DrawEllipse(_line,null,new Point(x,y),2.5,2.5);
        Box(d,_black,x-2,y-.6,4,1.2);
    }

    // Keep outside edges independently collapsible when the app touches a monitor boundary.
    void DrawShell(DrawingContext d,double w,double h)
    {
        double x=_rails.Left,y=_rails.Top;
        double width=w-x-_rails.Right,height=h-y-_rails.Bottom;
        if (width<120 || height<100) return;
        d.PushTransform(new TranslateTransform(x,y));
        var left=_rails.Left;
        var right=_rails.Right;
        bool leftPanel=left>90,rightPanel=right>90;
        if (_style.Interior && _interiorEnabled) Interior(d,width,height);
        Side(d,leftPanel ? 16:left,height);
        d.PushTransform(new MatrixTransform(-1,0,0,1,width,0));
        Side(d,rightPanel ? 16:right,height);
        d.Pop();
        if (rightPanel) Pilot(d,width+16,0,right-16,height);
        if (leftPanel) Pilot(d,-left,0,left-16,height);
        if (y>=30)
        {
            d.PushTransform(new TranslateTransform(-x,-y));
            Header(d,w,y);
            d.Pop();
        }
        else
        {
            Box(d,_red,0,0,width,2);
            if (width>=840)
            {
                double center=width/2+40;
                d.PushTransform(new TranslateTransform(center-168,0));
                Badge(d,336,25);
                d.Pop();
            }
        }
        double bottom=_rails.Bottom;
        Box(d,_red,0,height-2,width,2);
        if (bottom>=18)
        {
            Box(d,_black,-x,height,w,bottom);
            for(int n=0;n<2;n++)
            {
                d.PushTransform(new MatrixTransform(n==0 ? 1:-1,0,0,1,n==0 ? -x:w-x,height));
                double len=Math.Min(w*.28,285);
                Plate(d,_red,0,0,len,0,len-19,bottom-4,13,bottom-4);
                Plate(d,_edge,0,0,len-25,0,len-32,4,4,4);
                Box(d,_shadow,15,7,len-42,7);
                Stripes(d,19,7,Math.Min(8,(int)((len-45)/10)),7,_gold);
                for(int k=0;k<10 && len>200;k++) Box(d,_black,len-116+k*8,7,5,7);
                d.Pop();
            }
            if (width>=530)
            {
                Box(d,_black,width/2-119,height,238,bottom);
                Label(d,"SYS  //  LOCAL",width/2-57,height+bottom/2,11,_edge);
                Box(d,_green,width/2+4,height+6,4,9);
            }
        }
        d.Pop();
    }

    // Shoulder plates and illuminated instrument bay.
    void Header(DrawingContext d,double width,double h)
    {
        Plate(d,_black,0,12,12,0,width-12,0,width,12,width,h,0,h);
        double bay=Math.Min(420,width*.62);
        for(int n=0;n<2;n++)
        {
            d.PushTransform(new MatrixTransform(n==0 ? 1:-1,0,0,1,n==0 ? 0:width,0));
            double len=(width-bay)*.5+9;
            Plate(d,_shadow,0,14,16,1,len,1,len-24,h,0,h);
            Plate(d,_red,1,14,15,1,len-2,1,len-23,h-8,len*.65,h-8,len*.65-8,h-2,1,h-2);
            Plate(d,_edge,2,14,15,1,len-2,1,len-7,5,16,5);
            if (len>=125)
            {
                Bolt(d,15,h*.6);
                Plate(d,_black,28,10,111,10,101,24,28,24);
                Stripes(d,31,12,7,10,_gold);
                for(int i=130;i<len-48;i+=10) Box(d,_shadow,i,10,6,8);
                Bolt(d,len-32,14);
            }
            d.Pop();
        }
        d.PushTransform(new TranslateTransform((width-bay)/2,0));
        Badge(d,bay,h);
        d.Pop();
    }

    // Compact title-bar variant also fits maximized windows.
    void Badge(DrawingContext d,double width,double h)
    {
        Plate(d,_red,0,0,width,0,width-h+4,h, h-4,h);
        Plate(d,_black,7,0,width-7,0,width-h+1,h-3,h-1,h-3);
        Box(d,_red,width*.34,3,width*.32,h-8);
        Label(d,"UNIT "+_style.Unit,width*.5,h*.48,h*.63,_white,width*.29);
        Label(d,_style.Label,width*.20,h*.49,h*.37,_gold,width*.23);
        Label(d,"SYS  ONLINE",width*.78,h*.49,h*.35,_green,width*.22);
        Box(d,_green,width*.90,h*.34,4,h*.3);
    }

    // Vernier scale, inset red plates and cooling slots.
    void Side(DrawingContext d,double a,double h)
    {
        Box(d,_red,0,0,2,h);
        if (a<12) return;
        Box(d,_black,-a,0,a,h);
        Box(d,_edge,-3,0,2,h);
        double shoulder=Math.Min(137,h*.25);
        for(int n=0;n<2;n++)
        {
            d.PushTransform(new MatrixTransform(1,0,0,n==0 ? 1:-1,0,n==0 ? 0:h));
            Plate(d,_red,-a,0,-2,0,-2,shoulder,-a+5,shoulder-17,-a+5,shoulder-36,-a,shoulder-41);
            Plate(d,_edge,-a+1,1,-a+4,1,-a+4,shoulder-46,-a+1,shoulder-50);
            if (a>=20) Bolt(d,-a*.53,12);
            for(int i=29;i<shoulder-28;i+=8)
                Plate(d,_shadow,-a+5,i,-6,i+3,-6,i+8,-a+5,i+5);
            d.Pop();
        }
        int ticks=(int)((h/2-shoulder-5)/6);
        for (int i=-ticks;i<=ticks;i++)
        {
            double length=(a-5)*(i%10==0 ? .95:i%5==0 ? .68:.36);
            Box(d,i%5==0 ? _gold:_line,-length-4,h*.5+i*6,length,i%5==0 ? 2:1);
        }
        Plate(d,_edge,-a,h*.5-10,-3,h*.5,-a,h*.5+10);
    }

    // An opaque side panel is drawn only in unused space outside the client window.
    void Pilot(DrawingContext d,double x,double y,double w,double h)
    {
        d.PushTransform(new TranslateTransform(x,y));
        Box(d,_black,0,0,w,h);
        Box(d,_red,0,0,w,7);
        Box(d,_red,w-5,0,5,h);
        double banner=Math.Min(62,h*.115);
        Label(d,"PILOT   /   "+_style.Unit,w*.49,banner*.52,Math.Min(17,banner*.44),_gold,w*.84);
        double photo=Math.Min((w-16)*1.42,h*.53);
        var target=new Rect(5,banner,w-16,photo);
        if (_picture!=null)
        {
            d.DrawRectangle(_picture,new Pen(_edge,1),target);
        }
        double end=target.Bottom;
        Plate(d,_red,5,end-3,w-11,end-3,w-11,end+19,w-23,end+31,5,end+31);
        Label(d,_style.Pilot,w*.47,end+14,21,_white,w*.78);
        Box(d,_shadow,5,end+36,w-16,4);
        double room=h-end-47;
        if (room>60)
        {
            double mid=(end+40+h-16)/2;
            double r=Math.Min((w-29)/2,(room-16)*.49);
            var center=new Point(w*.48,mid);
            d.DrawEllipse(_shadow,new Pen(_red,1),center,r,r);
            d.DrawEllipse(_black,new Pen(_gold,1),center,r*.83,r*.83);
            for(int i=0;i<60;i++)
            {
                double t=i*Math.PI/30;
                double len=i%5==0 ? .75:.91;
                var v=new Vector(Math.Sin(t)*r,Math.Cos(t)*r);
                d.DrawLine(new Pen(i%5==0 ? _white:_edge,i%5==0 ? 1.8:1),center+v*len,center+v);
            }
            Label(d,_style.Unit,center.X,mid-r*.09,r*.9,_edge,r*1.2);
            Label(d,"LINK",center.X,mid+r*.41,r*.2,_green);
            if (room>r*2+75)
            {
                Label(d,"S Y N C   /   A",center.X,mid-r-26,11,_gold,w*.82);
                Stripes(d,12,mid+r+20,(int)((w-25)/10),10,_red);
            }
        }
        Box(d,_red,0,h-6,w,6);
        d.Pop();
    }
}

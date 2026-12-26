using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using static System.Math;

namespace Sequence;

internal sealed partial class Film
{
    public const double Duration = 7.2;
    public string Title = "ChatGPT";
    public string Caption = "起動完了";
    public string Unit = "01";
    public string Accent = "#ff6c19";

    const string Night = "#090708", Black = "#060606", Cream = "#fff4db";
    const string Red = "#ff321b", Green = "#75ffae", Orange = "#ff931f";
    const string Serif = "Times New Roman", Heavy = "Impact", Mono = "Consolas", Mincho = "SimSun";
    const double D = PI / 180;
    readonly Dictionary<string, SolidColorBrush> colors = new();
    readonly Dictionary<(string, double), Pen> pens = new();
    readonly Dictionary<(string, string), Geometry> letters = new();
    readonly Dictionary<(string, string), Brush> lights = new();
    DrawingContext g;

    static double Sat(double x) => Min(1, Max(0, x));
    static double Step(double t, double a, double b) => Sat((t - a) / (b - a));
    static double Ease(double t, double a, double b)
    {
        double k = Step(t, a, b);
        return k * k * (3 - 2 * k);
    }
    static double Hit(double t, double a, double b) => 1 - Pow(1 - Step(t, a, b), 4);
    static Point Polar(double angle, double radius) => new(radius * Cos(angle * D), radius * Sin(angle * D));
    static T Seal<T>(T item) where T : Freezable { item.Freeze(); return item; }

    SolidColorBrush Ink(string hex)
    {
        if (!colors.TryGetValue(hex, out var brush))
            colors[hex] = brush = Seal((SolidColorBrush)new BrushConverter().ConvertFromInvariantString(hex));
        return brush;
    }
    Pen Stroke(string color, double weight)
    {
        var key = (color, weight);
        if (!pens.TryGetValue(key, out var pen))
            pens[key] = pen = Seal(new Pen(Ink(color), weight) { LineJoin = PenLineJoin.Round });
        return pen;
    }
    void Move(double x, double y) => g.PushTransform(new TranslateTransform(x,y));
    void Zoom(double s) => g.PushTransform(new ScaleTransform(s,s));
    void Turn(double a) => g.PushTransform(new RotateTransform(a));
    void Alpha(double a) => g.PushOpacity(Sat(a));
    void Crop(double x, double y, double w, double h) => g.PushClip(new RectangleGeometry(new Rect(x,y,w,h)));
    void Pop(int layers = 1) { while (layers-- > 0) g.Pop(); }
    void Box(double x, double y, double w, double h, string c) =>
        g.DrawRectangle(Ink(c), null, new Rect(x, y, w, h));
    void Line(double x, double y, double u, double v, string c, double w = 1) =>
        g.DrawLine(Stroke(c, w), new Point(x,y), new Point(u,v));
    void Disc(double x, double y, double r, string c) =>
        g.DrawEllipse(Ink(c), null, new Point(x,y), r,r);
    void Ring(double r, string c, double w = 1) =>
        g.DrawEllipse(null, Stroke(c,w), new Point(),r,r);
    void Glow(double x, double y, double rx, double ry, string inner, string outer)
    {
        var key = (inner, outer);
        if (!lights.TryGetValue(key, out var brush))
            lights[key] = brush = Seal(new RadialGradientBrush(Ink(inner).Color, Ink(outer).Color));
        g.DrawEllipse(brush, null, new Point(x,y), rx,ry);
    }
    static StreamGeometry Path(Action<StreamGeometryContext> draw)
    {
        var path = new StreamGeometry();
        using (var p = path.Open()) draw(p);
        return Seal(path);
    }
    static Geometry Polyline(bool closed, params double[] xy) => Path(p =>
    {
        p.BeginFigure(new Point(xy[0],xy[1]), closed, closed);
        for (int i=2; i<xy.Length; i+=2)
            p.LineTo(new Point(xy[i],xy[i+1]),true,false);
    });
    void Shape(string color, params double[] xy) => g.DrawGeometry(Ink(color),null,Polyline(true,xy));
    void Wire(string color, double w, params double[] xy) => g.DrawGeometry(null,Stroke(color,w),Polyline(false,xy));
    void Arc(double r, double a, double span, string c, double w)
    {
        if (span < .01) return;
        var path = Path(p =>
        {
            p.BeginFigure(Polar(a,r),false,false);
            p.ArcTo(Polar(a+span,r),new Size(r,r),0,span>180,SweepDirection.Clockwise,true,false);
        });
        g.DrawGeometry(null,Stroke(c,w),path);
    }
    void Polygon(int sides, double r, double tilt, string c, double w=0)
    {
        var poly = Path(p =>
        {
            p.BeginFigure(Polar(tilt,r),true,true);
            for(int i=1;i<sides;i++) p.LineTo(Polar(tilt+i*360.0/sides,r),true,false);
        });
        if (w > 0) g.DrawGeometry(null,Stroke(c,w),poly);
        else g.DrawGeometry(Ink(c),null,poly);
    }
    // Outline typography gives predictable cap heights, including mixed Chinese and Latin labels.
    Geometry Type(string text, string font)
    {
        var key = (text,font);
        if (letters.TryGetValue(key, out var path)) return path;
        var face = new Typeface(new FontFamily(font + ", SimSun"), FontStyles.Normal,
            font==Heavy || font==Mincho ? FontWeights.Normal : FontWeights.Bold, FontStretches.Normal);
        var type = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            face, 128, Brushes.White, 1);
        return letters[key] = Seal(type.BuildGeometry(new Point()));
    }
    void Label(string s, double x, double y, double w, double h, string c, string font = Mono, double bold = 0)
    {
        var geo = Type(s,font);
        var b = geo.Bounds;
        // While typing, the live preview may temporarily have no visible glyphs.
        if (b.IsEmpty || b.Width==0 || b.Height==0) return;
        double sx = w/b.Width, sy = h/b.Height;
        g.PushTransform(new MatrixTransform(sx,0,0,sy,x-b.Left*sx,y-b.Top*sy));
        g.DrawGeometry(Ink(c), bold > 0 ? Stroke(c,bold) : null, geo);
        Pop();
    }
    void Cross(double x, double y, double r, string c, double w = 1)
    {
        Line(x-r,y,x+r,y,c,w);
        Line(x,y-r,x,y+r,c,w);
    }
    void Stripes(double x, double y, double w, double h, double pitch, double phase, string c)
    {
        Crop(x,y,w,h);
        for (double i=x-h-pitch+phase%pitch; i<x+w; i+=pitch)
            Shape(c, i,y+h,i+pitch*.56,y+h,i+h+pitch*.56,y,i+h,y);
        Pop();
    }
    void Marks(double r, int n, double length, double offset, string c, double thickness)
    {
        var segments = Path(p =>
        {
            for(int i=0;i<n;i++)
            {
                double a=i*360.0/n+offset;
                p.BeginFigure(Polar(a,r),false,false);
                p.LineTo(Polar(a,r+length),true,false);
            }
        });
        g.DrawGeometry(null,Stroke(c,thickness),segments);
    }
}

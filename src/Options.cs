using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Sequence;

internal sealed class Options
{
    static readonly string Config=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"sequence.xml");
    public readonly Film Art = new();
    public double Seconds=Film.Duration;
    public bool Sound=true;
    public static readonly string[] Palette = { "#ff6c19", "#bf96ff", "#83e3ff", "#ffe052" };

    public static Options Load()
    {
        if(!File.Exists(Config)) return new Options();
        var root=XElement.Load(Config);
        var result=new Options {
            Seconds=(double)root.Element("seconds"),
            Sound=(bool)root.Element("sound"),
            Art={
                Title=(string)root.Element("title"),
                Caption=(string)root.Element("caption"),
                Unit=(string)root.Element("unit"),
                Accent=(string)root.Element("accent")
            }
        };
        result.Check();
        return result;
    }

    public void Check()
    {
        if (string.IsNullOrWhiteSpace(Art.Title) || Art.Title.Length>16)
            throw new ArgumentException("请将片尾主标题设为 1–16 个字符。");
        if (string.IsNullOrWhiteSpace(Art.Caption) || Art.Caption.Length>8)
            throw new ArgumentException("请将片尾副标题设为 1–8 个字符。");
        if (Art.Unit==null || !Regex.IsMatch(Art.Unit,@"\A[A-Z0-9]{2}\z"))
            throw new ArgumentException("请用两位数字或大写英文字母填写机体编号。");
        if (!Palette.Contains(Art.Accent))
            throw new ArgumentException("请从四种仪表颜色里选择一种。");
        if (!(Seconds>=3.6 && Seconds<=12))
            throw new ArgumentException("播放时间需在 3.6 至 12 秒之间。");
    }

    public void Save()
    {
        var root=new XElement("sequence",
            new XElement("title",Art.Title),new XElement("caption",Art.Caption),
            new XElement("unit",Art.Unit),new XElement("accent",Art.Accent),
            new XElement("seconds",Seconds),new XElement("sound",Sound));
        root.Save(Config);
    }
}

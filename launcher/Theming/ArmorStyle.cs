using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Sequence;

/// <summary>Optional GPT frame metadata. No HTML, commands or arbitrary resource paths.</summary>
internal sealed class ArmorStyle
{
    public string Unit { get; set; }
    public string Label { get; set; }
    public string Armor { get; set; }
    public string Pilot { get; set; }="";
    public string Portrait { get; set; }="";
    public string PortraitAlign { get; set; }="center";
    public bool Interior { get; set; }

    // Keep the narrow instrument text within its available width.
    internal void Validate()
    {
        if (Unit==null || !Regex.IsMatch(Unit,@"^[A-Z0-9]{1,3}\z"))
            throw new InvalidDataException("hud.unit 需要 1 到 3 位数字或大写字母");
        if (string.IsNullOrWhiteSpace(Label) || Label.Length>18 || Pilot?.Length>15)
            throw new InvalidDataException("hud.label 最多 18 字，hud.pilot 最多 15 字");
        if (Armor==null || !Regex.IsMatch(Armor,@"^#[a-fA-F0-9]{6}\z"))
            throw new InvalidDataException("hud.armor 需要 #RRGGBB 颜色");
        if (!string.IsNullOrEmpty(Portrait) && Portrait!="asuka")
            throw new InvalidDataException("hud.portrait 支持 asuka 或空字符串，自定义头像请用 portrait.png");
        if (PortraitAlign!="top" && PortraitAlign!="center" && PortraitAlign!="bottom")
            throw new InvalidDataException("hud.portraitAlign 需要 top、center 或 bottom");
    }

    // Keep the whole source image so shorter windows can crop around the selected edge.
    internal ImageBrush PortraitBrush(byte[] bytes)
    {
        var source=Picture(bytes);
        if (source==null) return null;
        var brush=new ImageBrush(source) {
            Stretch=Stretch.UniformToFill,
            AlignmentY=PortraitAlign switch {
                "top"=>AlignmentY.Top, "bottom"=>AlignmentY.Bottom, _=>AlignmentY.Center
            }
        };
        brush.Freeze();
        return brush;
    }

    // Retain the legacy fallback only for templates that explicitly request it.
    ImageSource Picture(byte[] bytes)
    {
        if (bytes==null)
        {
            return Portrait=="asuka" ? PilotPrint.Picture:null;
        }
        using var stream=new MemoryStream(bytes,false);
        var bitmap=bytes.Length>2 && bytes[0]==0xff && bytes[1]==0xd8
            ? new JpegBitmapDecoder(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad).Frames[0]
            : new PngBitmapDecoder(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad).Frames[0];
        bitmap.Freeze();
        return bitmap;
    }
}

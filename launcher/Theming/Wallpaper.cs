using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Sequence;

/// <summary>Turn local vector templates into self-contained SVG images. Motion is opt-out at OS level.</summary>
internal static class Wallpaper
{
    static readonly XNamespace Svg="http://www.w3.org/2000/svg";
    static readonly HashSet<string> Elements=new(("svg defs g path circle ellipse rect line polyline polygon "+
        "linearGradient radialGradient stop").Split(' '));
    static readonly HashSet<string> Attributes=new(("id class viewBox xmlns preserveAspectRatio width height "+
        "x y x1 x2 y1 y2 cx cy r rx ry fx fy d transform points fill fill-opacity stroke stroke-width "+
        "stroke-linecap stroke-linejoin stroke-dasharray stroke-dashoffset stroke-opacity opacity fill-rule "+
        "gradientUnits gradientTransform offset stop-color stop-opacity").Split(' '));

    // Only the fixed stylesheet is included. No scripts, remote references or user CSS run in the host.
    const string Motion=@"
    @media (prefers-reduced-motion: no-preference) {
      .orbit { transform-origin: 0 0; animation: roll 115s linear infinite }
      .retro { transform-origin: 0 0; animation: roll 82s linear infinite reverse }
      .pulse { animation: light 7s ease-in-out infinite alternate }
      .drift { animation: float 24s ease-in-out infinite alternate }
      .glide { animation: streak 21s linear infinite }
    }
    @keyframes roll { to { transform:rotate(360deg) } }
    @keyframes light { from { opacity:.38 } to { opacity:1 } }
    @keyframes float { to { transform:translate(-12px,8px) } }
    @keyframes streak { 0%,68% {opacity:0} 71% {opacity:.85} 82%,100% { opacity:0; transform:translate(-350px,150px) } }";

    // A self-contained, script-free viewer. The image bytes are the same as in the installed plugin.
    internal static string Preview(InterfaceTheme theme,string mode)
    {
        var c=theme.Colors(mode);
        string name=WebUtility.HtmlEncode(theme.Name);
        string first=theme.Artwork!=null || theme.Wallpapers.ContainsKey("home-"+mode) ? "home":"chat";
        string Slide(string view,string label)
        {
            string image;
            if (theme.Artwork!=null)
            {
                string alpha=NativeThemes.Opacity(mode,view).ToString(System.Globalization.CultureInfo.InvariantCulture);
                image="style='opacity:"+alpha+"' src='data:image/png;base64,"+Convert.ToBase64String(theme.Artwork)+"'";
            }
            else
            {
                if (!theme.Wallpapers.TryGetValue(view+"-"+mode,out var svg)) return "";
                image="src='data:image/svg+xml;base64,"+Convert.ToBase64String(Encoding.UTF8.GetBytes(svg))+"'";
            }
            return "<input type=radio name=scene id="+view+(first==view ? " checked":"")+">"+
                "<label for="+view+">"+label+"</label><img alt='"+label+"' "+image+">";
        }
        return "<!doctype html><html lang=zh-CN><meta charset=utf-8><meta name=viewport content='width=device-width'>"+
            "<meta http-equiv=Content-Security-Policy content=\"default-src 'none'; img-src data:; style-src 'unsafe-inline'\">"+
            "<title>"+name+" · 壁纸预览</title><style>"+
            "body{margin:0;background:"+c["surface"]+";color:"+c["ink"]+";font:14px 'Microsoft YaHei UI',sans-serif}"+
            "main{display:flex;align-items:center;gap:5px;margin:4vh auto;width:max-content;border-radius:30px;padding:5px;"+
            "background:"+c["panel"]+";border:1px solid "+c["line"]+"}b{margin:0 16px;font-size:14px}"+
            "label{cursor:pointer;padding:7px 18px;border-radius:24px}input{position:absolute;opacity:0}"+
            "input:checked+label{background:"+c["accent"]+";color:"+c["onAccent"]+"}input:focus-visible+label{outline:2px solid}"+
            "img{display:none;position:fixed;inset:0;width:100%;height:100%;object-fit:cover;z-index:-1}"+
            "input:checked+label+img{display:block}@media(max-width:460px){b{display:none}}</style>"+
            "<main><b>"+name+"</b>"+Slide("home","首页")+Slide("chat","聊天")+"</main></html>";
    }

    // Allow simple vector geometry and internal gradient references only.
    internal static string Render(string source,Dictionary<string,string> colors)
    {
        using var reader=XmlReader.Create(new StringReader(source),new XmlReaderSettings {
            DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,IgnoreWhitespace=true });
        var root=XElement.Load(reader);
        if (root.Name!=Svg+"svg" || root.DescendantNodes().Any(n=>n is not XElement && n is not XComment))
            throw new InvalidDataException("壁纸仅支持简单的 SVG 矢量图形。");
        foreach (var node in root.DescendantsAndSelf())
        {
            if (node.Name.Namespace!=Svg || !Elements.Contains(node.Name.LocalName))
                throw new InvalidDataException("不支持的 SVG 元素  "+node.Name);
            foreach (var attr in node.Attributes())
            {
                if (attr.IsNamespaceDeclaration && attr.Name=="xmlns" && attr.Value==Svg.NamespaceName) continue;
                if (!Attributes.Contains(attr.Name.ToString()))
                    throw new InvalidDataException("不支持的 SVG 属性  "+attr.Name);
                string value=attr.Value;
                if (value.StartsWith("{{",StringComparison.Ordinal) && value.EndsWith("}}",StringComparison.Ordinal)
                    && colors.TryGetValue(value.Substring(2,value.Length-4),out var hex))
                {
                    attr.Value=hex;
                    continue;
                }
                if (attr.Name=="fill" || attr.Name=="stroke" || attr.Name=="stop-color")
                {
                    if (Regex.IsMatch(value,@"^(?:none|#[A-Fa-f0-9]{6}|url\(#[a-zA-Z0-9_-]+\))$")) continue;
                }
                else if (Regex.IsMatch(value,@"^[a-zA-Z0-9 .,%()+\s-]+$")) continue;
                throw new InvalidDataException("无效的 SVG 属性值  "+attr.Name+"="+value);
            }
        }
        root.AddFirst(new XElement(Svg+"style",Motion));
        return root.ToString();
    }
}

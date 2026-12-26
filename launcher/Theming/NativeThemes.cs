using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;

namespace Sequence;

/// <summary>Translate a template into the two desktop clients' own portable formats.</summary>
internal static class NativeThemes
{
    public const string Prefix="codex-theme-v1:";
    public static readonly string Plugins=Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".gemini","config","plugins");

    // ChatGPT imports one light or dark definition at a time.
    public static string ChatGpt(InterfaceTheme item,string mode)
    {
        var c=item.Colors(mode);
        return Prefix+new JavaScriptSerializer().Serialize(new {
            codeThemeId=item.CodeThemeId,
            theme=new {
                accent=c["accent"],accentSource="custom",contrast=item.Contrast,
                fonts=new { code=item.CodeFont,ui=item.UiFont },
                ink=c["ink"],opaqueWindows=item.OpaqueWindows,
                semanticColors=new { diffAdded=c["added"],diffRemoved=c["removed"],skill=c["skill"] },
                surface=c["surface"]
            },
            variant=mode
        });
    }

    // Chat uses a dimmer layer so syntax and long messages stay legible.
    internal static double Opacity(string mode,string view) =>
        mode=="dark" ? (view=="home" ? .83:.26):(view=="home" ? .30:.13);

    // A single app plugin contains both modes. No commands, scripts or executable files are copied.
    public static Dictionary<string,string> Antigravity(InterfaceTheme item)
    {
        var json=new JavaScriptSerializer();
        var files=new Dictionary<string,string>();
        var name="unit-launcher-"+item.Id;
        files.Add("plugin.json",json.Serialize(new Dictionary<string,object> {
            ["$schema"]="https://antigravity.google/schemas/v1/plugin.json",
            ["name"]=name, ["displayName"]=item.Name, ["version"]=item.Version,
            ["description"]=item.Description, ["author"]=new { name="Unit Launcher" }
        }));
        foreach (string mode in new[]{"dark","light"})
        {
            var id=name+"-"+mode;
            var c=item.Colors(mode);
            var wallpapers=new Dictionary<string,object>();
            foreach (var view in new[]{"home","chat"})
            {
                string key=view+"-"+mode;
                if (item.Artwork!=null)
                {
                    double alpha=Opacity(mode,view);
                    wallpapers[view]=new { src="assets/"+item.ImageFile,rendering="auto",opacity=alpha,
                        opacityDefault=alpha,opacityStrong=Math.Min(1,alpha*1.25) };
                    continue;
                }
                if (!item.Wallpapers.TryGetValue(key,out var svg)) continue;
                string src="assets/"+key+".auto.svg";
                files.Add(src,svg);
                wallpapers[view]=view=="home" ? new { src,rendering="auto",opacity=1 } :
                    new { src,rendering="auto",opacity=.72,opacityDefault=.72,opacityStrong=1 };
            }
            var seeds=new {
                background=c["surface"],foreground=c["ink"],primary=c["accent"],primaryForeground=c["onAccent"],
                codeForeground=c["skill"],sidebar=c["sidebar"]+"f5",card=c["panel"]+"f5",homeGlow=c["skill"]+"20",
                border=c["line"]+"cf",cardBorder=c["line"]+"df",link=c["skill"],success=c["added"],
                warning=c["accent"],error=c["removed"],sidebarStrong=c["sidebar"]+"fc",cardStrong=c["panel"]+"fc",
                borderStrong=c["muted"]+"b0",cardBorderStrong=c["muted"]+"c9"
            };
            var syntax=new {
                comment=c["muted"],punctuation=c["muted"],property=c["skill"],deleted=c["removed"],
                inserted=c["added"],tag=c["removed"],constant=c["violet"],number=c["violet"],@string=c["added"],
                attrName=c["skill"],builtin=c["skill"],@operator=c["removed"],variable=c["ink"],
                attrValue=c["added"],keyword=c["accent"],function=c["skill"],className=c["violet"],regex=c["accent"]
            };
            files.Add("themes/"+id+".json",json.Serialize(new { id,label=item.Name,mode,seeds,syntax,wallpapers }));
        }
        return files;
    }
}

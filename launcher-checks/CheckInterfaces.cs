using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Xml.Linq;

namespace Sequence;

/// <summary>Render the real picker and test the client file formats without changing either application's settings.</summary>
internal static partial class Checks
{
    // Export exactly the same definitions as the graphical buttons, including offline previews.
    static void ExportThemes(string folder)
    {
        foreach (var theme in BuiltIns())
        {
            Console.WriteLine("Exported "+ThemeFiles.Publish(theme,folder));
            if (theme.IsGpt || (theme.Wallpapers.Count==0 && theme.Artwork==null)) continue;
            foreach (var mode in new[]{"dark","light"})
                File.WriteAllText(Path.Combine(folder,theme.Id+"-"+mode+".html"),Wallpaper.Preview(theme,mode));
        }
    }

    // A broken bundled definition must fail the build, even though the picker can isolate bad personal files.
    static InterfaceTheme[] BuiltIns()
    {
        var errors=new List<string>();
        var themes=new[]{"gpt","antigravity"}.SelectMany(id=>
            InterfaceTheme.Scan(id,errors,InterfaceTheme.BuiltIn)).ToArray();
        if (errors.Count>0) throw new InvalidDataException(string.Join("\n",errors));
        return themes;
    }

    // Relative luminance of opaque UI colors.
    static double Light(string value)
    {
        var color=(Color)ColorConverter.ConvertFromString(value);
        double Linear(double b) => b<=.04045 ? b/12.92:Math.Pow((b+.055)/1.055,2.4);
        return .2126*Linear(color.R/255.0)+.7152*Linear(color.G/255.0)+.0722*Linear(color.B/255.0)+.05;
    }

    // Use the emitted values, including semantic colors, on the actual panel and primary button.
    static void Contrast(InterfaceTheme item,string mode)
    {
        var c=item.Colors(mode);
        double Ratio(string a,string b)
        {
            double ratio=Light(c[a])/Light(c[b]);
            return Math.Max(ratio,1/ratio);
        }
        var text=new[]{"ink","added","removed","skill","accent"};
        double lowest=text.Min(k=>Ratio(k,"surface"));
        if (!item.IsGpt)
            lowest=Math.Min(Math.Min(lowest,Ratio("onAccent","accent")),
                text.Concat(new[]{"muted","violet"}).Min(k=>Ratio(k,"panel")));
        Require(lowest>=4.5,$"{item.Id} {mode} core contrast {lowest:0.00}");
    }

    // Exercise real physical placement with a clear aperture at desktop and compact widths.
    static void CheckArmor(InterfaceTheme theme)
    {
        var desktop=new System.Drawing.Rectangle(0,0,3840,2080);
        var window=new System.Drawing.Rectangle(79,184,1838,1293);
        var rails=ArmorHost.Rails(window,desktop,1.5,true);
        Require(rails.Right==242 && rails.Top==36 && rails.Left==27,"150% DPI right pilot placement");
        window.X=1910;
        Require(ArmorHost.Rails(window,desktop,1.5,true).Left==242,"move pilot clear of screen edge");
        Require(ArmorHost.Rails(desktop,desktop,1.5,true)==new Thickness(),"maximized compact trim");
        foreach(bool compact in new[]{false,true})
        {
            var trim=new ArmorFrame();
            trim.SetTheme(theme);
            trim.SetRails(compact ? new Thickness():rails);
            var size=new Size(1494,920);
            trim.Measure(size);
            trim.Arrange(new Rect(size));
            trim.UpdateLayout();
            var pixels=Bitmap(1494,920,dc=>dc.DrawRectangle(new VisualBrush(trim) {
                ViewboxUnits=BrushMappingMode.Absolute, Viewbox=new Rect(size)
            },null,new Rect(size)));
            var center=new byte[4];
            pixels.CopyPixels(new Int32Rect(645,435,1,1),center,4,0);
            Require(center[3]<=38,"center stays legible "+compact);
            var pilot=new Int32Rect(184,383,1,1);
            pixels.CopyPixels(pilot,center,4,0);
            Require(center[3]>=20 && center[3]<=84,"visible translucent pilot "+compact);
            trim.EnableInterior(false);
            trim.Measure(size);
            trim.Arrange(new Rect(size));
            trim.UpdateLayout();
            var clean=Bitmap(1494,920,dc=>dc.DrawRectangle(new VisualBrush(trim) {
                ViewboxUnits=BrushMappingMode.Absolute, Viewbox=new Rect(size)
            },null,new Rect(size)));
            clean.CopyPixels(pilot,center,4,0);
            Require(center[3]==0,"interior switch "+compact);
            File.WriteAllBytes(Output+(compact ? "hud-compact":"hud-full")+".png",Png(pixels));
        }
    }

    // Check round trips and simulate a user editing installed files between releases.
    static void CheckInterfaces()
    {
        string temp=Directory.CreateDirectory(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
            "sandbox","ui-"+Guid.NewGuid().ToString("N"))).FullName;
        var errors=new List<string>();
        var themes=BuiltIns();
        var gpt=themes.Single(t=>t.Target=="gpt" && t.Id=="unit-02");
        var ag=themes.Single(t=>t.Target=="antigravity" && t.Id=="mark-06");
        CheckArmor(gpt);
        Require(!InterfaceTheme.Supports("gemini") && !InterfaceTheme.Supports("windows"),"UI scope");
        var json=new JavaScriptSerializer();
        var files=NativeThemes.Antigravity(ag);
        var manifest=json.Deserialize<Dictionary<string,object>>(files["plugin.json"]);
        Require((string)manifest["name"]=="unit-launcher-mark-06" && files.Count==3 &&
            !manifest.ContainsKey("hooks") && !manifest.ContainsKey("skills"),"theme-only plugin");
        foreach (string mode in new[]{"dark","light"})
        {
            var payload=NativeThemes.ChatGpt(gpt,mode);
            var doc=json.Deserialize<Dictionary<string,object>>(payload.Substring(NativeThemes.Prefix.Length));
            var theme=(Dictionary<string,object>)doc["theme"];
            var semantic=(Dictionary<string,object>)theme["semanticColors"];
            Require(payload.StartsWith("codex-theme-v1:") && (string)doc["variant"]==mode && (string)doc["codeThemeId"]=="codex"
                && (string)theme["accent"]==gpt.Colors(mode)["accent"] && (string)semantic["diffAdded"]==gpt.Colors(mode)["added"]
                && (int)theme["contrast"]==68 && (string)((Dictionary<string,object>)theme["fonts"])["code"]=="Consolas",
                mode+" GPT import round trip");
            var preset=json.Deserialize<Dictionary<string,object>>(files["themes/unit-launcher-mark-06-"+mode+".json"]);
            var walls=(Dictionary<string,object>)preset["wallpapers"];
            Require((string)preset["mode"]==mode && (string)preset["label"]==ag.Name &&
                ((Dictionary<string,object>)preset["syntax"]).Count==18 && walls.Count==2,mode+" Antigravity preset");
            foreach (string view in new[]{"home","chat"})
            {
                var src=(string)((Dictionary<string,object>)walls[view])["src"];
                Require(src=="assets/wallpaper.png" && ag.Artwork.Length>0,"PNG "+view+" "+mode);
                var svg=ag.Wallpapers[view+"-"+mode];
                Require(XElement.Parse(svg).Name.LocalName=="svg" && !svg.Contains("{{") &&
                    svg.Contains("prefers-reduced-motion"),"vector fallback "+view+" "+mode);
                File.WriteAllText(Output+view+"-"+mode+".svg",svg);
            }
            File.WriteAllText(Output+ag.Id+"-"+mode+".html",Wallpaper.Preview(ag,mode));
            Contrast(gpt,mode);
            Contrast(ag,mode);
        }
        string root=Path.Combine(temp,"templates");
        var duplicate=gpt.Duplicate(root);
        var portrait=gpt.Hud.PortraitBrush(gpt.Artwork);
        Require(portrait.ImageSource is System.Windows.Media.Imaging.BitmapSource original &&
            original.PixelWidth==2160 && original.PixelHeight==3840 &&
            gpt.Hud.Interior && gpt.ArmorArtwork!=null &&
            File.ReadAllBytes(Path.Combine(duplicate,"armor.png")).SequenceEqual(gpt.ArmorArtwork),"4K portrait and interior copy");
        Require(portrait!=null && portrait.AlignmentY==AlignmentY.Top &&
            portrait.Stretch==Stretch.UniformToFill && portrait.ImageSource is System.Windows.Media.Imaging.BitmapSource &&
            File.ReadAllBytes(Path.Combine(duplicate,gpt.ImageFile)).SequenceEqual(gpt.Artwork),"GPT portrait and clone");
        Require(new ArmorStyle().PortraitBrush(gpt.Artwork).AlignmentY==AlignmentY.Center,"existing portrait alignment");
        File.WriteAllBytes(Output+"asuka.png",Png(Bitmap(315,447,d=>
            d.DrawRectangle(portrait,null,new Rect(0,0,315,447)))));
        var file=Path.Combine(duplicate,"theme.json");
        File.WriteAllText(file,File.ReadAllText(file).Replace(gpt.Dark["accent"],"#35CCFF"));
        var second=ag.Duplicate(root);
        Require(File.ReadAllBytes(Path.Combine(second,ag.ImageFile)).SequenceEqual(ag.Artwork),"clone PNG");
        File.Delete(Path.Combine(second,ag.ImageFile));
        var agFile=Path.Combine(second,"theme.json");
        File.WriteAllText(agFile,File.ReadAllText(agFile).Replace(ag.Dark["accent"],"#DE6240"));
        var custom=InterfaceTheme.Scan("antigravity",errors,root).Single();
        var newFiles=NativeThemes.Antigravity(custom);
        Require(newFiles["assets/home-dark.auto.svg"].Contains("#DE6240") &&
            newFiles.ContainsKey("themes/unit-launcher-antigravity-custom-1-light.json"),
            "cloned wallpaper and stable independent plugin ID");
        File.WriteAllText(Path.Combine(second,"home.svg"),"<svg xmlns='http://www.w3.org/2000/svg'><script/></svg>");
        var broken=Directory.CreateDirectory(Path.Combine(root,"bad")).FullName;
        File.WriteAllText(Path.Combine(broken,"theme.json"),"{oops");
        var valid=InterfaceTheme.Scan("gpt",errors,InterfaceTheme.BuiltIn,root);
        Require(valid.Count>=2 && errors.Count==1 && valid.Last().Name!=gpt.Name &&
            NativeThemes.ChatGpt(valid.Last(),"dark").Contains("#35CCFF"),"clone, recolor and skip malformed JSON");
        errors.Clear();
        Require(InterfaceTheme.Scan("antigravity",errors,root).Count==0 && errors.Count==2,"reject executable SVG");
        File.WriteAllText(file,File.ReadAllText(file).Replace("#35CCFF","#broken"));
        errors.Clear();
        Require(InterfaceTheme.Scan("gpt",errors,root).Count==0 &&
            errors.Any(message=>message.Contains("dark.accent")),"locate invalid palette field");
        string plug=Path.Combine(temp,"plugins");
        var folder=ThemeFiles.Publish(ag,plug);
        Require(File.ReadAllBytes(Path.Combine(folder,"assets",ag.ImageFile)).SequenceEqual(ag.Artwork),"plugin PNG bytes");
        Require(ThemeFiles.Publish(ag,plug)==folder,"idempotent plugin install");
        ag.Version="1.3.1";
        // A directory used as the working directory cannot be moved on Windows.
        string origin=Environment.CurrentDirectory;
        try
        {
            Environment.CurrentDirectory=folder;
            ThemeFiles.Publish(ag,plug);
        }
        finally { Environment.CurrentDirectory=origin; }
        var plugin=Path.Combine(folder,"plugin.json");
        Require(File.ReadAllText(plugin).Contains("1.3.1"),"managed update");
        File.AppendAllText(plugin," ");
        bool guarded=false;
        try { ThemeFiles.Publish(ag,plug); }
        catch (IOException) { guarded=true; }
        Require(guarded && File.ReadAllText(plugin).EndsWith(" "),"preserve edited plugin");
        string foreign=Directory.CreateDirectory(ThemeFiles.Folder(custom,plug)).FullName;
        string conflict=Path.Combine(foreign,"plugin.json");
        File.WriteAllText(conflict,"other");
        guarded=false;
        try { ThemeFiles.Publish(custom,plug); }
        catch (IOException) { guarded=true; }
        Require(guarded && File.ReadAllText(conflict)=="other","preserve unowned plugin");
        foreach (var item in new[]{gpt,ag})
        {
            var panel=new ThemeWindow(new Profile(Destination.Parse(item.Target)),InterfaceTheme.BuiltIn);
            Require(panel.Library.Items.Count>=1 && panel.Warnings.Visibility==Visibility.Collapsed,"picker discovery "+item.Target);
            for (int i=0;i<panel.Library.Items.Count;i++)
            {
                var candidate=(InterfaceTheme)((ListBoxItem)panel.Library.Items[i]).Tag;
                if (candidate.Id==item.Id) panel.Library.SelectedIndex=i;
            }
            foreach (var mode in new[]{"dark","light"})
            {
                var button=mode=="dark" ? panel.Dark:panel.Light;
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                var element=(FrameworkElement)panel.Content;
                var size=new Size(942,628);
                element.Measure(size);
                element.Arrange(new Rect(size));
                element.UpdateLayout();
                File.WriteAllBytes(Output+"ui-"+item.Target+"-"+mode+".png",
                    Png(Bitmap(942,628,d=>d.DrawRectangle(new VisualBrush(element),null,new Rect(size)))));
                Require(panel.Heading.Text==item.Name && panel.Swatches.Children.Count==5 &&
                    ((SolidColorBrush)panel.Resources["Surface"]).Color.ToString()=="#FF"+item.Colors(mode)["surface"].Substring(1),
                    item.Target+" "+mode+" WPF preview");
            }
            panel.Close();
        }
    }
}

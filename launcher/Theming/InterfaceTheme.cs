using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Media.Imaging;

namespace Sequence;

/// <summary>A versioned, data-only template. The folder name is the stable ID for both variants.</summary>
internal sealed class InterfaceTheme
{
    public static readonly string BuiltIn=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Themes");
    public static readonly string Personal=Path.Combine(Program.Folder,"Themes");
    public int Format { get; set; }
    public string Target { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public string Version { get; set; }
    public Dictionary<string,string> Dark { get; set; }
    public Dictionary<string,string> Light { get; set; }
    public string CodeThemeId { get; set; }="codex";
    public string CodeFont { get; set; }
    public string UiFont { get; set; }
    public int Contrast { get; set; }=60;
    public bool OpaqueWindows { get; set; }=true;
    // Optional, independent window trim. Older color-only templates remain valid.
    public ArmorStyle Hud { get; set; }
    internal byte[] Artwork { get; private set; }
    internal byte[] ArmorArtwork { get; private set; }
    internal string ImageFile { get; private set; }
    internal string Folder { get; private set; }
    internal string Id => Path.GetFileName(Folder);
    internal bool IsGpt => Target=="gpt";
    internal readonly Dictionary<string,string> Wallpapers=new();

    // Keep unsupported clients out of the UI and the discovery process.
    public static bool Supports(string target) => target=="gpt" || target=="antigravity";

    // Templates contain small JSON documents and optional, local SVG artwork.
    static string Read(string path)
    {
        var file=new FileInfo(path);
        if ((file.Attributes & FileAttributes.ReparsePoint)!=0 || file.Length>512*1024)
        {
            throw new InvalidDataException("需要小于 512 KB 的本地文件  "+file.Name);
        }
        return File.ReadAllText(path);
    }

    // Isolate malformed or future-version templates so other entries are still usable.
    public static List<InterfaceTheme> Scan(string target,List<string> errors,params string[] roots)
    {
        var entries=new List<InterfaceTheme>();
        if (!Supports(target))
        {
            return entries;
        }
        foreach (string root in roots)
        {
            if (!Directory.Exists(root)) continue;
            string[] folders;
            try { folders=Directory.GetDirectories(root); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                errors.Add(ex.Message);
                continue;
            }
            foreach (var folder in folders.OrderBy(f=>f,StringComparer.Ordinal))
            {
                try
                {
                    if ((File.GetAttributes(folder) & FileAttributes.ReparsePoint)!=0) continue;
                    var path=Path.Combine(folder,"theme.json");
                    if (!File.Exists(path)) continue;
                    var item=new JavaScriptSerializer { RecursionLimit=10 }.Deserialize<InterfaceTheme>(Read(path))
                        ?? throw new InvalidDataException("清单为空");
                    if (!Supports(item.Target)) throw new InvalidDataException("target 需要 gpt 或 antigravity");
                    if (item.Target!=target) continue;
                    item.Folder=folder;
                    item.Validate();
                    if (entries.Any(t=>t.Id==item.Id)) throw new InvalidDataException("目录名已占用，请重命名");
                    entries.Add(item);
                }
                catch (Exception ex)
                {
                    errors.Add(Path.GetFileName(folder)+"  ·  "+ex.GetBaseException().Message);
                }
            }
        }
        return entries;
    }

    // Both the preview and native exporters consume these same validated color names.
    void Validate()
    {
        if (Format!=1 || Id.Length>40 || !Regex.IsMatch(Id,@"^[a-z][a-z0-9]*(?:-[a-z0-9]+)*$"))
            throw new InvalidDataException("需要 format 1，目录名限 40 位小写英文、数字和连字符，以字母开头");
        if (string.IsNullOrWhiteSpace(Name) || Name.Length>48)
            throw new InvalidDataException("name 需要 1 至 48 个字符");
        if (string.IsNullOrWhiteSpace(Description) || Description.Length>160)
            throw new InvalidDataException("description 需要 1 至 160 个字符");
        if (Version==null || !Regex.IsMatch(Version, @"^\d+\.\d+\.\d+$"))
            throw new InvalidDataException("version 示例 1.0.0");
        var keys="surface ink accent added removed skill";
        if (IsGpt)
        {
            Hud?.Validate();
            if (Contrast<0 || Contrast>100) throw new InvalidDataException("contrast 范围是 0 到 100");
            if (CodeFont?.Length>100 || UiFont?.Length>100) throw new InvalidDataException("字体名最多 100 个字符");
            if (CodeThemeId==null || !Regex.IsMatch(CodeThemeId, @"^[a-z0-9-]{1,48}$"))
                throw new InvalidDataException("请检查 codeThemeId");
        }
        else
        {
            keys+=" onAccent sidebar panel line muted violet";
        }
        foreach (var mode in new[]{"dark","light"})
        {
            var colors=Colors(mode);
            if (colors==null) throw new InvalidDataException("缺少 "+mode+" 配色");
            foreach (var key in keys.Split(' ').Except(colors.Keys))
                throw new InvalidDataException("缺少 "+mode+"."+key+" 颜色");
            foreach (var entry in colors)
                if (entry.Value==null || !Regex.IsMatch(entry.Value, @"^#[0-9a-fA-F]{6}\z"))
                    throw new InvalidDataException(mode+"."+entry.Key+" 需要 #RRGGBB 颜色");
        }
        ImageFile=IsGpt ? "portrait.png":"wallpaper.png";
        if (IsGpt && !File.Exists(Path.Combine(Folder,ImageFile)) && File.Exists(Path.Combine(Folder,"portrait.jpg")))
            ImageFile="portrait.jpg";
        string artwork=Path.Combine(Folder,ImageFile);
        if (File.Exists(artwork))
        {
            Artwork=ReadArtwork(artwork);
        }
        if (IsGpt)
        {
            var armor=Path.Combine(Folder,"armor.png");
            if (Hud?.Interior==true && File.Exists(armor)) ArmorArtwork=ReadArtwork(armor);
            return;
        }
        foreach (string view in new[]{"home","chat"})
        {
            string path=Path.Combine(Folder,view+".svg");
            if (!File.Exists(path)) continue;
            var template=Read(path);
            foreach (string mode in new[]{"dark","light"})
            {
                Wallpapers[view+"-"+mode]=Wallpaper.Render(template,Colors(mode));
            }
        }
    }

    // Accept only the local PNG and JPEG slots, with bounded file size and raster dimensions.
    static byte[] ReadArtwork(string path)
    {
        var file=new FileInfo(path);
        if ((file.Attributes & FileAttributes.ReparsePoint)!=0 || file.Length>8*1024*1024)
        {
            throw new InvalidDataException("请提供 8 MB 以内的本地图片。");
        }
        var data=File.ReadAllBytes(path);
        using var stream=new MemoryStream(data,false);
        var image=file.Extension.Equals(".jpg",StringComparison.OrdinalIgnoreCase)
            ? new JpegBitmapDecoder(stream,BitmapCreateOptions.DelayCreation,BitmapCacheOption.OnDemand).Frames[0]
            : new PngBitmapDecoder(stream,BitmapCreateOptions.DelayCreation,BitmapCacheOption.OnDemand).Frames[0];
        if (image.PixelWidth>4096 || image.PixelHeight>4096)
        {
            throw new InvalidDataException("图片的宽高不能超过 4096 像素。");
        }
        return data;
    }

    // Unknown modes must not accidentally export one palette into the opposite slot.
    public Dictionary<string,string> Colors(string mode) => mode switch
    {
        "dark"=>Dark, "light"=>Light, _=>throw new ArgumentException("未知外观模式")
    };

    // Clone only the input files, preserving formatting and ignoring any unrelated files.
    public string Duplicate(string root)
    {
        Directory.CreateDirectory(root);
        for (int n=1;n<=999;n++)
        {
            string id=Target+"-custom-"+n;
            string folder=Path.Combine(root,id);
            if (Directory.Exists(folder) || Directory.Exists(Path.Combine(BuiltIn,id))) continue;
            string staging=Directory.CreateDirectory(Path.Combine(root,Guid.NewGuid().ToString("N"))).FullName;
            if (Artwork!=null)
            {
                File.WriteAllBytes(Path.Combine(staging,ImageFile),Artwork);
            }
            if (ArmorArtwork!=null) File.WriteAllBytes(Path.Combine(staging,"armor.png"),ArmorArtwork);
            foreach (var file in new[]{"home.svg","chat.svg"})
            {
                var src=Path.Combine(Folder,file);
                if (!IsGpt && File.Exists(src)) File.Copy(src,Path.Combine(staging,file));
            }
            string json=Read(Path.Combine(Folder,"theme.json"));
            var renamed=Name.Substring(0,Math.Min(37,Name.Length))+" · 副本 "+n;
            var serializer=new JavaScriptSerializer();
            var key=new Regex(@"(""name""\s*:\s*)""(?:[^""\\]|\\.)*""",RegexOptions.IgnoreCase);
            json=key.Replace(json,m=>m.Groups[1].Value+serializer.Serialize(renamed),1);
            File.WriteAllText(Path.Combine(staging,"theme.json"),json);
            Directory.Move(staging,folder);
            return folder;
        }
        throw new IOException("没有可用的副本名称。");
    }
}

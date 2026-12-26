using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Sequence;

/// <summary>Publish generated files without overwriting an unrelated or manually edited plugin.</summary>
internal static class ThemeFiles
{
    const string Stamp=".unit-launcher.sha256";

    // File names are derived exclusively from fixed exporter keys and a validated folder ID.
    public static string Folder(InterfaceTheme item,string root) =>
        Path.Combine(root,item.IsGpt ? item.Id:"unit-launcher-"+item.Id);

    // This only identifies a local installation. The active preset is managed by the host.
    public static bool Installed(InterfaceTheme item) => !item.IsGpt &&
        File.Exists(Path.Combine(Folder(item,NativeThemes.Plugins),Stamp));

    // Interchangeable export root for the release bundle, isolated tests and local plugin installation.
    public static string Publish(InterfaceTheme item,string root)
    {
        var files=item.IsGpt ? new Dictionary<string,string> {
            ["dark.txt"]=NativeThemes.ChatGpt(item,"dark"),["light.txt"]=NativeThemes.ChatGpt(item,"light")
        } : NativeThemes.Antigravity(item);
        string target=Folder(item,root);
        string stage=Directory.CreateDirectory(Path.Combine(root,".ul-"+Guid.NewGuid().ToString("N"))).FullName;
        string next=Path.Combine(stage,"next");
        string previous=Path.Combine(stage,"previous");
        try
        {
            foreach (var pair in files)
            {
                string path=Path.Combine(next,pair.Key);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path,pair.Value,new UTF8Encoding(false));
            }
            if (!item.IsGpt && item.Artwork!=null)
            {
                string assets=Directory.CreateDirectory(Path.Combine(next,"assets")).FullName;
                File.WriteAllBytes(Path.Combine(assets,item.ImageFile),item.Artwork);
            }
            string stamp=Fingerprint(next);
            File.WriteAllText(Path.Combine(next,Stamp),stamp);
            if (Directory.Exists(target))
            {
                var actual=Fingerprint(target);
                var marker=Path.Combine(target,Stamp);
                if (!File.Exists(marker) || File.ReadAllText(marker)!=actual)
                    throw new IOException("同名目录已有其他内容或手动改动，已保留。请复制为新主题后安装。\n"+target);
                if (actual==stamp) return target;
                try { Directory.Move(target,previous); }
                catch (Exception ex) when (!item.IsGpt && (ex is UnauthorizedAccessException || ex is IOException)
                    && Directory.Exists(target) && !Directory.Exists(previous))
                {
                    // Some client versions keep an open handle on the live plugin directory.
                    // Never replace individual files if the template added or removed an entry.
                    if (!Names(actual).SequenceEqual(Names(stamp))) throw;
                    ReplaceWatchedPlugin(target,next,previous,actual,stamp);
                    return target;
                }
            }
            try { Directory.Move(next,target); }
            catch
            {
                if (Directory.Exists(previous)) Directory.Move(previous,target);
                throw;
            }
            if (Directory.Exists(previous)) ClearGenerated(previous);
            return target;
        }
        finally
        {
            if (Directory.Exists(next)) ClearGenerated(next);
            // Retain a backup if rollback itself failed.
            if (!Directory.Exists(previous)) Directory.Delete(stage);
        }
    }

    static IEnumerable<string> Names(string fingerprint) => fingerprint.Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries)
        .Select(line=>line.Substring(0,line.LastIndexOf(' ')));

    // Same-volume atomic swaps, with the manifest and ownership marker published last.
    static void ReplaceWatchedPlugin(string target,string next,string previous,string before,string after)
    {
        var undo=new Stack<string>();
        if (Fingerprint(target)!=before || File.ReadAllText(Path.Combine(target,Stamp))!=before)
            throw new IOException("主题已被修改，已取消更新。");
        try
        {
            foreach (string name in Names(after).OrderBy(n=>n=="plugin.json" ? 1:0).Concat(new[]{Stamp}))
            {
                string path=Path.Combine(target,name);
                string backup=Path.Combine(previous,name);
                Directory.CreateDirectory(Path.GetDirectoryName(backup));
                CheckLocal(path);
                File.Replace(Path.Combine(next,name),path,backup);
                undo.Push(name);
            }
            if (Fingerprint(target)!=after) throw new IOException("更新后校验失败，正在还原主题。");
        }
        catch
        {
            // A failed restore leaves its remaining copies in the staging directory for recovery.
            foreach (string name in undo)
                File.Replace(Path.Combine(previous,name),Path.Combine(target,name),null);
            if (Directory.Exists(previous)) ClearGenerated(previous);
            throw;
        }
        ClearGenerated(previous);
    }

    // Only hash regular files in the native theme layout. Reject links and foreign directories.
    static string Fingerprint(string folder)
    {
        CheckLocal(folder);
        var paths=new List<string>();
        foreach (string dir in Directory.GetDirectories(folder))
        {
            CheckLocal(dir);
            string name=Path.GetFileName(dir);
            if ((name!="themes" && name!="assets") || Directory.GetDirectories(dir).Length>0)
                throw new IOException("同名目录中有其他文件夹，已保留。");
            paths.AddRange(Directory.GetFiles(dir).Select(f=>name+"/"+Path.GetFileName(f)));
        }
        paths.AddRange(Directory.GetFiles(folder).Select(Path.GetFileName));
        var text=new StringBuilder();
        using var sha=SHA256.Create();
        foreach (string name in paths.OrderBy(p=>p,StringComparer.Ordinal))
        {
            string file=Path.Combine(folder,name);
            CheckLocal(file);
            if (name==Stamp) continue;
            using var stream=File.OpenRead(file);
            text.Append(name).Append(' ').Append(Convert.ToBase64String(sha.ComputeHash(stream))).Append('\n');
        }
        return text.ToString();
    }

    // Never traverse directory junctions or symbolic links while replacing a plugin.
    static void CheckLocal(string path)
    {
        if ((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("请使用本地主题文件夹，不能安装到链接。");
    }

    // Only the generated staging tree or a verified previous version can reach this method.
    static void ClearGenerated(string folder)
    {
        foreach (string child in Directory.GetDirectories(folder))
        {
            CheckLocal(child);
            foreach (string file in Directory.GetFiles(child)) File.Delete(file);
            Directory.Delete(child);
        }
        foreach (string file in Directory.GetFiles(folder)) File.Delete(file);
        Directory.Delete(folder);
    }
}

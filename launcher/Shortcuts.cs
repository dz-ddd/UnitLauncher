using System;
using System.IO;
using System.Reflection;

namespace Sequence;

/// <summary>Use only user-owned shortcuts. The OS boot manager and the Explorer shell are untouched.</summary>
internal static class Shortcuts
{
    const string LoginArguments="--launch windows";
    static readonly string Exe=Assembly.GetExecutingAssembly().Location;
    public static readonly string LoginFile=Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Startup),"UnitLauncher.Logon.lnk");

    // Create and inspect shell links via the built-in Windows Script Host COM interface.
    static dynamic Link(string path)
    {
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
        return shell.CreateShortcut(path);
    }

    // A same-named entry left by another program must not be removed or overwritten.
    public static bool IsOurs(string file)
    {
        if (!File.Exists(file))
        {
            return false;
        }
        dynamic link=Link(file);
        return string.Equals((string)link.TargetPath,Exe,StringComparison.OrdinalIgnoreCase)
            && (string)link.Arguments==LoginArguments;
    }

    // The path is injectable so the complete enable/disable flow can be tested in isolation.
    public static void SetLogin(string file,bool enabled)
    {
        if (enabled)
        {
            Create(file,LoginArguments,Exe);
            return;
        }
        if (!IsOurs(file))
        {
            throw new IOException("此登录快捷方式不属于当前启动台，已保留原文件。\n"+file);
        }
        File.Delete(file);
    }

    // A parallel desktop shortcut leaves the original client shortcut available for instant launches.
    public static void AddDesktop(Profile profile)
    {
        var target=new AppTarget(profile);
        target.CheckInstalled();
        string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            profile.App.Name+" · 机甲启动.lnk");
        Create(file,"--launch "+profile.App.Id,target.PathToExe ?? Exe);
    }

    // No replacement behavior. A conflicting name is reported to the user.
    static void Create(string file,string arguments,string icon)
    {
        if (File.Exists(file))
        {
            throw new IOException("已存在同名快捷方式，未覆盖。\n"+file);
        }
        dynamic link=Link(file);
        link.TargetPath=Exe;
        link.Arguments=arguments;
        link.WorkingDirectory=Path.GetDirectoryName(Exe);
        link.IconLocation=icon+",0";
        link.Description="机甲启动台 · 播放启动动画";
        link.Save();
    }
}

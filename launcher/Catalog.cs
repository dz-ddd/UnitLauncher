using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Sequence;

/// <summary>Application identities remain independent of the skin that is playing.</summary>
internal sealed class Destination
{
    public readonly string Id, Name, Folder, DefaultTheme, Color, Symbol;
    public readonly bool IsLogin;
    public readonly bool IsStore;

    // Folder is the installation directory relative to LocalAppData for unpackaged applications.
    Destination(string id, string name, string theme, string color, string symbol, string folder = null)
    {
        Id = id;
        Name = name;
        Folder = folder;
        DefaultTheme = theme;
        Symbol = symbol;
        Color = color;
        IsLogin = id == "windows";
        IsStore = id == "gpt";
    }

    public static readonly Destination[] All =
    {
        new("windows", "Windows", "lift", "#BA97FF", "M0,0 H10.9 V10.9 H0Z M13,0 H24 V10.9 H13Z M0,13 H10.9 V24 H0Z M13,13 H24 V24 H13Z"),
        new("gpt", "ChatGPT", "red", "#FF765B", "F0 M12,0 L22,5.8 22,18.2 12,24 2,18.2 2,5.8Z M12,4 L5.5,8 5.5,16 12,20 18.5,16 18.5,8Z M12,7 L16.3,9.5 16.3,14.5 12,17 7.7,14.5 7.7,9.5Z"),
        new("gemini", "Gemini", "twin", "#FFB84E", "M12,0 Q13,11 24,12 Q13,13 12,24 Q11,13 0,12 Q11,11 12,0Z", @"Google\Gemini"),
        new("antigravity", "Antigravity", "halo", "#67BCFF", "M0,20 Q4,19 7,9 C9,1 15,1 17,9 Q20,19 24,20 L22,22 Q16,22 13.4,13 Q12,8 10.6,13 Q8,22 2,22Z", @"Programs\Antigravity")
    };

    // Only accept IDs known to the launcher, never execute a command read from a shortcut argument.
    public static Destination Parse(string id) => All.SingleOrDefault(x => x.Id == id)
        ?? throw new ArgumentException("未知目标 " + id + "，可选 windows、gpt、gemini 或 antigravity。");
}

/// <summary>One registration supplies the artwork, timing and sound for previews and real launches.</summary>
internal sealed class Theme
{
    public readonly string Id, Unit, Name;
    public readonly double Length, Poster;
    public readonly Action<Film, double, string> Draw;
    public readonly string OnlyFor;

    // The inherited red film has ChatGPT lettering baked into its middle act.
    Theme(string id, string unit, string name, double length, double poster,
        Action<Film, double, string> draw, string onlyFor = null)
    {
        Id = id;
        Name = name;
        Unit = unit;
        Length = length;
        Poster = poster;
        Draw = draw;
        OnlyFor = onlyFor;
    }

    public static readonly Theme[] All =
    {
        new("lift", "01", "初号机  ·  装甲解锁", 6.8, 3.75, (f,t,id) => f.Lift(t,id)),
        new("red", "02", "二号机  ·  神经同步", Film.Duration, 3.82, null, "gpt"),
        new("twin", "00", "零号机  ·  双星校准", 5.6, 2.94, (f,t,id) => f.Twin(t,id)),
        new("halo", "06", "Mark.06  ·  引力反转", 6.4, 3.72, (f,t,id) => f.Halo(t,id))
    };

    // A future app-specific theme can declare its own destination alongside the universal ones.
    public static Theme[] For(Destination app) => All.Where(x => x.OnlyFor == null || x.OnlyFor == app.Id).ToArray();

    // The display name is also used by the settings picker.
    public override string ToString() => Name;
}

/// <summary>Per-application preferences. A blank path keeps automatic detection active across updates.</summary>
internal sealed class Profile
{
    public readonly Destination App;
    public Theme Skin;
    public string Override;
    public bool Sound;
    public double Rate;
    public static readonly double[] Rates = { .8, 1, 1.25, 1.5 };

    // Validate outside input before handing the selection to the renderer.
    public Profile(Destination app, XElement saved = null)
    {
        App = app;
        string id = (string)saved?.Attribute("theme") ?? app.DefaultTheme;
        Skin = Theme.For(app).SingleOrDefault(t => t.Id == id)
            ?? throw new InvalidDataException(app.Name + " 不支持主题 " + id + "。");
        Sound = (bool?)saved?.Attribute("sound") ?? true;
        Rate = (double?)saved?.Attribute("rate") ?? 1;
        if (!Rates.Contains(Rate))
        {
            throw new InvalidDataException(app.Name + " 的播放倍速无效。");
        }
        Override = (string)saved?.Attribute("path");
    }

    // Read the same preferences from the hub, a shortcut or the startup folder.
    public static Profile[] Load(string path)
    {
        var entries = File.Exists(path) ? XElement.Load(path) : new XElement("profiles");
        return Destination.All.Select(d => new Profile(d, entries.Element(d.Id))).ToArray();
    }

    // Replace in one step so another launcher never observes a partially written XML file.
    public static void Save(string path, Profile[] profiles)
    {
        var xml = new XElement("profiles", profiles.Select(p => new XElement(p.App.Id,
            new XAttribute("theme",p.Skin.Id), new XAttribute("sound",p.Sound),
            new XAttribute("rate",p.Rate), p.Override == null ? null : new XAttribute("path",p.Override))));
        string next = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        xml.Save(next);
        if (File.Exists(path))
        {
            File.Replace(next, path, null);
            return;
        }
        File.Move(next, path);
    }
}

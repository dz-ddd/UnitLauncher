using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Path=System.IO.Path;

namespace Sequence;

/// <summary>Preview, duplicate and publish app appearance templates without changing animation profiles.</summary>
public partial class ThemeWindow : Window
{
    readonly Profile _profile;
    readonly List<string> _errors=new();
    readonly string[] _roots;
    InterfaceTheme _theme;
    string _mode="dark";

    // A caller can supply an isolated library for verification.
    internal ThemeWindow(Profile profile,params string[] roots)
    {
        InitializeComponent();
        _roots=roots.Length==0 ? new[]{InterfaceTheme.BuiltIn,InterfaceTheme.Personal}:roots;
        _profile=profile;
        Client.Text=profile.App.Name;
        Title=profile.App.Name+" · 应用界面主题";
        ClientIcon.Data=Geometry.Parse(profile.App.Symbol);
        Resources["Brand"]=Paint(profile.App.Color);
        double scale=Math.Min(1,Math.Min((SystemParameters.WorkArea.Width-18)/Width,
            (SystemParameters.WorkArea.Height-18)/Height));
        Width*=scale;
        Height*=scale;
        Refresh(null);
        Activated+=(_,_)=>UpdateHudButton();
    }

    // Palette values have already been checked as six-digit RGB colors.
    static SolidColorBrush Paint(string color) => new((Color)ColorConverter.ConvertFromString(color));

    // Rebuild this application's list, preserving the selection across edits and renamed titles.
    void Refresh(string folder)
    {
        _errors.Clear();
        var items=InterfaceTheme.Scan(_profile.App.Id,_errors,_roots);
        Library.Items.Clear();
        int index=0;
        foreach (var theme in items)
        {
            var stack=new StackPanel();
            stack.Children.Add(new TextBlock { Text=theme.Name,FontSize=15,FontWeight=FontWeights.SemiBold,
                Foreground=Brushes.White,TextTrimming=TextTrimming.CharacterEllipsis });
            var tag=new StackPanel { Orientation=Orientation.Horizontal,Margin=new Thickness(0,8,0,0) };
            foreach (var key in new[]{"accent","skill","added"})
                tag.Children.Add(Dot(theme.Dark[key],9,key));
            tag.Children.Add(new TextBlock { Text=Path.GetDirectoryName(theme.Folder)==InterfaceTheme.BuiltIn ?
                "内置":"个人", FontSize=12,Margin=new Thickness(5,0,0,0),Foreground=Paint("#B6B8C6") });
            stack.Children.Add(tag);
            if (theme.Folder==folder) index=Library.Items.Count;
            Library.Items.Add(new ListBoxItem { Content=stack,Tag=theme,ToolTip=theme.Folder });
        }
        Clone.IsEnabled=items.Count>0;
        Details.Visibility=items.Count>0 ? Visibility.Visible:Visibility.Collapsed;
        Empty.Visibility=items.Count==0 ? Visibility.Visible:Visibility.Collapsed;
        Warnings.Visibility=_errors.Count>0 ? Visibility.Visible:Visibility.Collapsed;
        Warnings.Content="查看 "+_errors.Count+" 个模板问题";
        if (items.Count==0) return;
        Library.SelectedIndex=index;
        Library.ScrollIntoView(Library.SelectedItem);
    }

    // Expose the actual hex values on hover.
    static Ellipse Dot(string color,double size,string role) => new() {
        Width=size,Height=size,Fill=Paint(color),Margin=new Thickness(0,0,6,0),
        VerticalAlignment=VerticalAlignment.Center,ToolTip=role+"  "+color
    };

    // Move between templates without touching the clipboard or either client.
    void Choose(object sender,SelectionChangedEventArgs e)
    {
        _theme=(Library.SelectedItem as ListBoxItem)?.Tag as InterfaceTheme;
        if (_theme==null) return;
        Heading.Text=_theme.Name;
        Heading.ToolTip=_theme.Name+"  v"+_theme.Version;
        Intro.ToolTip=Intro.Text=_theme.Description;
        bool frame=_theme.IsGpt && _theme.Hud!=null;
        Art.Visibility=!_theme.IsGpt && (_theme.Wallpapers.Count>0 || _theme.Artwork!=null) ? Visibility.Visible:Visibility.Collapsed;
        Art.Content=_theme.Artwork!=null ? "查看机甲壁纸  ↗":"预览动态壁纸  ↗";
        SampleWallpaper.Background=null;
        if (!_theme.IsGpt && _theme.Artwork!=null)
        {
            using var stream=new MemoryStream(_theme.Artwork,false);
            var image=new PngBitmapDecoder(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad).Frames[0];
            SampleWallpaper.Background=new ImageBrush(image) { Stretch=Stretch.UniformToFill };
        }
        TrimPreview.Visibility=HudButton.Visibility=frame ? Visibility.Visible:Visibility.Collapsed;
        SamplePane.Margin=frame ? new Thickness(13,18,99,11):new Thickness();
        if (frame) TrimPreview.SetTheme(_theme,true);
        UpdateHudButton();
        OpenClient.Content=_theme.IsGpt ? "打开 GPT 设置":"打开反重力";
        UpdatePalette();
    }

    // Use real export colors, approximating only the client-derived surfaces in the sample.
    void UpdatePalette()
    {
        bool dark=_mode=="dark";
        var colors=_theme.Colors(_mode);
        foreach (var pair in new[]{("Surface","surface"),("Ink","ink"),("Accent","accent"),
            ("Added","added"),("Removed","removed"),("Skill","skill")})
            Resources[pair.Item1]=Paint(colors[pair.Item2]);
        Brush Tint(string key,byte alpha)
        {
            var rgb=Paint(colors[key]).Color;
            return new SolidColorBrush(Color.FromArgb(alpha,rgb.R,rgb.G,rgb.B));
        }
        // In the desktop client the send glyph and selected rows derive from ink, not accent.
        Resources["ActiveText"]=Paint(colors[_theme.IsGpt ? "ink":"accent"]);
        Resources["Selection"]=_theme.IsGpt ? Tint("ink",21):Tint("accent",dark ? (byte)32:(byte)22);
        Resources["Panel"]=_theme.IsGpt ? Tint("ink",33):Paint(colors["panel"]);
        Resources["Line"]=_theme.IsGpt ? Tint("ink",38):Paint(colors["line"]);
        Resources["Side"]=_theme.IsGpt ? new SolidColorBrush(Color.FromArgb(15,0,0,0)):Paint(colors["sidebar"]);
        SampleWallpaper.Opacity=NativeThemes.Opacity(_mode,"chat");
        Resources["OnAccent"]=Paint(_theme.IsGpt ? colors["surface"]:colors["onAccent"]);
        Dark.Background=dark ? Paint("#424653"):Brushes.Transparent;
        Light.Background=dark ? Brushes.Transparent:Paint("#424653");
        Swatches.Children.Clear();
        foreach (var key in new[]{"ink","accent","skill","added","removed"})
            Swatches.Children.Add(Dot(colors[key],14,key));
        var mode=dark ? "深色":"浅色";
        bool installed=ThemeFiles.Installed(_theme);
        Publish.Content=_theme.IsGpt ? "复制"+mode+"主题":installed ? "更新深浅主题":"安装深浅主题";
        Status.Text=installed ? "已安装  ·  在客户端内选择预设":"";
        Instructions.Text=_theme.IsGpt
            ? "在 GPT 设置 → 外观 → "+mode+"主题中导入配色。切换应用时装甲跟随 GPT 保留，托盘菜单可单独开关内层装饰。"
            : "在反重力中打开 Plugins → Installed → "+_theme.Name+"，在 Themes 下点击 Apply。也可在 Settings → Appearance → Preset 切回 Default。";
    }

    // The HUD is separately switchable without replacing the native client's appearance.
    void UpdateHudButton()
    {
        if (_theme?.Hud==null) return;
        HudButton.Content=ArmorHost.Selected==_theme.Id ? "关闭装甲 HUD":"开启装甲 HUD";
    }

    void ToggleHud(object sender,RoutedEventArgs e) => Attempt(()=>
    {
        bool enable=ArmorHost.Selected!=_theme.Id;
        ArmorHost.Select(enable ? _theme:null);
        if (enable) ArmorHost.Resume();
        Status.Text=enable ? "已开启  ·  切回 GPT 查看装甲":"已关闭装甲 HUD";
        UpdateHudButton();
    });

    // All user-initiated I/O errors remain visible; no optimistic applied status.
    void Attempt(Action action)
    {
        try { action(); }
        catch (Exception ex)
        {
            MessageBox.Show(this,ex.GetBaseException().Message,Title,MessageBoxButton.OK,MessageBoxImage.Warning);
        }
    }

    // Open only launcher-owned local paths, the client's registered settings URL or its known executable.
    static void ShowFile(string file)
    {
        using var process=Process.Start(new ProcessStartInfo(file) { UseShellExecute=true });
    }

    // Copy only on explicit action. The client always controls the final preset selection.
    void Save(object sender,RoutedEventArgs e) => Attempt(()=>
    {
        if (_theme.IsGpt)
        {
            Clipboard.SetText(NativeThemes.ChatGpt(_theme,_mode));
            Status.Text="已复制  ·  请在 GPT 外观中导入";
            return;
        }
        ThemeFiles.Publish(_theme,NativeThemes.Plugins);
        UpdatePalette();
    });

    // The supported settings link lands at the settings root on Windows.
    void Open(object sender,RoutedEventArgs e) => Attempt(()=>
    {
        if (_theme.IsGpt) ShowFile("codex://settings");
        else new AppTarget(_profile).Start();
    });

    // Preview the actual animated images in the default browser without installing the plugin.
    void ShowArt(object sender,RoutedEventArgs e) => Attempt(()=>
    {
        string folder=Directory.CreateDirectory(Path.Combine(Program.Folder,"Previews")).FullName;
        string file=Path.Combine(folder,_theme.Id+"-"+_mode+".html");
        File.WriteAllText(file,Wallpaper.Preview(_theme,_mode));
        ShowFile(file);
    });

    // Clone into the personal library so a portable update cannot overwrite edits.
    void Duplicate(object sender,RoutedEventArgs e) => Attempt(()=>
    {
        string folder=_theme.Duplicate(_roots.Last());
        Refresh(folder);
        ShowFile(folder);
    });

    // Show the user-editable folder even when the library is still empty.
    void OpenFolder(object sender,RoutedEventArgs e) => Attempt(()=>ShowFile(Directory.CreateDirectory(_roots.Last()).FullName));
    // Use a text viewer even on machines without an associated Markdown editor.
    void OpenGuide(object sender,RoutedEventArgs e) => Attempt(()=>
    {
        string path=Path.Combine(InterfaceTheme.BuiltIn,"README.md");
        if (!File.Exists(path)) throw new FileNotFoundException("缺少模板说明  "+path);
        using var process=Process.Start(Path.Combine(Environment.SystemDirectory,"notepad.exe"),"\""+path+"\"");
    });
    // Keep preview mode local to this dialog.
    void ChooseMode(object sender,RoutedEventArgs e)
    {
        _mode=sender==Light ? "light":"dark";
        UpdatePalette();
    }
    // Rescan after editing the data files.
    void Reload(object sender,RoutedEventArgs e) => Attempt(()=>Refresh(_theme?.Folder));
    // Include all skipped entries, in scan order.
    void ShowWarnings(object sender,RoutedEventArgs e) =>
        MessageBox.Show(this,string.Join("\n",_errors),Title,MessageBoxButton.OK,MessageBoxImage.Warning);
    // Frameless host interactions.
    void Drag(object sender,MouseButtonEventArgs e) => DragMove();
    void Exit(object sender,RoutedEventArgs e) => Close();
}

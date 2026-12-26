using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace Sequence;

/// <summary>One editor for local preferences, preview-only playback and opt-in integration.</summary>
public partial class Hub : Window
{
    readonly Profile[] _profiles;
    readonly Stopwatch _clock=new();
    Profile _selected;
    ScreenFilm _monitor;
    SoundPlayer _sound;

    // Fit the layout to small high-DPI work areas, keeping the preview at 16:9.
    internal Hub(Profile[] profiles)
    {
        InitializeComponent();
        _profiles=profiles;
        double scale=Math.Min(1,Math.Min((SystemParameters.WorkArea.Width-18)/Width,
            (SystemParameters.WorkArea.Height-18)/Height));
        Width*=scale;
        Height*=scale;
        foreach (var profile in profiles)
        {
            AddChoice(profile);
        }
        Login.IsChecked=Shortcuts.IsOurs(Shortcuts.LoginFile);
        UpdateLoginNote();
        ((RadioButton)Targets.Children[0]).IsChecked=true;
    }

    // Use the target color for navigation and the actual skin number for its secondary label.
    void AddChoice(Profile profile)
    {
        var app=profile.App;
        Brush accent=ColorBrush(app.Color);
        var row=new StackPanel { Orientation=Orientation.Horizontal };
        row.Children.Add(new System.Windows.Shapes.Path {
            Data=Geometry.Parse(app.Symbol),Fill=accent,VerticalAlignment=VerticalAlignment.Center });
        var title=new StackPanel { Margin=new Thickness(16,0,0,0) };
        title.Children.Add(new TextBlock { Text=app.Name,Foreground=Brushes.White,
            FontFamily=new FontFamily("Segoe UI"), FontSize=18,FontWeight=FontWeights.SemiBold });
        var label=new TextBlock { FontFamily=new FontFamily("Consolas"),FontSize=12,
            Foreground=ColorBrush("#AFB1C0"),Margin=new Thickness(0,3,0,0),Text=UnitLabel(profile) };
        title.Children.Add(label);
        row.Children.Add(title);
        var button=new RadioButton { Background=accent, Content=row, Tag=label };
        button.Checked+=(_,_)=>SelectProfile(profile);
        Targets.Children.Add(button);
    }

    // Code and display label both derive from the selected theme.
    static string UnitLabel(Profile p) => "UNIT  "+p.Skin.Unit+"   /   "+(p.App.IsLogin ? "LOGON":"APP");

    // Create a brush from a catalog color.
    static Brush ColorBrush(string hex) => (Brush)new BrushConverter().ConvertFromInvariantString(hex);

    // Selecting another application never starts it or changes the login setting.
    void SelectProfile(Profile profile)
    {
        StopInline(this,EventArgs.Empty);
        _selected=profile;
        Notice.Text="设置自动保存";
        Resources["Accent"]=ColorBrush(profile.App.Color);
        _monitor=new ScreenFilm(profile);
        Monitor.Child=_monitor;
        SkinName.Text=profile.Skin.Name;
        Rate.Text=profile.Rate.ToString("0.0#")+" ×";
        Audio.IsChecked=profile.Sound;
        Timeline.Maximum=profile.Skin.Length;
        Timeline.Value=profile.Skin.Poster;
        Scrub();
        bool login=profile.App.IsLogin;
        AppThemes.Visibility=InterfaceTheme.Supports(profile.App.Id) ? Visibility.Visible:Visibility.Collapsed;
        Primary.Content=login ? "模拟登录动画":"启动 "+profile.App.Name;
        DesktopButton.Content=login ? "创建试播快捷方式":"创建桌面快捷方式";
        Browse.Visibility=profile.App.Folder==null ? Visibility.Collapsed:Visibility.Visible;
        Browse.Content=profile.Override==null ? "选择路径":"自动定位";
        var path=new AppTarget(profile).PathToExe;
        bool found=path==null || File.Exists(path);
        State.Fill=ColorBrush(found ? "#ACEE80":"#FF956A");
        Status.Text=login ? "登录后播放，Esc 可跳过":profile.App.IsStore ? "Microsoft Store 应用":
            found ? "已定位 "+Path.GetFileName(path):"未找到应用";
        Status.ToolTip=path;
    }

    // Save only after the user changes a control, never on startup or during navigation.
    void Save()
    {
        Profile.Save(Program.Config,_profiles);
        var entry=(RadioButton)Targets.Children[Array.IndexOf(_profiles,_selected)];
        ((TextBlock)entry.Tag).Text=UnitLabel(_selected);
        SelectProfile(_selected);
        Notice.Text="已保存  ·  "+_selected.App.Name;
    }

    // Report action failures in the hub rather than hiding a failed save or launch.
    void Attempt(Action action)
    {
        try
        {
            action();
        }
        catch(Exception ex)
        {
            Notice.Text="操作未完成";
            MessageBox.Show(this,ex.GetBaseException().Message,"机甲启动台",MessageBoxButton.OK,MessageBoxImage.Warning);
        }
    }

    // Use a native keyboard-accessible popup with entries limited to supported values.
    void Pick<T>(Button button,T[] choices,T selected,Func<T,string> format,Action<T> assign)
    {
        var menu=new ContextMenu { PlacementTarget=button,Placement=PlacementMode.Bottom,
            MinWidth=button.ActualWidth,FontSize=14 };
        foreach (var value in choices)
        {
            var item=new MenuItem { Header=format(value),IsChecked=Equals(selected,value),
                Padding=new Thickness(12,7,12,7) };
            item.Click+=(_,_)=>Attempt(()=>
            {
                assign(value);
                Save();
            });
            menu.Items.Add(item);
        }
        menu.IsOpen=true;
    }

    // Rebind the title and symbol automatically when a theme is exchanged.
    void ChooseTheme(object sender,RoutedEventArgs e) =>
        Pick(ThemeButton,Theme.For(_selected.App),_selected.Skin,t=>t.Name,t=>_selected.Skin=t);

    // The clients retain their own appearance settings independently of the startup film.
    void ChooseAppTheme(object sender,RoutedEventArgs e) => Attempt(()=>
    {
        StopInline(sender,e);
        new ThemeWindow(_selected) { Owner=this }.ShowDialog();
    });

    // Playback speed controls both the waveform and the timeline.
    void ChooseSpeed(object sender,RoutedEventArgs e) =>
        Pick(RateButton,Profile.Rates,_selected.Rate,r=>r.ToString("0.0#")+" ×",r=>_selected.Rate=r);

    // The mute setting belongs only to the currently selected app.
    void ChangeAudio(object sender,RoutedEventArgs e) => Attempt(()=>
    {
        _selected.Sound=Audio.IsChecked==true;
        Save();
    });

    // Keep the opt-in status visible even when another target is selected.
    void UpdateLoginNote()
    {
        LoginHelp.Text=Login.IsChecked==true ? "已启用。下次登录时自动播放 Windows 主题。":"当前未启用。仅影响当前账户，不更改系统引导。";
    }

    // Re-read the link after any shell operation, including a name collision.
    void ChangeLogin(object sender,RoutedEventArgs e)
    {
        Attempt(()=>
        {
            Shortcuts.SetLogin(Shortcuts.LoginFile,Login.IsChecked==true);
            Notice.Text=Login.IsChecked==true ? "已启用登录播放":"已关闭登录播放";
        });
        Login.IsChecked=Shortcuts.IsOurs(Shortcuts.LoginFile);
        UpdateLoginNote();
    }

    // Allow a nonstandard installation and provide a return to automatic discovery.
    void PickFile(object sender,RoutedEventArgs e) => Attempt(()=>
    {
        if (_selected.Override!=null)
        {
            _selected.Override=null;
            Save();
            return;
        }
        string exe=_selected.App.Name+".exe";
        var dialog=new OpenFileDialog { Title="定位 "+exe,Filter=exe+"|"+exe,FileName=exe,CheckFileExists=true };
        if (dialog.ShowDialog(this)!=true)
        {
            return;
        }
        if (!string.Equals(Path.GetFileName(dialog.FileName),exe,StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("请选择 "+exe);
        }
        _selected.Override=dialog.FileName;
        Save();
    });

    // Never overwrite an existing desktop shortcut.
    void Shortcut(object sender,RoutedEventArgs e) => Attempt(()=>
    {
        Shortcuts.AddDesktop(_selected);
        Notice.Text="已创建桌面快捷方式";
    });

    // Render a full-screen preview directly over the current display without running a client.
    void Preview(object sender,RoutedEventArgs e) => Attempt(()=>
    {
        StopInline(sender,e);
        Program.Play(_selected,true,new WindowInteropHelper(this).Handle);
    });

    // Transfer activation to the film first. Hiding the hub early gives keyboard focus to an unrelated window.
    void Launch(object sender,RoutedEventArgs e) => Attempt(()=>
    {
        StopInline(sender,e);
        var screen=new WindowInteropHelper(this).Handle;
        bool hidden=false;
        try
        {
            Program.Play(_selected,_selected.App.IsLogin,screen,()=>
            {
                Hide();
                hidden=true;
            });
        }
        finally
        {
            if (hidden)
            {
                WindowState=WindowState.Minimized;
                ShowActivated=false;
            }
            Show();
        }
    });

    // Show the point on the common time axis, including the current playback speed.
    void Scrub()
    {
        _monitor.Seek(Timeline.Value);
        Time.Text=$"{Timeline.Value/_selected.Rate:0.0}s / {Timeline.Maximum/_selected.Rate:0.0}s";
    }

    // Seek by direct pointer or keyboard interaction.
    void Seek(object sender,RoutedPropertyChangedEventArgs<double> e)
    {
        if (_monitor!=null)
        {
            Scrub();
        }
    }

    // One click plays the short preview from the first frame with synchronized audio.
    void Inline(object sender,RoutedEventArgs e) => Attempt(()=>
    {
        if (_clock.IsRunning)
        {
            StopInline(sender,e);
            return;
        }
        Timeline.Value=0;
        if (_selected.Sound)
        {
            _sound=Playback.Audio(_selected);
            _sound.Play();
        }
        PlayGlyph.Data=Geometry.Parse("M0,0 H12 V12 H0Z");
        _clock.Restart();
        CompositionTarget.Rendering+=Advance;
    });

    // Keep the slider position independent of rendering cadence.
    void Advance(object sender,EventArgs e)
    {
        double time=_clock.Elapsed.TotalSeconds*_selected.Rate;
        Timeline.Value=Math.Min(time,Timeline.Maximum);
        if (time>=Timeline.Maximum)
        {
            StopInline(sender,e);
        }
    }

    // Release static event handlers even if the window closes mid-preview.
    void StopInline(object sender,EventArgs e)
    {
        CompositionTarget.Rendering-=Advance;
        _clock.Stop();
        PlayGlyph.Data=Geometry.Parse("M0,0 L11,7 0,14Z");
        if (_sound!=null)
        {
            _sound.Stop();
            _sound.Stream.Dispose();
            _sound.Dispose();
            _sound=null;
        }
    }

    // Escape stops an inline preview before dismissing the editor.
    void HotKey(object sender,KeyEventArgs e)
    {
        if (e.Key!=Key.Escape)
        {
            return;
        }
        if (_clock.IsRunning)
        {
            StopInline(sender,e);
            return;
        }
        Close();
    }

    // Standard frameless window interactions.
    void Drag(object sender,MouseButtonEventArgs e) => DragMove();
    // Keep the hub available on the taskbar.
    void Minimize(object sender,RoutedEventArgs e) => WindowState=WindowState.Minimized;
    // End the editor without altering any client.
    void Exit(object sender,RoutedEventArgs e) => Close();
}

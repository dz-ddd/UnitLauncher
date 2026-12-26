using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace Sequence;

public partial class Editor : Window
{
    Options options;
    Surface display;
    bool loading;

    internal Editor(Options current)
    {
        InitializeComponent();
        string[] names={"警戒橙","紫罗兰","冰蓝","琥珀黄"};
        for(int i=0;i<names.Length;i++)
        {
            var button=new RadioButton {
                Tag=Options.Palette[i], ToolTip=names[i],
                Background=(Brush)new BrushConverter().ConvertFromInvariantString(Options.Palette[i])
            };
            button.Checked+=Edited;
            Swatches.Children.Add(button);
        }
        Populate(current);
    }

    void Populate(Options next)
    {
        loading=true;
        options=next;
        MainText.Text=next.Art.Title;
        SmallText.Text=next.Art.Caption;
        Unit.Text=next.Art.Unit;
        Speed.Value=next.Seconds;
        Audio.IsChecked=next.Sound;
        Swatches.Children.OfType<RadioButton>().Single(b=>(string)b.Tag==next.Art.Accent).IsChecked=true;
        display=new Surface(next.Art);
        Monitor.Child=display;
        loading=false;
        Refresh();
    }

    void Refresh()
    {
        display.Seek(Timeline.Value);
        display.Opacity=Film.Opacity(Timeline.Value);
        Seconds.Text=$"{Speed.Value:F1} 秒";
    }

    void Edited(object sender, RoutedEventArgs e)
    {
        if(loading) return;
        if(sender==MainText || sender==SmallText) Timeline.Value=6.28;
        else Timeline.Value=3.82;
        UpdateDraft();
    }

    void UpdateDraft()
    {
        options.Art.Title=MainText.Text.Trim();
        options.Art.Caption=SmallText.Text.Trim();
        options.Art.Unit=Unit.Text.Trim();
        options.Art.Accent=(string)Swatches.Children.OfType<RadioButton>().Single(b=>b.IsChecked==true).Tag;
        options.Sound=Audio.IsChecked==true;
        options.Seconds=Math.Round(Speed.Value,1);
        Note.Text="尚未保存";
        Refresh();
    }

    void SoundChanged(object sender,RoutedEventArgs e) => UpdateDraft();
    void DurationChanged(object sender,RoutedPropertyChangedEventArgs<double> e)
    {
        if(display!=null && !loading) UpdateDraft();
    }
    void Scrub(object sender,RoutedPropertyChangedEventArgs<double> e)
    {
        if(display!=null) Refresh();
    }
    void Chapter(object sender,RoutedEventArgs e) =>
        Timeline.Value=double.Parse((string)((Button)sender).Tag,CultureInfo.InvariantCulture);

    void Reset(object sender,RoutedEventArgs e)
    {
        Populate(new Options());
        Note.Text="已恢复默认值，保存后生效";
    }

    void Perform(Action action)
    {
        try
        {
            action();
        }
        catch(Exception error)
        {
            MessageBox.Show(this,error.Message,"启动动画设置",MessageBoxButton.OK,MessageBoxImage.Warning);
        }
    }
    void Shortcut(object sender,RoutedEventArgs e) => Perform(()=>
    {
        Desktop.CreateShortcut(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
        Note.Text="已在桌面创建「ChatGPT · EVA 启动」";
    });
    void Preview(object sender,RoutedEventArgs e) => Perform(()=>
    {
        options.Check();
        new Player(options,new WindowInteropHelper(this).Handle,false) { Owner=this }.ShowDialog();
    });
    void Save(object sender,RoutedEventArgs e) => Perform(()=>
    {
        options.Check();
        options.Save();
        Note.Text="已保存，使用 ChatGPT.EVA.exe 启动时生效";
    });
    void DragHeader(object sender,MouseButtonEventArgs e) => DragMove();
    void Exit(object sender,RoutedEventArgs e) => Close();
    void KeyPressed(object sender,KeyEventArgs e)
    {
        if(e.Key==Key.Escape) Close();
    }
}

using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Input;
using Windows.Storage;
using Windows.System;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage.Pickers;
using Windows.UI.ViewManagement;
using static Microsoft.UI.Xaml.Visibility;

namespace Mtsx;

public sealed partial class Shell : Window
{
    static Brush Ink(string hex) => new SolidColorBrush(Windows.UI.Color.FromArgb(255,
        Convert.ToByte(hex[..2],16), Convert.ToByte(hex[2..4],16), Convert.ToByte(hex[4..],16)));
    Brush Accent => Ink(Root.ActualTheme == ElementTheme.Light ? "254DA8" : "9DBBFF");
    Brush Success => Ink(Root.ActualTheme == ElementTheme.Light ? "116746" : "66DAA3");
    static StackPanel Row(double gap=8) => new() { Orientation=Orientation.Horizontal, Spacing=gap };
    static TextBlock Text(string text,double size=14,bool bold=false) => new() {
        Text=text,FontSize=size,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center,
        FontWeight=bold?Microsoft.UI.Text.FontWeights.SemiBold:Microsoft.UI.Text.FontWeights.Normal };
    TextBlock Soft(string text,double size=13)
    {
        var t=Text(text,size); t.Style=(Style)Root.Resources["Muted"]; return t;
    }
    static FontIcon Icon(string glyph,int size=16) => new(){Glyph=glyph,FontSize=size,
        FontFamily=new FontFamily("Segoe Fluent Icons")};
    Border Card(UIElement content) => new(){Child=content,Style=(Style)Root.Resources["Card"]};
    Button ActionButton(string caption,Func<Task> run,string glyph=null)
    {
        var row=Row();
        if(glyph!=null) row.Children.Add(Icon(glyph));
        row.Children.Add(Text(caption));
        var b=new Button{Content=row};
        b.Click+=async (_,_)=>await Safe(async ()=>{
            await run();
            if (page==3) Next.IsEnabled=B(game,"installed");
        });
        return b;
    }
    void Motion(UIElement target,int ms=220,float offset=0)
    {
        if(!new UISettings().AnimationsEnabled)return;
        var visual=ElementCompositionPreview.GetElementVisual(target);
        var anim=visual.Compositor.CreateScalarKeyFrameAnimation();
        anim.Duration=TimeSpan.FromMilliseconds(ms);
        anim.InsertKeyFrame(0,0);anim.InsertKeyFrame(1,1);
        visual.StartAnimation("Opacity",anim);
        if(offset==0)return;
        ElementCompositionPreview.SetIsTranslationEnabled(target,true);
        var move=visual.Compositor.CreateVector3KeyFrameAnimation();
        move.Duration=anim.Duration;
        move.InsertKeyFrame(0,new System.Numerics.Vector3(offset,0,0));
        move.InsertKeyFrame(1,System.Numerics.Vector3.Zero);
        visual.StartAnimation("Translation",move);
    }
    void Rail()
    {
        Steps.Children.Clear();
        for(int i=0;i<4;i++)
        {
            var number=Text(i<page?"\uE73E":$"0{i+1}",13,true);
            if(i<page) number.FontFamily=new("Segoe Fluent Icons");
            number.Foreground=i<page?Success:Accent;
            number.HorizontalAlignment=HorizontalAlignment.Center;
            var circle=new Border{Child=number,Width=30,Height=30,CornerRadius=new(15),
                Background=new SolidColorBrush(Windows.UI.Color.FromArgb(24,128,157,255))};
            var s=Row(10);s.Children.Add(circle);
            bool narrow=Root.ActualWidth<900;
            Theme.Visibility=narrow?Collapsed:Visibility.Visible;
            if(!narrow)s.Children.Add(Text(titles[i],14,i==page));
            var cell=new Border{Child=s,Padding=new(9,10,5,10),CornerRadius=new(8),Opacity=i>page?.68:1};
            if(i==page)cell.Background=new SolidColorBrush(Windows.UI.Color.FromArgb(38,113,149,245));
            Steps.Children.Add(cell);
        }
    }
    void Stage(int index,string heading,string intro,string action)
    {
        page=index;
        Rail();
        Heading.Text=heading;Intro.Text=intro;
        Panel.Children.Clear();Tools.Children.Clear();Summary.Text="";
        Scroll.ChangeView(null,0,null,true);
        Next.Content=action;
        Next.IsEnabled=false;
        Error.IsOpen=false;
        Motion(ContentArea,240,12);
    }
    static Expander Details(string title,string body)
    {
        var t=Text(body,13);
        t.IsTextSelectionEnabled=true;
        return new Expander{Header=title,Content=t,HorizontalAlignment=HorizontalAlignment.Stretch,
            HorizontalContentAlignment=HorizontalAlignment.Stretch};
    }
}

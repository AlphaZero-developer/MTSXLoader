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
    TextBlock Text(string text,double size=14,bool bold=false) {
        var label=new TextBlock {
        Text=text,FontSize=size,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center,
        FontWeight=bold?Microsoft.UI.Text.FontWeights.SemiBold:Microsoft.UI.Text.FontWeights.Normal };
        if(text.StartsWith('@'))Bind(()=>label.Text=Label(text));
        return label;
    }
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
        Wire(b);
        b.Click+=async (_,_)=>await Safe(async ()=>{
            await run();
            if (page==3) Next.IsEnabled=B(game,"installed");
        });
        return b;
    }
    void Rail(int prior=-1)
    {
        Indicator(prior<0?page:prior);
        Steps.Children.Clear();
        for(int i=0;i<4;i++)
        {
            var number=Text($"0{i+1}",13,true);
            number.Foreground=i<page?Success:Accent;
            number.HorizontalAlignment=HorizontalAlignment.Center;
            var badge=new Grid();
            if(i>=page)badge.Children.Add(number);
            else{
                var tick=Tick(24,Success);
                badge.Children.Add(tick);
                if(i==prior&&Animate){
                    badge.Children.Add(number);
                    tick.Loaded+=(_,_)=>{
                        Fade(ElementCompositionPreview.GetElementVisual(number),1,0,90);
                        Trace(tick,12,175,75);
                    };
                }
            }
            var circle=new Border{Child=badge,Width=30,Height=30,CornerRadius=new(15),
                Background=new SolidColorBrush(Windows.UI.Color.FromArgb(24,128,157,255))};
            var s=Row(10);s.Children.Add(circle);
            var compact=Root.ActualWidth<900;
            var caption=compact&&i==0?L("short_detection"):Label(titles[i]);
            s.Children.Add(Text(caption,compact?12:14,i==page));
            var cell=new Border{Child=s,Padding=new(9,10,5,10),CornerRadius=new(8),Opacity=i>page?.68:1};
            Steps.Children.Add(cell);
        }
    }
    void Stage(int index,string heading,string intro,string action)
    {
        int prior=page;
        page=index;
        retint.Clear();
        Numbers.Children.Clear();Numbers.Tag=null;
        Rail(prior);
        translate.Clear();
        lastReport=null;
        headingKey=heading;introKey=intro;summaryKey="";
        Headers();
        Panel.Children.Clear();Tools.Children.Clear();Summary.Text="";
        Scroll.ChangeView(null,0,null,true);
        SetNext(action);
        Next.IsEnabled=false;
        Error.IsOpen=false;
        if(index!=prior)Enter(ContentArea,240,x:Math.Sign(index-prior)*26);
        else if(index!=0)Enter(ContentArea,185);
    }
    Expander Details(string title,string body)
    {
        var t=Text(body,13);
        t.IsTextSelectionEnabled=true;SelectionMenu(t);
        var card=new Expander{Header=title,Content=t,HorizontalAlignment=HorizontalAlignment.Stretch,
            HorizontalContentAlignment=HorizontalAlignment.Stretch};
        if(title.StartsWith('@'))Bind(()=>card.Header=Label(title));
        card.Expanding+=(_,_)=>Enter(t,200,y:-8);
        return card;
    }
}

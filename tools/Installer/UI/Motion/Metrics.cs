using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Shapes;
using Windows.UI.ViewManagement;
using static Microsoft.UI.Xaml.Hosting.ElementCompositionPreview;

namespace Mtsx;

public sealed partial class Shell
{
    Grid bar, meter;
    Border shine;
    float fraction;
    FrameworkElement Meter()
    {
        progress=new ProgressBar{IsIndeterminate=true};
        bar=new Grid{Visibility=Visibility.Collapsed,Height=5,Background=Ink("40485A"),CornerRadius=new(2.5)};
        meter=new Grid{Background=Accent};
        var light=new LinearGradientBrush{StartPoint=new(0,0),EndPoint=new(1,0)};
        foreach(var (offset,a) in new[]{(0d,0),(.5,180),(1d,0)})
            light.GradientStops.Add(new GradientStop{Offset=offset,
                Color=Windows.UI.Color.FromArgb((byte)a,255,255,255)});
        shine=new Border{Background=light,Width=130,HorizontalAlignment=HorizontalAlignment.Left};
        meter.Children.Add(shine);
        bar.Children.Add(meter);
        var host=new Grid{Height=8};
        host.Children.Add(progress);host.Children.Add(bar);
        fraction=0;
        bar.SizeChanged+=(s,_)=>{if(ReferenceEquals(s,bar))Gleam();};
        shine.Unloaded+=(s,_)=>SetIsTranslationEnabled((Border)s,false);
        return host;
    }
    void Gleam()
    {
        if(!Animate||bar.ActualWidth==0)return;
        SetIsTranslationEnabled(shine,true);
        var v=GetElementVisual(shine);
        var a=v.Compositor.CreateVector3KeyFrameAnimation();
        a.InsertKeyFrame(0,new(-130,0,0));
        a.InsertKeyFrame(1,new((float)bar.ActualWidth,0,0),v.Compositor.CreateLinearEasingFunction());
        a.IterationBehavior=AnimationIterationBehavior.Forever;
        Play(v,"Translation",a,1150);
    }
    void Fill(long done,long count)
    {
        if(count==0)return;
        bar.Visibility=Visibility.Visible;
        progress.IsIndeterminate=false;
        progress.Visibility=Visibility.Collapsed;
        var v=GetElementVisual(meter);
        if(fraction==0)v.Scale=new(0,1,1);
        fraction=Math.Clamp((float)done/count,0,1);
        if(!Animate){shine.Visibility=Visibility.Collapsed;v.Scale=new(fraction,1,1);return;}
        var a=v.Compositor.CreateVector3KeyFrameAnimation();
        a.InsertExpressionKeyFrame(0,"this.StartingValue");
        a.InsertKeyFrame(1,new(fraction,1,1));
        Play(v,"Scale",a,160);
    }

    // Only numeric runs move. Labels and units stay aligned while values change.
    void Roll(StackPanel panel,string text)
    {
        var old=panel.Tag as string??"";
        if(text==old)return;
        panel.Tag=text;
        panel.Children.Clear();
        var previous=System.Text.RegularExpressions.Regex.Split(old,@"([0-9]+)");
        var parts=System.Text.RegularExpressions.Regex.Split(text,@"([0-9]+)");
        var row=Row(0);
        panel.Children.Add(row);
        for(int i=0;i<parts.Length;i++)
        {
            string part=parts[i];
            if(part.Length==0)continue;
            var label=Soft(part.Trim());
            if(i%2==0)label.Margin=new(part.StartsWith(" ")?5:0,0,part.EndsWith(" ")?5:0,0);
            if(!Animate||i%2==0||i>=previous.Length||part==previous[i]){
                row.Children.Add(label);continue;
            }
            var window=new Grid{Height=20};
            row.Children.Add(window);
            var prior=Soft(previous[i]);
            window.Children.Add(prior);
            window.Children.Add(label);
            window.SizeChanged+=(_,e)=>window.Clip=new RectangleGeometry{
                Rect=new Windows.Foundation.Rect(0,0,e.NewSize.Width,20)};
            int sign=int.TryParse(part,out int n)&&int.TryParse(previous[i],out int p)&&n<p?-1:1;
            prior.Loaded+=(_,_)=>{
                Slide(prior,Vector3.Zero,new(0,-20*sign,0),155);
                Fade(GetElementVisual(prior),1,0,150);
            };
            label.Loaded+=(_,_)=>Enter(label,155,y:sign*20);
        }
    }
}

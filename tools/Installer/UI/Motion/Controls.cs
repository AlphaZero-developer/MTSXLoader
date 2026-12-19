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
    void Wire(Button button)
    {
        button.Loaded+=(_,_)=>{
            var v=GetElementVisual(button);
            var glow=v.Compositor.CreateSpriteVisual();
            glow.RelativeSizeAdjustment=Vector2.One;
            glow.Brush=v.Compositor.CreateColorBrush(Windows.UI.Color.FromArgb(26,255,255,255));
            glow.Opacity=0;
            SetElementChildVisual(button,glow);
        };
        void Light(bool on)
        {
            if(GetElementChildVisual(button) is not Visual v)return;
            if(Animate)Fade(v,on?0:1,on?1:0,120);
            else v.Opacity=on?1:0;
        }
        button.PointerEntered+=(_,_)=>Light(true);
        button.PointerExited+=(_,_)=>Light(false);
        bool down=false;
        void Press(bool value)
        {
            if(value==down)return;
            down=value;
            if(!Animate){GetElementVisual(button).Scale=Vector3.One;return;}
            Zoom(button,value?1:.97f,value?.97f:1,value?85:140);
        }
        button.AddHandler(UIElement.PointerPressedEvent,
            new Microsoft.UI.Xaml.Input.PointerEventHandler((_,_)=>Press(true)),true);
        button.AddHandler(UIElement.PointerReleasedEvent,
            new Microsoft.UI.Xaml.Input.PointerEventHandler((_,_)=>Press(false)),true);
        button.PointerCaptureLost+=(_,_)=>Press(false);
        button.PointerCanceled+=(_,_)=>Press(false);
        button.IsEnabledChanged+=(_,_)=>{if(!button.IsEnabled){Light(false);Press(false);}};
    }
    void Dropdown(ComboBox box)
    {
        box.DropDownOpened+=(_,_)=>DispatcherQueue.TryEnqueue(()=>{
            for(int i=0;i<box.Items.Count;i++)
                if(box.ContainerFromIndex(i) is UIElement item)Enter(item,175,y:-8,delay:Math.Min(6,i)*18);
        });
    }
    void Trace(Shape path,double length,int duration,int delay=0)
    {
        if(!Animate)return;
        path.StrokeDashArray=new DoubleCollection{length,length};
        var a=new DoubleAnimation{From=length,To=0,Duration=Ms(duration),
            BeginTime=Ms(delay),EnableDependentAnimation=true};
        path.StrokeDashOffset=length;
        Storyboard.SetTarget(a,path);
        Storyboard.SetTargetProperty(a,"StrokeDashOffset");
        var story=new Storyboard();
        story.Children.Add(a);
        story.Begin();
    }
    Polyline Tick(double size,Brush ink)
    {
        var tick=new Polyline{Width=size,Height=size,Stroke=ink,StrokeThickness=size*.082,
            StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
            StrokeLineJoin=PenLineJoin.Round};
        tick.Points=new PointCollection{new(size*.22,size*.50),new(size*.43,size*.71),
            new(size*.80,size*.31)};
        return tick;
    }
    FrameworkElement CompleteMark()
    {
        var host=new Grid{Width=46,Height=46};
        var rim=new Ellipse{Width=42,Height=42,StrokeThickness=2,Stroke=Success};
        var tick=Tick(38,Success);
        retint.Add(()=>rim.Stroke=tick.Stroke=Success);
        host.Children.Add(rim);host.Children.Add(tick);
        host.Loaded+=(_,_)=>{Trace(rim,67,290);Trace(tick,12,200,215);};
        return host;
    }
    FrameworkElement Box(CheckBox box)
    {
        var host=new Grid{Width=32,VerticalAlignment=VerticalAlignment.Center};
        host.Children.Add(box);
        var fill=new Border{Width=20,Height=20,CornerRadius=new(4),IsHitTestVisible=false,
            HorizontalAlignment=HorizontalAlignment.Left,Background=Accent};
        var tick=Tick(18,Ink("101729"));
        fill.Child=tick;
        host.Children.Add(fill);
        void Paint(){
            fill.Background=Accent;
            tick.Stroke=Ink(Root.ActualTheme==ElementTheme.Light?"FFFFFF":"101729");
            fill.Opacity=box.IsEnabled?1:.55;
        }
        void Show(bool value)
        {
            fill.Visibility=value?Visibility.Visible:Visibility.Collapsed;
            if(value&&box.IsLoaded&&Animate){
                Trace(tick,12,140,20);
                var v=GetElementVisual(fill);
                Fade(v,0,box.IsEnabled?1:.55f,135);
            }
        }
        retint.Add(Paint);
        Paint();Show(box.IsChecked==true);
        box.Checked+=(_,_)=>Show(true);
        box.Unchecked+=(_,_)=>Show(false);
        return host;
    }
}

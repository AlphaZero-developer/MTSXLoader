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
    readonly UISettings preferences=new();
    bool Animate => preferences.AnimationsEnabled;
    static TimeSpan Ms(int ms)=>TimeSpan.FromMilliseconds(ms);

    static void Play(CompositionObject target,string key,KeyFrameAnimation frames,int ms,int delay=0)
    {
        frames.Duration=Ms(ms);
        frames.DelayTime=Ms(delay);
        frames.DelayBehavior=AnimationDelayBehavior.SetInitialValueBeforeDelay;
        target.StartAnimation(key,frames);
    }
    static void Fade(Visual v,float from,float to,int ms,int delay=0)
    {
        var a=v.Compositor.CreateScalarKeyFrameAnimation();
        a.InsertKeyFrame(0,from);
        a.InsertKeyFrame(1,to);
        Play(v,"Opacity",a,ms,delay);
    }
    static void Slide(UIElement e,Vector3 start,Vector3 end,int ms,int delay=0)
    {
        SetIsTranslationEnabled(e,true);
        var v=GetElementVisual(e);
        var a=v.Compositor.CreateVector3KeyFrameAnimation();
        a.InsertKeyFrame(0,start);
        a.InsertKeyFrame(1,end,v.Compositor.CreateCubicBezierEasingFunction(new(.18f,.8f),new(.25f,1)));
        Play(v,"Translation",a,ms,delay);
    }
    void Enter(UIElement e,int duration=210,float x=0,float y=0,int delay=0)
    {
        if(!Animate)return;
        Fade(GetElementVisual(e),0,1,duration,delay);
        Slide(e,new(x,y,0),Vector3.Zero,duration,delay);
    }
    void Zoom(FrameworkElement element,float from,float to,int ms)
    {
        if(!Animate)return;
        var v=GetElementVisual(element);
        v.CenterPoint=new((float)element.ActualWidth/2,(float)element.ActualHeight/2,0);
        var a=v.Compositor.CreateVector3KeyFrameAnimation();
        a.InsertKeyFrame(0,new(from,from,1));
        a.InsertKeyFrame(1,new(to,to,1));
        Play(v,"Scale",a,ms);
    }
    void Startup()
    {
        Enter(Root,230,y:14);
        for(int i=0;i<Brand.Children.Count;i++)
            Enter(Brand.Children[i],230,y:-10-i*3,delay:55*i);
        Wire(Next);Wire(Back);
        Dropdown(Theme);
    }
    void Indicator(int prior)
    {
        SetIsTranslationEnabled(Highlight,true);
        var v=GetElementVisual(Highlight);
        var destination=new Vector3(0,56*page,0);
        if(!Animate||prior==page){v.Properties.InsertVector3("Translation",destination);return;}
        var a=v.Compositor.CreateVector3KeyFrameAnimation();
        a.InsertExpressionKeyFrame(0,"this.StartingValue");
        a.InsertKeyFrame(1,destination);
        Play(v,"Translation",a,240);
    }
    void Shake()
    {
        if(!Animate)return;
        SetIsTranslationEnabled(Error,true);
        var v=GetElementVisual(Error);
        var a=v.Compositor.CreateVector3KeyFrameAnimation();
        float[] offsets=[0,-6,5,-3,2,0];
        for(int i=0;i<offsets.Length;i++)a.InsertKeyFrame(i/5f,new(offsets[i],0,0));
        Play(v,"Translation",a,230);
    }
    FrameworkElement Finder()
    {
        var icon=Icon("\uE721",22);
        icon.Width=icon.Height=30;
        icon.Foreground=Accent;
        icon.Loaded+=(_,_)=>{
            if(!Animate)return;
            var v=GetElementVisual(icon);
            v.CenterPoint=new(15,15,0);
            var a=v.Compositor.CreateScalarKeyFrameAnimation();
            a.InsertKeyFrame(0,0);
            a.InsertKeyFrame(1,360,v.Compositor.CreateLinearEasingFunction());
            a.IterationBehavior=AnimationIterationBehavior.Forever;
            Play(v,"RotationAngleInDegrees",a,1250);
        };
        icon.Unloaded+=(_,_)=>GetElementVisual(icon).StopAnimation("RotationAngleInDegrees");
        return icon;
    }

    int themeRequest;
    async Task Blend(ElementTheme theme)
    {
        int request=++themeRequest;
        OldTheme.Source=null;
        if(Animate&&Root.IsLoaded)
        {
            var image=new Microsoft.UI.Xaml.Media.Imaging.RenderTargetBitmap();
            try{
                await image.RenderAsync(Root);
                if(request!=themeRequest)return;
                OldTheme.Source=image;
            }catch(System.Runtime.InteropServices.COMException){ }
        }
        if(request!=themeRequest)return;
        Root.RequestedTheme=theme;
        Rail();
        foreach(var refresh in retint)refresh();
        if(OldTheme.Source==null)return;
        var v=GetElementVisual(OldTheme);
        var group=v.Compositor.CreateScopedBatch(CompositionBatchTypes.Animation);
        group.Completed+=(_,_)=>DispatcherQueue.TryEnqueue(()=>{
            if(request==themeRequest)OldTheme.Source=null;
        });
        Fade(v,1,0,240);
        group.End();
    }
    readonly List<Action> retint=new();
}

#if AUDIT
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
    async Task Audit()
    {
        if(Environment.GetEnvironmentVariable("MTSX_CAPTURE") is not string path)return;
        try{
            if(Language.Preferred((string[])["de-DE","ru-KZ","en-GB"])!="ru"||
                Language.Preferred((string[])["en-CA","ru"])!="en"||Language.Preferred((string[])["zh-Hans"])!="en")
                throw new Exception("Preferred language order");
            if(lang.Choice!=0||lang.Active!="en")throw new Exception("System fallback");
            Locale.SelectedIndex=1;
            if(new Language().Active!="ru"||lang.Count("mod",21)!=F("mod.one",21)||
                lang.Count("mod",12)!=F("mod.other",12)||lang.Count("mod",22)!=F("mod.few",22))
                throw new Exception("Russian preference or plural");
            Locale.SelectedIndex=0;
            if(new Language().Choice!=0||lang.Active!="en")throw new Exception("System reset");
            SetBack("@close");
            if(!File.Exists(Path.Combine(path,"close.test")))await Capture(path,"found");
            string dir=Path.GetFullPath(Path.Combine(path,"..","mtsx-fixture"));
            if(!File.Exists(Path.Combine(dir,".test-only")))throw new Exception("Test directory required");
            await Search("inspect",dir);
            if(root!=dir)throw new Exception("Unexpected destination");
            if(File.Exists(Path.Combine(path,"close.test")))
            {
                await Choose("install");
                ids.Add("MoreEvents");
                await Preview();
                if(!Next.IsEnabled)throw new IOException("Nonempty test plan required");
                var pending=Apply();
                if(!Process.GetCurrentProcess().CloseMainWindow())throw new IOException("WM_CLOSE failed");
                try{await pending;throw new Exception("Commit occurred after WM_CLOSE");}
                catch(IOException ex) when(ex.Message=="cancelled"){
                    File.WriteAllText(Path.Combine(path,"closed.txt"),ex.Message);
                }
                return;
            }
            await Choose("install");
            SetBack("@back");
            await Capture(path,"components");
            if(!items.Any(n=>S(n["item"],"id")=="Competition"&&S(n["item"],"channel")=="alpha"))
                throw new Exception("Missing Competition alpha");
            Scroll.ChangeView(null,Scroll.ScrollableHeight,null,true);
            var alpha=Panel.Children.OfType<Expander>().ElementAt(
                items.TakeWhile(n=>S(n["item"],"id")!="Competition").Count());
            alpha.IsExpanded=true;
            await Capture(path,"alpha");
            alpha.IsExpanded=false;
            Scroll.ChangeView(null,0,null,true);
            AppWindow.Resize(new(764,548));
            await Capture(path,"narrow");
            AppWindow.Resize(new(980,712));
            await Task.Delay(250);
            await Preview();
            await Capture(path,"plan");
            SetBack("@cancel");
            progressCapture=path;
            await Apply();
            if(progressCapture!=null)throw new Exception("No progress events");
            SetBack("@close");
            await Capture(path,"complete");
            Theme.SelectedIndex=1;
            await Search("inspect",dir);
            await Capture(path,"light");
            await Choose("remove");
            SetBack("@back");
            await Capture(path,"remove");
            await Choose("update");
            await Capture(path,"update");
            await Choose("repair");
            await Capture(path,"repair");
            await Choose("uninstall");
            await Capture(path,"uninstall");
            await Choose("undo");
            await Capture(path,"undo");
            SetBack("@close");
            await Search("inspect",path);
            await Capture(path,"error");
            Locale.SelectedIndex=0;
        }catch(Exception e){File.WriteAllText(Path.Combine(path,"error.txt"),e.ToString());}
        closing=true;
    }
    string progressCapture;
    async Task Capture(string path,string name)
    {
        await Task.Delay(name is "components" or "complete" or "remove" or "repair" or "update"?650:400);
        var selected=ids.ToArray();
        var original=page;
        var opened=Panel.Children.OfType<Expander>().Where(c=>c.IsExpanded).ToList();
        var position=Scroll.VerticalOffset;
        var report=lastReport;
        foreach(int choice in new[]{2,1})
        {
            Locale.SelectedIndex=choice;
            await Task.Delay(230);
            if(page!=original||!ids.SetEquals(selected)||opened.Any(c=>!c.IsExpanded)||
                report!=lastReport||lang.Active!=(choice==2?"en":"ru")||new Language().Choice!=choice)
                throw new Exception("Lost state: "+name);
            if(name=="alpha"&&position>0&&Scroll.VerticalOffset==0)
                throw new Exception("Scroll position lost");
            VerifyLayout(Root);
            foreach(int dpi in new[]{100,125,150,200})
            {
                var shot=new Microsoft.UI.Xaml.Media.Imaging.RenderTargetBitmap();
                await shot.RenderAsync(Root,(int)(Root.ActualWidth*dpi/100),(int)(Root.ActualHeight*dpi/100));
                await Save(shot,path,$"{name}-{lang.Active}-{dpi}");
            }
        }
    }
    void VerifyLayout(DependencyObject node)
    {
        if(node is UIElement element&&element.Visibility==Collapsed)return;
        if(node is TextBlock text&&text.ActualWidth>0&&text.ActualHeight>0){
            if(text.IsTextTrimmed)throw new Exception("Trimmed: "+text.Text);
            if(text.Text.StartsWith('@'))throw new Exception("Missing resource: "+text.Text);
            var point=text.TransformToVisual(Root).TransformPoint(new Windows.Foundation.Point());
            if(point.X>=0&&point.X+text.ActualWidth>Root.ActualWidth+1)
                throw new Exception("Overflow: "+text.Text);
        }
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(node);i++)
            VerifyLayout(VisualTreeHelper.GetChild(node,i));
    }
    async Task Save(Microsoft.UI.Xaml.Media.Imaging.RenderTargetBitmap bitmap,string path,string name)
    {
        var pixels=await bitmap.GetPixelsAsync();
        using var file=File.Create(Path.Combine(path,name+".png"));
        using var stream=file.AsRandomAccessStream();
        var enc=await Windows.Graphics.Imaging.BitmapEncoder.CreateAsync(
            Windows.Graphics.Imaging.BitmapEncoder.PngEncoderId,stream);
        enc.SetPixelData(Windows.Graphics.Imaging.BitmapPixelFormat.Bgra8,
            Windows.Graphics.Imaging.BitmapAlphaMode.Ignore,(uint)bitmap.PixelWidth,
            (uint)bitmap.PixelHeight,96,96,System.Runtime.InteropServices.WindowsRuntime.WindowsRuntimeBufferExtensions.ToArray(pixels));
        await enc.FlushAsync();
    }
}
#endif

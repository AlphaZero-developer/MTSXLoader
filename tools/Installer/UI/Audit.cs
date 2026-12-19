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
            Back.Content="Закрыть";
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
                catch(IOException ex) when(ex.Message.Contains("отменена")){
                    File.WriteAllText(Path.Combine(path,"closed.txt"),ex.Message);
                }
                return;
            }
            await Choose("install");
            Back.Content="Назад";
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
            foreach(int dpi in new[]{100,125,150,175,200})
            {
                var shot=new Microsoft.UI.Xaml.Media.Imaging.RenderTargetBitmap();
                await shot.RenderAsync(Root,(int)(Root.ActualWidth*dpi/100),(int)(Root.ActualHeight*dpi/100));
                await Save(shot,path,$"components-{dpi}");
            }
            await Preview();
            await Capture(path,"plan");
            Back.Content="Отменить";
            var task=Apply();
            await Capture(path,"progress");
            await task;
            Back.Content="Закрыть";
            await Capture(path,"complete");
            Theme.SelectedIndex=1;
            await Search("inspect",dir);
            await Capture(path,"light");
            await Choose("remove");
            Back.Content="Назад";
            await Capture(path,"remove");
        }catch(Exception e){File.WriteAllText(Path.Combine(path,"error.txt"),e.ToString());}
        closing=true;
    }
    async Task Capture(string path,string name)
    {
        await Task.Delay(name is "components" or "complete" or "remove"?625:350);
        var bitmap=new Microsoft.UI.Xaml.Media.Imaging.RenderTargetBitmap();
        await bitmap.RenderAsync(Root);
        await Save(bitmap,path,name);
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

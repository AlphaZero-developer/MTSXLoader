using System.Diagnostics;
using System.IO.Pipes;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Mtsx;

public sealed partial class Shell
{
    async Task<JsonNode> Read(StreamReader reader)
    {
        while (await reader.ReadLineAsync() is string line)
        {
            var msg = JsonNode.Parse(line);
            if (B(msg,"denied")) throw new UnauthorizedAccessException();
            if (msg["error"] != null) throw new Failure(msg["error"]);
            if (msg["result"] != null) return msg["result"];
            if (page == 2) Report(msg);
#if AUDIT
            if(progressCapture is string path&&N(msg,"count")>0){
                progressCapture=null;
                await Capture(path,"progress");
            }
#endif
        }
        throw new Failure(new JsonObject{["code"]="no_result"});
    }

    async Task<JsonNode> Elevated(string core,string request)
    {
        input=null;
        var dialog=new ContentDialog{
            XamlRoot=Root.XamlRoot,RequestedTheme=Root.RequestedTheme,
            Title=L("permission"),
            Content=L("elevate")+"\n"+root,
            PrimaryButtonText=L("continue"),CloseButtonText=L("dismiss")
        };
        if(await dialog.ShowAsync()!=ContentDialogResult.Primary||closing)
            throw new Failure(new JsonObject{["code"]="cancelled"});
        string id=Guid.NewGuid().ToString("N");
        using var pipe=new NamedPipeServerStream("MTSX-"+id,PipeDirection.InOut,1,
            PipeTransmissionMode.Byte,PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly);
        var start=new ProcessStartInfo(core,id){
            UseShellExecute=true,Verb="runas",WorkingDirectory=AppContext.BaseDirectory,
            WindowStyle=ProcessWindowStyle.Hidden};
        using var proc=await Task.Run(()=>Process.Start(start));
        using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(15));
        await pipe.WaitForConnectionAsync(timeout.Token);
        using var reader=new StreamReader(pipe,Encoding.UTF8,true,1024,true);
        using var writer=new StreamWriter(pipe,new UTF8Encoding(false),1024,true){AutoFlush=true};
        input=writer;
        await writer.WriteLineAsync(request);
        if(closing)Cancel();
        return await Read(reader);
    }
}

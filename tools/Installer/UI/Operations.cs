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
    TextBlock current,output;
    StackPanel rate;
    ProgressBar progress;
    string DisplayName(string id)=>items?.Any(n=>S(n["item"],"id")==id&&
        S(n["item"],"channel")=="alpha")==true?F("alpha_name",id):id;
    JsonNode lastReport;
    string LogText()=>string.Join("\n",journal.Select(m=>Message(m,"step")));
    void Report(JsonNode msg)
    {
        if(current==null)return;
        journal.Add(msg);
        lastReport=msg;
        if(N(msg,"count")>0)Fill(N(msg,"done"),N(msg,"count"));
        RenderReport(msg,true);
    }
    void RenderReport(JsonNode msg,bool append=false)
    {
        current.Text=Message(msg,"step");
        output.Text=append?(journal.Count==1?"":output.Text+"\n")+current.Text:LogText();
        long total=N(msg,"total"),bytes=N(msg,"bytes"),ms=N(msg,"elapsed");
        long count=N(msg,"count"),done=N(msg,"done");
        string line=count>0?F("writing",done,count,100d*done/count):"";
        if(total>0)
        {
            line=F("received",Size(bytes),Size(total));
            if(ms>200&&bytes>0)line+="   "+F("speed",Size(bytes*1000/ms),(total-bytes)*ms/1000/bytes);
        }
        Roll(rate,line);
    }
    void Progress()
    {
        journal.Clear();
        Stage(2,"@installation","Mad Games Tycoon 2","@apply");
        var box=new StackPanel{Spacing=15};
        current=Text("@preparation",16,true);
        rate=new StackPanel();
        box.Children.Add(current);box.Children.Add(Meter());box.Children.Add(rate);
        Panel.Children.Add(Card(box));
        var details=Details("@log","");
        output=(TextBlock)details.Content;
        Panel.Children.Add(details);
    }
    async Task Preview()
    {
        Progress();
        var result=await Call("preview");
        token=S(result,"token");
        var changes=result["changes"].AsArray();
        var action=mode switch{"remove"=>"@remove_mods","uninstall"=>"@uninstall",
            "undo"=>"@undo","recover" or "repair"=>"@repair","update"=>"@update",_=>"@install"};
        Stage(2,"@plan",root,action);
        string Change(JsonNode c)
        {
            var verb=S(c,"before")==""?"add":S(c,"after")==""?"remove":"replace";
            return L(verb)+"   "+S(c,"key");
        }
        var keep=result["keep"].AsArray();
        string Block()=>(mode=="uninstall"?L("restore_hint")+"\n":mode=="repair"?L("repair_hint")+"\n":"")+
            L("changes")+"   "+changes.Count+"\n"+L("download")+"   "+Size(N(result,"download"))+
            "\n"+L("required")+"   "+Size(N(result,"required"));
        var box=new StackPanel{Spacing=10};
        box.Children.Add(Text(Block,16));
        var names=changes.Select(c=>S(c,"key").Split('\\'))
            .Where(s=>s.Length>2&&s[0]=="mods").Select(s=>s[1]).Distinct().ToList();
        if(names.Count>0)box.Children.Add(Text(()=>string.Join("   •   ",names.Select(DisplayName)),13));
        Panel.Children.Add(Card(box));
        if(changes.Count>0)Panel.Children.Add(Details(()=>L("backup"),
            ()=>L("backup_hint")+"\n"+string.Join("\n",changes.Select(Change))));
        if(keep.Count>0)Panel.Children.Add(Details(()=>F("kept",keep.Count),
            ()=>string.Join("\n",keep.Select(k=>k.ToString()))));
        Next.IsEnabled=(changes.Count>0||mode=="recover")&&N(game,"free")>=N(result,"required");
        SetSummary(Next.IsEnabled?"@settings_hint":
            changes.Count==0?"@unchanged":"@no_space");
    }
    async Task Apply()
    {
        Progress();
        Next.IsEnabled=false;
        var result=await Call("apply");
        game=result["game"];
        items=result["list"].AsArray();
        Stage(3,mode switch{"remove" or "uninstall"=>"@removed",
            "undo" or "recover"=>"@restored",_=>"@complete"},
            "Mad Games Tycoon 2","@launch");
        var icon=CompleteMark();
        var line=Row(18);
        line.Children.Add(icon);
        string v=S(game,"version");
        int count=items.Skip(3).Count(n=>B(n,"installed"));
        line.Children.Add(Text(()=>(v==""?L("loader_removed"):$"MTSXLoader {v}")+
            "\n"+lang.Count("mod",count),17,true));
        Panel.Children.Add(Card(line));
        Panel.Children.Add(Soft(root));
        var writes=journal.Where(s=>S(s,"step")=="applied").Select(s=>s["args"][0].ToString()).ToList();
        Panel.Children.Add(Text(()=>lang.Count("change",writes.Count)));
        var names=writes.Select(s=>s.Split('\\')).Where(s=>s.Length>2&&s[0].EndsWith("mods"))
            .Select(s=>s[1]).Distinct().ToList();
        if(names.Count>0)Panel.Children.Add(Text(()=>string.Join("   •   ",names.Select(DisplayName)),13));
        Panel.Children.Add(Details(()=>L("view_log"),LogText));
        Panel.Children.Add(ActionButton("@open_mods",async ()=>{
            var dir=Path.Combine(root,"mods");
            await Launcher.LaunchFolderPathAsync(Directory.Exists(dir)?dir:root);
        },"\uE8B7"));
        Next.IsEnabled=true;
    }
}

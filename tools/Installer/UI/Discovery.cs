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
    async Task Search(string cmd,string path=null)
    {
        game=null;
        Stage(0,"MTSX Installer","@intro","@continue");
        var wait=Row(14);
        wait.Children.Add(Finder());
        wait.Children.Add(Text("@searching",16));
        Panel.Children.Add(wait);
        var found=await Call(cmd,path);
        Panel.Children.Clear();
        var games=found["games"].AsArray();
        if(games.Count==0)
        {
            Panel.Children.Add(Card(Text("@not_found",16)));
            SearchTools();
            return;
        }
        if(games.Count>1)
        {
            var choose=new ComboBox{HorizontalAlignment=HorizontalAlignment.Stretch};
            Dropdown(choose);
            Bind(()=>Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(choose,L("choose_game")));
            foreach(var g in games)
            {
                var choice=new ComboBoxItem();
                Bind(()=>choice.Content=$"{S(g,"root")}  •  {BuildId(g)}  •  {S(g,"version")}  •  "+
                    L(g["error"]==null?"compatible":"check_build"));
                choose.Items.Add(choice);
            }
            choose.SelectedIndex=0;
            choose.SelectionChanged+=async (_,_)=>await Safe(()=>ShowGame(games[choose.SelectedIndex]));
            Tools.Children.Add(choose);
        }
        await ShowGame(games[0]);
    }
    string BuildId(JsonNode g)=>S(g,"build")==""?L("unknown"):S(g,"build");
    async Task ShowGame(JsonNode g)
    {
        game=g;root=S(g,"root");
        Panel.Children.Clear();
        var content=new StackPanel{Spacing=17};
        var top=Row(15);
        var icon=new Image{Width=54,Height=54};
        top.Children.Add(icon);
        var title=new StackPanel{Spacing=4};
        title.Children.Add(Text("Mad Games Tycoon 2",20,true));
        var error=g["error"];
        var status=Text(error==null?"@supported":"@failed",14,true);
        status.Foreground=error==null?Success:Accent;
        title.Children.Add(status);top.Children.Add(title);
        content.Children.Add(top);
        var path=Soft(root,14);path.IsTextSelectionEnabled=true;SelectionMenu(path);
        content.Children.Add(path);
        var grid=new Grid{ColumnSpacing=12};
        var v=S(g,"version");
        foreach(var pair in new[]{("Steam Build ID",S(g,"build")==""?"@unknown":S(g,"build")),("Unity",S(g,"unity")==""?"@unknown":S(g,"unity")),
            ("MTSXLoader",v==""?"@none":v),("@free","")})
        {
            var column=new StackPanel{Spacing=4};
            column.Children.Add(Soft(pair.Item1));column.Children.Add(pair.Item1=="@free"?
                Text(()=>F("gb",N(g,"free")/1073741824d),14,true):Text(pair.Item2,14,true));
            Grid.SetColumn(column,grid.ColumnDefinitions.Count);
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.Children.Add(column);
        }
        content.Children.Add(grid);
        var links=Row();
        links.Children.Add(ActionButton("@change_folder",()=>Pick(false),"\uE8B7"));
        links.Children.Add(ActionButton("@retry",()=>Search("find"),"\uE72C"));
        links.Children.Add(ActionButton("@open",async ()=>{
            await Launcher.LaunchFolderPathAsync(root); Next.IsEnabled=error==null; },"\uE8A7"));
        var menu=new MenuFlyout();
        var exe=new MenuFlyoutItem();Bind(()=>exe.Text=L("choose_exe"));
        exe.Click+=async (_,_)=>await Safe(()=>Pick(true));
        var deep=new MenuFlyoutItem();Bind(()=>deep.Text=L("deep"));
        deep.Click+=async (_,_)=>await Safe(()=>Search("deep"));
        menu.Items.Add(exe);menu.Items.Add(deep);
        var more=new Button{Content=Icon("\uE712"),Flyout=menu};
        Wire(more);
        Bind(()=>ToolTipService.SetToolTip(more,L("more")));
        links.Children.Add(more);
        menu.Opened+=(_,_)=>{
            Enter(exe,175,y:-8);
            Enter(deep,175,y:-8,delay:20);
        };
        content.Children.Add(links);
        var card=Card(content);
        card.Loaded+=(_,_)=>{Enter(card,215,y:7);Zoom(card,.975f,1,215);};
        retint.Clear();
        retint.Add(()=>status.Foreground=error==null?Success:Accent);
        Panel.Children.Add(card);
        bool installed=B(g,"installed");
        if(B(g,"pending"))
        {
            Panel.Children.Add(Text("@recovery_hint"));
            Panel.Children.Add(ActionButton("@recover",()=>Choose("recover")));
        }
        else if(error==null)
        {
            if(installed)
            {
                var heading=Soft("@maintenance",12);
                heading.Margin=new(0,14,0,2);
                Panel.Children.Add(heading);
                var bar=Row();
                bar.Children.Add(ActionButton("@update",()=>Choose("update"),"\uE895"));
                bar.Children.Add(ActionButton("@repair",()=>Choose("repair"),"\uE90F"));
                bar.Children.Add(ActionButton("@remove",()=>Choose("remove"),"\uE74D"));
                Panel.Children.Add(bar);
            }
            if(B(g,"undo"))Panel.Children.Add(ActionButton("@undo_last",()=>Choose("undo"),"\uE7A7"));
            SetNext(installed?"@modify":"@continue");
            Next.IsEnabled=true;
        }
        else ShowError(()=>Message(g["error"]));
        if(!installed)Panel.Children.Add(Soft("@drop"));
        try{
            var file=await StorageFile.GetFileFromPathAsync(Path.Combine(root,"Mad Games Tycoon 2.exe"));
            using var thumb=await file.GetThumbnailAsync(Windows.Storage.FileProperties.ThumbnailMode.SingleItem,128);
            var image=new Microsoft.UI.Xaml.Media.Imaging.BitmapImage();
            await image.SetSourceAsync(thumb);icon.Source=image;
        }catch(Exception){icon.Visibility=Collapsed;}
    }
    void SearchTools(bool found=false)
    {
        var row=Row();
        if(!found)row.Children.Add(ActionButton("@choose_folder",()=>Pick(false)));
        row.Children.Add(ActionButton("@choose_exe",()=>Pick(true)));
        row.Children.Add(ActionButton("@retry",()=>Search("find"),"\uE72C"));
        Panel.Children.Add(row);
        Panel.Children.Add(ActionButton("@deep",()=>Search("deep"),"\uE721"));
    }
    async Task Pick(bool file)
    {
        var h=WinRT.Interop.WindowNative.GetWindowHandle(this);
        IStorageItem selected;
        if(file){
            var pick=new FileOpenPicker();
            WinRT.Interop.InitializeWithWindow.Initialize(pick,h);
            pick.FileTypeFilter.Add(".exe");selected=await pick.PickSingleFileAsync();
        }else{
            var pick=new FolderPicker();
            WinRT.Interop.InitializeWithWindow.Initialize(pick,h);
            pick.FileTypeFilter.Add("*");selected=await pick.PickSingleFolderAsync();
        }
        if(selected!=null)await Search("inspect",selected.Path);
        else Next.IsEnabled=game!=null&&game["error"]==null&&!B(game,"pending");
    }
    void Over(object sender,DragEventArgs e)
    {
        if(!busy&&page==0&&e.DataView.Contains(StandardDataFormats.StorageItems))
            e.AcceptedOperation=DataPackageOperation.Copy;
    }
    async void Dropped(object sender,DragEventArgs e)
    {
        if(page!=0||busy)return;
        await Safe(async ()=>{
            var first=(await e.DataView.GetStorageItemsAsync()).FirstOrDefault();
            if(first!=null)await Search("inspect",first.Path);
        });
    }
}

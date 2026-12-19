using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using System.Text.Json.Nodes;
namespace Mtsx;

public sealed partial class Shell
{
    readonly Language lang=new();
    readonly List<Action> translate=new();
    string headingKey="MTSX Installer",introKey="@intro",summaryKey="",nextKey="@continue",backKey="@back";
    Func<string> errorText;
    bool switching;
    string L(string key)=>lang.Get(key);
    string F(string key,params object[] args)=>string.Format(lang.Culture,L(key),args);
    string Label(string key)=>key.StartsWith('@')?L(key[1..]):key;
    string Size(long n)=>n>=1048576?F("mb",n/1048576d):F("kb",n/1024d);
    string Message(JsonNode msg,string field="code")
    {
        object[] args=msg["args"]?.AsArray().Select(x=>(object)x.ToString()).ToArray()??[];
        return F(S(msg,field),args);
    }
    sealed class Failure(JsonNode data):IOException(S(data,"code"))
    {
        public JsonNode DataNode=>data;
    }
    void ShowError(Func<string> message)
    {
        errorText=message;
        Error.Message=message();
        Error.IsOpen=true;
        DispatcherQueue.TryEnqueue(()=>LocalizeDismiss(Error));
        Shake();
    }
    void LocalizeDismiss(DependencyObject element)
    {
        if(element is Button button){
            AutomationProperties.SetName(button,L("close_error"));
            ToolTipService.SetToolTip(button,L("close_error"));
        }
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(element);i++)
            LocalizeDismiss(VisualTreeHelper.GetChild(element,i));
    }
    void Bind(Action action)
    {
        translate.Add(action);
        action();
    }
    void SetBack(string key)=>Back.Content=Label(backKey=key);
    void SetNext(string key)=>Next.Content=Label(nextKey=key);
    void SetSummary(string key)=>Summary.Text=Label(summaryKey=key);
    void Headers()
    {
        Heading.Text=Label(headingKey);
        Intro.Text=Label(introKey);
        SetBack(backKey);
        SetNext(nextKey);
        SetSummary(summaryKey);
        if(Error.IsOpen&&errorText!=null)Error.Message=errorText();
    }
    void Options()
    {
        switching=true;
        Root.Language=lang.Active;
        var theme=Math.Max(0,Theme.SelectedIndex);
        Theme.ItemsSource=new[]{L("dark"),L("light"),L("default_theme")};
        Theme.SelectedIndex=theme;
        Locale.ItemsSource=new[]{L("system"),L("russian"),L("english")};
        Locale.SelectedIndex=lang.Choice;
        AutomationProperties.SetName(Theme,L("theme"));
        AutomationProperties.SetName(Locale,L("language"));
        ToolTipService.SetToolTip(Theme,L("theme"));
        ToolTipService.SetToolTip(Locale,L("language"));
        switching=false;
    }
    void InitLanguage()
    {
        Options();
        Headers();
        Locale.SelectionChanged+=(_,_)=>{
            if(switching||Locale.SelectedIndex<0||Locale.SelectedIndex==lang.Choice)return;
            lang.Select(Locale.SelectedIndex);
            Options();
            Headers();
            if(Error.IsOpen)LocalizeDismiss(Error);
            Rail();
            foreach(var paint in translate.ToArray())paint();
            if(page==1)UpdateTotals();
            if(page==2&&lastReport!=null)RenderReport(lastReport);
            if(Animate)Fade(ElementCompositionPreview.GetElementVisual(Body),.42f,1,135);
            try{lang.Save();}
            catch(Exception e) when(e is IOException or UnauthorizedAccessException){
                ShowError(()=>L("save_failed"));
            }
        };
        Dropdown(Locale);
    }
    TextBlock Text(Func<string> label,double size=14,bool bold=false)
    {
        var t=Text("",size,bold);
        Bind(()=>t.Text=label());
        return t;
    }
    Expander Details(Func<string> title,Func<string> body)
    {
        var card=Details("","");
        Bind(()=>{
            if(title!=null)card.Header=title();
            ((TextBlock)card.Content).Text=body();
        });
        return card;
    }
    void SelectionMenu(TextBlock t)
    {
        var flyout=new MenuFlyout();
        var copy=new MenuFlyoutItem();
        var all=new MenuFlyoutItem();
        copy.Click+=(_,_)=>t.CopySelectionToClipboard();
        all.Click+=(_,_)=>t.SelectAll();
        flyout.Opening+=(_,_)=>{
            copy.Text=L("copy");all.Text=L("select_all");
            copy.IsEnabled=t.SelectedText.Length!=0;
        };
        flyout.Items.Add(copy);
        flyout.Items.Add(all);
        t.ContextFlyout=flyout;
    }
}

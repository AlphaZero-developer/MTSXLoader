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
        S(n["item"],"channel")=="alpha")==true?id+" (Альфа)":id;
    void Report(JsonNode msg)
    {
        if(current==null)return;
        var step=S(msg,"step");
        current.Text=step;
        journal.Add(step);
        output.Text=string.Join("\n",journal);
        long total=N(msg,"total"),bytes=N(msg,"bytes"),ms=N(msg,"elapsed");
        long count=N(msg,"count"),done=N(msg,"done");
        string line="";
        if(count>0)
        {
            Fill(done,count);
            line=$"Запись файлов    {done} из {count}    •    {100d*done/count:N0}%";
        }
        if(total>0)
        {
            line=$"{Size(bytes)} из {Size(total)}";
            if(ms>200&&bytes>0)line+=$"   {Size(bytes*1000/ms)}/с   ~{(total-bytes)*ms/1000/bytes} с";
        }
        Roll(rate,line);
    }
    void Progress()
    {
        journal.Clear();
        Stage(2,"Установка","Mad Games Tycoon 2","Применить");
        var box=new StackPanel{Spacing=15};
        current=Text("Подготовка",16,true);
        rate=new StackPanel();
        box.Children.Add(current);box.Children.Add(Meter());box.Children.Add(rate);
        Panel.Children.Add(Card(box));
        var details=Details("Журнал операций","");
        output=(TextBlock)details.Content;
        Panel.Children.Add(details);
    }
    async Task Preview()
    {
        Progress();
        var result=await Call("preview");
        token=S(result,"token");
        var changes=result["changes"].AsArray();
        var action=mode switch{"remove"=>"Удалить моды","uninstall"=>"Удалить загрузчик",
            "undo"=>"Откатить","recover" or "repair"=>"Восстановить","update"=>"Обновить",_=>"Установить"};
        Stage(2,"План изменений",root,action);
        var lines=new List<string>();
        foreach(var c in changes)
        {
            var verb=S(c,"before")==""?"Добавить":S(c,"after")==""?"Удалить":"Заменить";
            lines.Add($"{verb}   {S(c,"key")}");
        }
        var keep=result["keep"].AsArray();
        string block=$"Изменений файлов   {changes.Count}\nЗагрузка   {Size(N(result,"download"))}"+
            $"\nТребуется места с учётом копии   {Size(N(result,"required"))}";
        if(mode=="uninstall")block="Будет восстановлена исходная игровая сборка.\n"+block;
        if(mode=="repair")block="Изменённые DLL из реестра установки будут заменены с резервной копией.\n"+block;
        var box=new StackPanel{Spacing=10};
        box.Children.Add(Text(block,16));
        var names=changes.Select(c=>S(c,"key").Split('\\'))
            .Where(s=>s.Length>2&&s[0]=="mods").Select(s=>s[1]).Distinct().ToList();
        if(names.Count>0)box.Children.Add(Soft(string.Join("   •   ",names.Select(DisplayName))));
        Panel.Children.Add(Card(box));
        if(lines.Count>0)Panel.Children.Add(Details("Изменения и резервное копирование",
            "Предыдущие версии заменяемых и удаляемых файлов сохраняются в .mtsx-last.zip.\n"+
            string.Join("\n",lines)));
        if(keep.Count>0)Panel.Children.Add(Details($"Сохраняются без изменений ({keep.Count})",
            string.Join("\n",keep.Select(k=>k.ToString()))));
        Next.IsEnabled=(changes.Count>0||mode=="recover")&&N(game,"free")>=N(result,"required");
        Summary.Text=Next.IsEnabled?"Сохранения и настройки игры останутся без изменений.":
            changes.Count==0?"Нет изменений. Проверь список сохранённых файлов.":"Недостаточно места.";
    }
    async Task Apply()
    {
        Progress();
        Next.IsEnabled=false;
        var result=await Call("apply");
        game=result["game"];
        items=result["list"].AsArray();
        Stage(3,mode switch{"remove" or "uninstall"=>"Удаление завершено",
            "undo" or "recover"=>"Откат завершён",_=>"Установка завершена"},
            "Mad Games Tycoon 2","Запустить игру");
        var icon=CompleteMark();
        var line=Row(18);
        line.Children.Add(icon);
        string v=S(game,"version");
        int count=items.Skip(3).Count(n=>B(n,"installed"));
        line.Children.Add(Text((v==""?"Загрузчик удалён":$"MTSXLoader {v}")+
            $"\nУстановлено модов   {count}",17,true));
        Panel.Children.Add(Card(line));
        Panel.Children.Add(Soft(root));
        var writes=journal.Where(s=>s.StartsWith("Применено")).ToList();
        Panel.Children.Add(Text($"Проверено изменений   {writes.Count}"));
        var names=writes.Select(s=>s.Split('\\')).Where(s=>s.Length>2&&s[0].EndsWith("mods"))
            .Select(s=>s[1]).Distinct().ToList();
        if(names.Count>0)Panel.Children.Add(Soft(string.Join("   •   ",names.Select(DisplayName))));
        Panel.Children.Add(Details("Посмотреть журнал",string.Join("\n",journal)));
        Panel.Children.Add(ActionButton("Открыть папку модов",async ()=>{
            var dir=Path.Combine(root,"mods");
            await Launcher.LaunchFolderPathAsync(Directory.Exists(dir)?dir:root);
        },"\uE8B7"));
        Next.IsEnabled=true;
    }
}

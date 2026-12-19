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
    readonly Dictionary<string,CheckBox> boxes=new();
    readonly HashSet<string> manual=new();
    readonly Dictionary<string,TextBlock> states=new();
    readonly string[] glyphs=["\uE74C","\uE943","\uE895","\uE710","\uE909","\uE81C",
        "\uE9D2","\uE916","\uE8C7","\uE91B","\uE950","\uE71C","\uE902","\uE9D9","\uE787"];
    async Task Choose(string value)
    {
        mode=value;
        ids.Clear();
        if(value is "undo" or "uninstall" or "recover"){await Preview();return;}
        Summary.Text="Проверяем компоненты и подписи…";
        items=(await Call("list")).AsArray();
        foreach(var n in items.Skip(3))
        {
            if(value=="update"&&S(n,"status")=="Доступно обновление"||
               value=="repair"&&B(n,"owned")||
               value=="install"&&!B(game,"installed")&&S(n["item"],"id") is "AutoAddons" or "Countries" or "CountryEras")
                ids.Add(S(n["item"],"id"));
        }
        manual.Clear();
        manual.UnionWith(ids);
        Components();
    }
    void Components()
    {
        bool remove=mode=="remove";
        var header=mode switch{"remove"=>"Удаление компонентов","repair"=>"Восстановление",
            "update"=>"Обновление компонентов",_=>"Компоненты"};
        Stage(1,header,remove?"Отметь моды, которые нужно удалить.":"Снятие галочки оставляет установленный мод на месте.",
            "Проверить план");
        boxes.Clear();
        states.Clear();
        var actions=Row();
        if(remove) actions.Children.Add(ActionButton("Удалить весь загрузчик",()=>Choose("uninstall")));
        else foreach(var name in new[]{"Минимум","Рекомендуемые","Все совместимые","Свой набор"})
        {
            actions.Children.Add(ActionButton(name,()=>{
                if(name=="Свой набор")
                {
                    ids.Clear();
                    ids.UnionWith(manual);
                }
                else
                {
                    ids.Clear();
                    foreach(var (key,box) in boxes)
                        if(box.IsEnabled&&(name=="Все совместимые"||name=="Рекомендуемые"&&
                            key is "Countries" or "CountryEras" or "AutoAddons"))ids.Add(key);
                }
                UpdateTotals();return Task.CompletedTask;
            }));
        }
        Tools.Children.Add(actions);
        int index=-1;
        foreach(var n in items)
        {
            index++;
            var item=n["item"];
            var id=S(item,"id");
            bool core=index<3;
            if(remove&&(core||!B(n,"installed")))continue;
            if(index==0||index==3)
                Panel.Children.Add(Soft(core?"ОСНОВНЫЕ КОМПОНЕНТЫ":"МОДЫ",12));
            var check=new CheckBox{IsChecked=core||ids.Contains(id),MinWidth=32,Width=32,
                VerticalAlignment=VerticalAlignment.Center,IsEnabled=!core&&
                    (S(n,"status")!="Изменён пользователем"||B(n,"owned")&&(remove||mode=="repair"))};
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(check,id);
            if(!core)boxes.Add(id,check);
            var info=new StackPanel{Spacing=2};
            var label=Row();
            label.Children.Add(Text(id,15,true));label.Children.Add(Soft(S(item,"version")));
            bool alpha=S(item,"channel")=="alpha";
            if(alpha){
                var tag=Text("Альфа",12,true);
                void ColorTag()=>tag.Foreground=Ink(Root.ActualTheme==ElementTheme.Light?"794300":"FFD28C");
                ColorTag();retint.Add(ColorTag);
                label.Children.Add(new Border{Child=tag,CornerRadius=new(5),Padding=new(6,1,6,1),
                    Background=new SolidColorBrush(Windows.UI.Color.FromArgb(36,226,154,49))});
            }
            info.Children.Add(label);
            info.Children.Add(Soft(S(item,"title")));
            var right=new StackPanel{Spacing=2,VerticalAlignment=VerticalAlignment.Center};
            var status=Soft(S(n,"status"),12);
            states[id]=status;
            if(B(n,"installed")&&S(n,"status")=="Актуальная версия")status.Foreground=Success;
            right.Children.Add(status);right.Children.Add(Soft(Size(N(n,"size")),12));
            var grid=new Grid{ColumnSpacing=9};
            var icon=Icon(glyphs[index%glyphs.Length],18);icon.Foreground=Accent;
            retint.Add(()=>{
                icon.Foreground=Accent;
                if(S(n,"status")=="Актуальная версия")status.Foreground=Success;
            });
            foreach(var element in new FrameworkElement[]{Box(check),icon,info,right})
            {
                int col=grid.ColumnDefinitions.Count;
                grid.ColumnDefinitions.Add(new ColumnDefinition{Width=col==2?new(1,GridUnitType.Star):GridLength.Auto});
                Grid.SetColumn(element,col);grid.Children.Add(element);
            }
            var detail=string.Join("\n",item["files"].AsArray().Select(f=>S(f,"key")));
            if(alpha)detail="Альфа-версия. Баланс и механики ещё могут измениться.\n"+detail;
            if(S(n,"current")!="")detail="Установлено "+S(n,"current")+"\n"+detail;
            if(id=="CountryEras")detail+="\nДля дополнительных стран выбирается Countries.";
            if(id=="MarketEvents")detail+="\nИспользует встроенный модуль экономики MTSXLoader.";
            var exp=Details("",detail);
            exp.Header=grid;
            exp.SizeChanged+=(_,e)=>{
                if(exp.IsExpanded&&e.NewSize.Height>e.PreviousSize.Height&&e.PreviousSize.Height>0)
                    exp.StartBringIntoView(new BringIntoViewOptions{AnimationDesired=Animate});
            };
            exp.HorizontalAlignment=HorizontalAlignment.Stretch;
            check.Click+=(_,_)=>{
                if(check.IsChecked==true)ids.Add(id);else ids.Remove(id);
                if(!remove&&id=="Countries"&&!ids.Contains(id))ids.Remove("CountryEras");
                Enter(icon,150);
                UpdateTotals();
                manual.Clear();
                manual.UnionWith(ids);
            };
            int delay=boxes.Count+(core?index:remove?-1:2);
            exp.Loaded+=(_,_)=>Enter(exp,190,y:6,delay:25*delay);
            Panel.Children.Add(exp);
        }
        UpdateTotals();
    }
    void UpdateTotals()
    {
        bool remove=mode=="remove";
        if(!remove&&ids.Contains("CountryEras"))ids.Add("Countries");
        foreach(var (id,check) in boxes)check.IsChecked=ids.Contains(id);
        if(!remove&&states.TryGetValue("CountryEras",out var eras))
        {
            var countries=items.First(n=>S(n["item"],"id")=="Countries");
            var item=items.First(n=>S(n["item"],"id")=="CountryEras");
            eras.Text=!B(countries,"installed")&&!ids.Contains("Countries")?
                "Требуется зависимость":S(item,"status");
        }
        var selected=items.Where((n,i)=>i<3?!remove:ids.Contains(S(n["item"],"id"))).ToList();
        var changed=selected.Where(n=>S(n,"status")!="Актуальная версия").ToList();
        Roll(Numbers,$"Выбрано {selected.Count} из {(remove?boxes.Count:items.Count)}"+
            (remove?"":$"    •    Загрузка {Size(changed.Sum(n=>N(n,"download")))}"+
            $"    •    Файлы {Size(changed.Sum(n=>N(n,"size")))}"));
        if(Numbers.Children.Count>1)Numbers.Children.RemoveAt(1);
        if(!remove&&ids.Contains("CountryEras"))
            Numbers.Children.Add(Soft("CountryEras использует Countries для дополнительных стран."));
        Next.IsEnabled=!remove||ids.Count>0;
    }
}

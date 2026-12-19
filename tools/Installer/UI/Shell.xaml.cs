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
    int page;
    bool busy, closing, ready;
    string mode = "install", token, root;
    JsonNode game;
    JsonArray items;
    StreamWriter input;
    readonly List<string> journal = new();
    readonly HashSet<string> ids = new();
    static string S(JsonNode n, string key) => n?[key]?.ToString() ?? "";
    static bool B(JsonNode n, string key) => n?[key]?.GetValue<bool>() == true;
    static long N(JsonNode n, string key) => n?[key]?.GetValue<long>() ?? 0;
    static string Size(long n) => n >= 1048576 ? $"{n / 1048576d:N1} МБ" : $"{n / 1024d:N0} КБ";
    static string[] titles = ["Обнаружение игры", "Компоненты", "Установка", "Завершение"];
    public Shell()
    {
        InitializeComponent();
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(TitleBar);
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        var scale = GetDpiForWindow(hwnd) / 96d;
        var area = Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(AppWindow.Id,
            Microsoft.UI.Windowing.DisplayAreaFallback.Primary).WorkArea;
        AppWindow.Resize(new(Math.Min(area.Width,(int)(980*scale)), Math.Min(area.Height,(int)(712*scale))));
        AppWindow.Move(new(area.X+(area.Width-AppWindow.Size.Width)/2,area.Y+(area.Height-AppWindow.Size.Height)/2));
        if (AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter)
        {
            presenter.PreferredMinimumWidth = (int)(760*scale);
            presenter.PreferredMinimumHeight = (int)(530*scale);
        }
        AppWindow.Closing += (_, e) => {
            if (!busy) return;
            e.Cancel = true;
            closing = true;
            Cancel();
        };
        Root.SizeChanged += (_,_) => {
            Body.ColumnDefinitions[0].Width = new(Root.ActualWidth<900 ? 78 : 230);
            if (ready) Rail();
        };
        Root.Loaded += async (_,_) => {
            if (ready) return;
            ready = true;
            Startup();
            await Safe(async () => {
                await Search("find");
#if AUDIT
                await Audit();
#endif
            });
        };
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern uint GetDpiForWindow(IntPtr window);
    async void SwitchTheme(object sender, SelectionChangedEventArgs args)
    {
        var theme = ((ComboBox)sender).SelectedIndex switch {
            0 => ElementTheme.Dark, 1 => ElementTheme.Light, _ => ElementTheme.Default };
        if(ready)await Blend(theme);
        else Root.RequestedTheme=theme;
    }
    async Task Safe(Func<Task> action)
    {
        if (busy) return;
        busy = true;
        Back.Content = "Отменить";
        Back.IsEnabled = true;
        Next.IsEnabled = false;
        Error.IsOpen = false;
        try { await action(); }
        catch (Exception ex)
        {
#if AUDIT
            if(Environment.GetEnvironmentVariable("MTSX_CAPTURE") is string dir)
                File.WriteAllText(Path.Combine(dir,"error.txt"),ex.ToString());
#endif
            Error.Message = ex.Message;
            Error.IsOpen = true;
            Shake();
            Next.IsEnabled = false;
            if (page == 0) { Tools.Children.Clear(); Panel.Children.Clear(); SearchTools(); }
            if (page == 2) Next.Content = "Применить";
        }
        finally
        {
            busy = false;
            Back.Content = page == 0 || page == 3 ? "Закрыть" : "Назад";
            Back.IsEnabled = true;
            if (closing) Close();
        }
    }
    async Task<JsonNode> Call(string cmd, string path = null)
    {
        JsonArray chosen = new();
        foreach(var id in ids)chosen.Add((JsonNode)JsonValue.Create(id));
        var request = new JsonObject {["cmd"]=cmd,["root"]=path??root??"",["mode"]=mode,
            ["ids"]=chosen,["token"]=token??""};
        var psi = new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory,"mtsx-core.exe")) {
            WorkingDirectory = AppContext.BaseDirectory, CreateNoWindow = true, UseShellExecute = false,
            RedirectStandardInput = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8,
            StandardInputEncoding = new UTF8Encoding(false) };
        using var proc = new Process { StartInfo = psi };
        await Task.Run(() => proc.Start());
        input = proc.StandardInput;
        try {
            await proc.StandardInput.WriteLineAsync(request.ToJsonString());
            if (closing) Cancel();
            try { return await Read(proc.StandardOutput); }
            catch(UnauthorizedAccessException) when(cmd=="apply" && !closing)
            {
                await proc.WaitForExitAsync();
                return await Elevated(psi.FileName,request.ToJsonString());
            }
        } finally { input = null; }
    }
    void Cancel()
    {
        try { input?.WriteLine("cancel"); } catch (IOException) {}
        Back.IsEnabled = false;
    }
    async void Previous(object sender, RoutedEventArgs e)
    {
        if (busy) { Cancel(); return; }
        if (page is 0 or 3) { Close(); return; }
        await Safe(async () => {
            if (page == 2 && mode is not ("recover" or "undo" or "uninstall")) Components();
            else await Search("inspect",root);
        });
    }
    async void Forward(object sender, RoutedEventArgs e)
    {
        await Safe(async () => {
            switch(page)
            {
                case 0: await Choose("install"); break;
                case 1: await Preview(); break;
                case 2: await Apply(); break;
                case 3: await Launcher.LaunchUriAsync(new Uri("steam://rungameid/1342330")); Next.IsEnabled=true; break;
            }
        });
    }
}

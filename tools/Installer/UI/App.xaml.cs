using Microsoft.UI.Xaml;
namespace Mtsx;
public partial class App : Application
{
    Window window;
    public App()
    {
        UnhandledException += (_,e)=> Log(e.Exception);
        InitializeComponent();
    }
    static void Log(Exception e) => File.WriteAllText(
        Path.Combine(Path.GetTempPath(),"MTSX-Installer-error.log"),e.ToString());
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        try { window = new Shell(); window.Activate(); }
        catch(Exception ex){ Log(ex); Exit(); }
    }
}

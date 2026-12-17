using System;
using System.IO;
using System.Text;
using System.Diagnostics;


namespace Mgs.Host;

internal sealed class Journal
{
    readonly Action<string> forward;
    readonly Stopwatch clock = Stopwatch.StartNew();
    string path;
    int lines;

    public Journal(string folder, Action<string> logger)
    {
        forward = logger;
        try
        {
            string root = Path.Combine(folder, "MgsDiagnostics");
            Directory.CreateDirectory(root);
            path = Path.Combine(root, "session.log");
            if (File.Exists(path)) File.Copy(path, Path.Combine(root, "previous.log"), true);
            File.WriteAllText(path, "", Encoding.UTF8);
        }
        catch (Exception ex) { path = null; forward("LOG_DISABLED " + ex.GetType().Name); }
    }

    public void Write(string text)
    {
        if (++lines > 4000) return;
        if (lines == 4000) text = "LOG_LIMIT reached";
        text = text.Replace('\n', ' ').Replace('\r', ' ');
        if (text.Length > 1000) text = text.Substring(0, 1000);
        forward(text);
        if (path == null) return;
        try
        {
            File.AppendAllText(path, $"{DateTime.UtcNow:O} {clock.ElapsedMilliseconds} {text}\n");
        }
        catch (IOException) { path = null; }
        catch (UnauthorizedAccessException) { path = null; }
    }
}

using System.Security.Cryptography;

internal static class NativeFiles
{
    internal static string Source(string input)
    {
        const string name = "Assembly-CSharp.dll";
        var file = Path.Combine(input, name);
        var dir = Path.GetFullPath(Path.Combine(input, "..", "..", "MgsNative"));
        if (!File.Exists(Path.Combine(dir, "installed.json"))) return file;
        var backup = Path.Combine(dir, "original.bin");
        using var stream = File.OpenRead(backup);
        using var manifest = System.Text.Json.JsonDocument.Parse(
            File.ReadAllText(Path.Combine(dir, "installed.json")));
        if (Convert.ToHexString(SHA256.HashData(stream)) !=
            manifest.RootElement.GetProperty("Original").GetString())
            throw new InvalidDataException("Unexpected original game assembly");
        if (File.ReadAllText(Path.Combine(dir, "patched.sha256")).Trim() !=
            Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file))))
            throw new InvalidDataException("Game changed since native loader installation");
        return backup;
    }
}

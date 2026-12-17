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
        if (Convert.ToHexString(SHA256.HashData(stream)) !=
            "6E7245D178C4C3213B45E627E89BD4A2051A172357BB439EDC2680892D5CFD8C")
            throw new InvalidDataException("Unexpected original game assembly");
        if (File.ReadAllText(Path.Combine(dir, "patched.sha256")).Trim() !=
            Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file))))
            throw new InvalidDataException("Game changed since native loader installation");
        return backup;
    }
}

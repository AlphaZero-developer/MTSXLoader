using System;
using System.IO;
using System.Text;

internal static partial class Program
{
    static void CheckHelper(string catalog)
    {
        const string id = "MTSXUpdater";
        try
        {
            var current = Installed(Local(Release.Asset(id)));
            var next = Release.Check(catalog, id, current);
            if (next == null) { Log(id + " current " + current); return; }
            var bytes = next.Download();
            if (Disabled()) return;
            Verify();
            StageHelper(State, next, bytes);
            Log(id + " verified " + next.Version + ". Ready for next startup.");
        }
        catch (Exception ex) { Log(id + " skipped " + ex.Message); }
    }

    // One atomic package. The loader independently authenticates it before installation.
    internal static void StageHelper(string directory, Release next, byte[] bytes)
    {
        if (next.Id != "MTSXUpdater" || Release.Hash(bytes) != next.Digest)
            throw new InvalidDataException("Incorrect updater payload");
        var target = Path.Combine(directory, "MTSXUpdater.pending");
        var temp = Path.Combine(directory, Guid.NewGuid().ToString("N"));
        using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write))
        using (var writer = new BinaryWriter(stream, Encoding.ASCII))
        {
            writer.Write(next.SignedLine.Length);
            writer.Write(Encoding.ASCII.GetBytes(next.SignedLine));
            writer.Write(bytes);
            stream.Flush(true);
        }
        try
        {
            if (!File.Exists(target)) File.Move(temp, target);
            else
            {
                if ((File.GetAttributes(target) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Unexpected updater link");
                File.Replace(temp, target, null);
            }
        }
        finally { File.Delete(temp); }
    }
}

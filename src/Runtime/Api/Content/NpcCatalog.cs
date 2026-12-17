using System;
using Mgs.Content;
using Mgs.ModApi.AI;

namespace Mgs.ModApi;

public interface INpcCatalog
{
    bool TryAddGame(string title, int genre);
}

public sealed partial class Context
{
    public INpcCatalog Catalog => Company as INpcCatalog;

    public bool GenerateNpcGame(ITextModel model, int genre, string prompt,
        Action<bool> completed = null, int timeoutMs = 30000)
    {
        if (model == null || string.IsNullOrWhiteSpace(prompt))
            throw new ArgumentException("Model and prompt required");
        var catalog = Catalog;
        if (catalog == null || genre < 0 || genre > 65535) return false;
        return Background(token => model.CompleteAsync(prompt, token), answer =>
        {
            bool added = catalog.TryAddGame(answer?.Trim(), genre);
            completed?.Invoke(added);
        }, timeoutMs);
    }
}

public sealed partial class Runtime
{
    public static bool InsertGame(ref string[] games, ref bool[] used, int genreCount,
        string title, int genre)
    {
        if (!ContentPack.ValidName(title) || genre < 0 || genre >= genreCount || games == null
            || used == null || (used.Length != 0 && used.Length != games.Length)) return false;
        foreach (var line in games)
        {
            if (line == null) continue;
            int end = line.IndexOf('<');
            if (end < 0) end = line.Length;
            while (end > 0 && char.IsWhiteSpace(line[end - 1])) end--;
            int start = 0;
            while (start < end && char.IsWhiteSpace(line[start])) start++;
            if (end - start == title.Length && string.Compare(line, start, title, 0,
                title.Length, StringComparison.OrdinalIgnoreCase) == 0) return false;
        }
        var names = new string[games.Length + 1];
        var flags = new bool[names.Length];
        names[0] = $"{title} <{genre}>";
        games.CopyTo(names, 1);
        used.CopyTo(flags, 1);
        games = names;
        used = flags;
        return true;
    }
}

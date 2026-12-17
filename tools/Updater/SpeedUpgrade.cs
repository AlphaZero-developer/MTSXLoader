using System.Collections.Generic;
using System.IO;

internal static partial class Program
{
    // Only the distributed standalone binaries can join the managed manifest.
    static void AdoptSpeed(Dictionary<string,object> files, string path)
    {
        var hash = Hash(Game(path));
        if (hash != "0675A10281EFA83D2DF6A7F1BEC60958F6C6041573271FC3E534A6F96774763A" &&
            hash != "9224A67230580FBC7C93FE36CA8A10AE676D912C24F7D7D79722A7432E30BE28")
            throw new InvalidDataException("Unrecognized BetterSpeed installation");
        files[path] = hash;
    }
}

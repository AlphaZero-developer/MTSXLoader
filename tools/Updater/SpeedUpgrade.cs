using System.Collections.Generic;
using System.IO;

internal static partial class Program
{
    // Only the distributed standalone binaries can join the managed manifest.
    static void AdoptStandalone(string id, Dictionary<string,object> files, string path)
    {
        if (id != "BetterSpeed" && id != "Currencies" &&
            id != "PerkFilter" && id != "EnginePort" && id != "LiveMarket") return;
        var hash = Hash(Game(path));
        if (id == "LiveMarket")
        {
            if (hash != "9300C7A1056720EB1EDA918725BFB9924D15856779173FDE4DFBFCCA4174F599")
                throw new InvalidDataException("Unrecognized LiveMarket installation");
        }
        else if (id == "PerkFilter" || id == "EnginePort")
        {
            string original = id == "PerkFilter"
                ? "68E764E2DBE9106DF8EC45099AE3591F3B9CF707D5AED10C58B52F447BFA6C61"
                : "64648E1030F307D1CA2B519F4E83F4C9BB4D440C906951894B90B9243D9F80DA";
            if (hash != original) throw new InvalidDataException("Unrecognized " + id);
        }
        else if (id == "Currencies")
        {
            if (hash != "3306F656781AE4CC22E3D88A64A30F62F4CD51C43061BC025742DD59BB059E02" &&
                hash != "A296BB18F97C584A0F69B4129E51BA1752D4DEE7DF854D00B4484D5AB6AFBFB6" &&
                hash != "17DF8A144393B62E6A7B5DC4BFE7FFECEA1D1AF3C46D8C2DB5C2F1525ED4A49A")
                throw new InvalidDataException("Unrecognized Currencies installation");
        }
        else if (hash != "0675A10281EFA83D2DF6A7F1BEC60958F6C6041573271FC3E534A6F96774763A" &&
            hash != "9224A67230580FBC7C93FE36CA8A10AE676D912C24F7D7D79722A7432E30BE28")
            throw new InvalidDataException("Unrecognized BetterSpeed installation");
        files[path] = hash;
    }
}

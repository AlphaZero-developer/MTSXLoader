using System.Security.Cryptography;
using Mtsx.Updates;

internal static class Program
{
    static int Main(string[] args)
    {
        try
        {
            if (args[0] == "catalog")
            {
                using var rsa = new RSACryptoServiceProvider();
                rsa.FromXmlString(File.ReadAllText("key.xml"));
                if (!rsa.VerifyData(File.ReadAllBytes("catalog.json"), CryptoConfig.MapNameToOID("SHA256"),
                    File.ReadAllBytes("catalog.sig"))) return 2;
                return 0;
            }
            if (args[0] == "updates")
            {
                string text = Console.In.ReadToEnd();
                foreach (string id in args.Skip(1))
                {
                    if (Release.Check(text, id, new Version(0,0,0)) is Release release)
                        Console.WriteLine(release.SignedLine);
                }
                return 0;
            }
            if (args[0] != "patch") return 2;
            var stage = args[2];
            string runtime = Path.Combine(stage, "base");
            PatchBuilder.Write(new[] { AppContext.BaseDirectory, runtime, "play", "agents", "world" },
                args[1], true);
            string market = Path.Combine(stage, "market.bin");
            Hooks.Market(new[] { Path.Combine(runtime, "Assembly-CSharp.dll"), market });
            Hooks.Economy(new[] { market, Path.Combine(runtime, "Mgs.Player.dll"),
                Path.Combine(stage, "patched.bin") });
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }
    }
}

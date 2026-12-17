using System.IO;
using Mgs.ModApi;

namespace Mgs.Host;

internal sealed partial class PlayerProbe
{
    gameScript advised;
    publisherScript producer;

    void BeginAdvice(TestGenerator model)
    {
        var mods = Plugin.Mods;
        var folder = Directory.CreateDirectory(Path.Combine(Plugin.Root, "advice")).FullName;
        File.Copy(Path.Combine(Plugin.Root, "training", "original", "Slate.mgs.xml"),
            Path.Combine(folder, "Slate.mgs.xml"));
        mods.LoadFolder(folder);
        var main = testObject.GetComponent<mainScript>();
        producer = testObject.AddComponent<publisherScript>();
        producer.mS_ = main;
        producer.myID = 87;
        producer.ownerID = -1;
        producer.developer = true;
        producer.stars = 5;
        producer.developmentSpeed = 2;
        producer.menuDevGame_ = testObject.AddComponent<Menu_DevGame>();
        producer.menuDevGame_.costs_gameSize = new[] { 0, 10000, 50000, 200000, 800000, 2400000 };
        producer.menuDevGame_.maxFeatures_gameSize = new int[6];
        advised = testObject.AddComponent<gameScript>();
        advised.mS_ = main;
        advised.maingenre = 3;
        advised.typ_standard = true;
        advised.developerID = advised.ownerID = producer.myID;
        mods.SetProductionModel("examples.slate", model);
        int before = mods.Pending;
        EvaluateAdvice();
        Check(advised.gameSize == 5 && advised.costs_marketing == 90000 && mods.Pending == before + 1,
            "production local while HTTP pending");
    }

    void EvaluateAdvice(int difficulty = 0)
    {
        var main = advised.mS_;
        int year = main.year, level = main.difficulty;
        var state = UnityEngine.Random.state;
        try
        {
            main.year = 2024;
            main.difficulty = difficulty;
            advised.gameSize = 0;
            advised.hype = 3;
            advised.costs_marketing = 22500;
            typeof(publisherScript).GetMethod("SetGameSize", Flags).Invoke(producer, new object[] { advised });
        }
        finally
        {
            main.year = year;
            main.difficulty = level;
            UnityEngine.Random.state = state;
        }
    }

    void VerifyAdvice()
    {
        var mods = Plugin.Mods;
        Check(advised.gameSize == 5, "production HTTP leaves previous game untouched");
        EvaluateAdvice();
        Check(advised.gameSize == 2 && advised.hype == 2 && advised.costs_marketing == 15000,
            "production HTTP advice in native game size");
        advised.handy = true;
        EvaluateAdvice();
        Check(advised.gameSize == 4 && advised.costs_marketing == 45000, "production mobile HTTP advice");
        advised.handy = false;
        EvaluateAdvice(1);
        Check(advised.gameSize == 4 && mods.Pending == 0, "production ignores stale HTTP costs");
        mods.SetProductionModel("examples.slate", null);
        EvaluateAdvice();
        Check(advised.gameSize == 5 && mods.Pending == 0, "production local after disconnect");
    }
}

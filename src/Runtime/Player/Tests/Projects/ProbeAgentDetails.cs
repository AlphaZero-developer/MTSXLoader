using System.Linq;

namespace Mgs.Host;

internal sealed partial class PlayerProbe
{
    void TestAgentDetails(mainScript main, publisherScript npc, gameScript g)
    {
        void Call(string method) => typeof(publisherScript).GetMethod(method, Flags).Invoke(npc, new object[] { g });
        bool high = npc.myID == 4;
        var go = main.gameObject;
        var original = main.arrayEnginesScripts;
        var focus = main.genres_.genres_FOCUS;
        try
        {
            g.gameLanguage = new bool[10];
            g.gameLicence = -1;
            npc.licences_ = go.AddComponent<licences>();
            npc.licences_.licence_QUALITY = new[] { 10f, 85f, 40f };
            Call("SetLicence");
            Call("SetLanguages");
            int languages = g.gameLanguage.Count(x => x);
            Check(g.gameLicence == (high ? 1 : -1) && g.gameLanguage[0] &&
                g.costs_entwicklung == (languages - 1) * 5000 && (high ? languages >= 8 : languages <= 6),
                $"agent licence={g.gameLicence} languages={languages}");
            g.Designschwerpunkt = new int[8];
            g.Designausrichtung = new int[3];
            main.genres_.genres_FOCUS = new int[4,8];
            main.genres_.genres_FOCUS[g.maingenre,0] = 10;
            Call("SetDesignSlider");
            Check(g.Designschwerpunkt.Sum() == 40 && g.Designschwerpunkt.Max() <= 10 &&
                g.Designausrichtung.All(x => x >= 0 && x <= 10), "agent design point budget");
            g.gameplayStudio = new bool[5];
            g.grafikStudio = new bool[5];
            g.soundStudio = new bool[5];
            g.motionCaptureStudio = new bool[5];
            Call("SetStudioAufwertungen");
            Check(g.gameplayStudio.Any(x => x), "agent studio upgrades");
            var e = npc.eF_ = go.AddComponent<engineFeatures>();
            e.engineFeatures_TYP = new[] { 0,1,2,3,0 };
            e.engineFeatures_TECH = new[] { 1,1,1,1,2 };
            e.engineFeatures_RES_POINTS = new[] { 1,1,1,1,10 };
            e.engineFeatures_LEVEL = new int[5];
            e.engineFeatures_DEV_COSTS = new[] { 100,100,100,100,200 };
            engineScript Engine(int id)
            {
                var engine = go.AddComponent<engineScript>();
                engine.myID = id;
                engine.ownerID = npc.myID;
                engine.features = new[] { true,true,true,true,id == 1 };
                engine.isUnlocked = engine.sellEngine = true;
                typeof(engineScript).GetField("eF_", Flags).SetValue(engine, e);
                return engine;
            }
            main.arrayEnginesScripts = new[] { Engine(0), Engine(1) };
            g.engineFeature_DevDone = new bool[4];
            g.gameEngineFeature = new int[4];
            long before = g.costs_entwicklung;
            int type = g.gameTyp;
            g.gameTyp = 0;
            Call("FindEngineForGameNew");
            Check(g.engineS_ && g.costs_entwicklung >= before + 400,
                $"agent native engine={g.engineID} costs={g.costs_entwicklung - before}");
            var f = npc.gF_;
            f.gameplayFeatures_LEVEL = new int[4];
            f.gameplayFeatures_UNLOCK = new[] { true, true, true, true };
            f.gameplayFeatures_DEV_COSTS = new[] { 100,100,100,100 };
            f.gameplayFeatures_NEED_GAMEPLAY_FEATURE = new[] { -1,-1,-1,-1 };
            f.gameplayFeatures_LOCKPLATFORM = new bool[4,5];
            f.gameplayFeatures_INTERNET = new bool[4];
            f.gameplayFeatures_GOOD = new bool[4,4];
            f.gameplayFeatures_BAD = new bool[4,4];
            f.gameplayFeatures_GAMEPLAY = new int[4];
            f.gameplayFeatures_TECHNIK = new int[4];
            f.gameplayFeatures_SOUND = new int[4];
            f.gameplayFeatures_GRAPHIC = new int[4];
            npc.menuDevGame_.costs_gameTyp = new int[3];
            g.gamePlatform = new[] { -1,-1,-1,-1 };
            Call("SetGameplayFeatures");
            int count = g.gameGameplayFeatures.Count(x => x);
            Check(count > 0 && count <= npc.menuDevGame_.maxFeatures_gameSize[g.gameSize],
                $"agent native gameplay features={count}");
            g.gameTyp = type;
            f.gameplayFeatures_UNLOCK = new bool[24];
            f.gameplayFeatures_UNLOCK[23] = true;
        }
        finally
        {
            main.arrayEnginesScripts = original;
            main.genres_.genres_FOCUS = focus;
        }
    }
}

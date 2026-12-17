using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace Mgs.Host;

internal sealed partial class AddonQueue
{
    Component processed;
    bool publishing;
    bool preferSelf;
    bool self;

    T Screen<T>(string field = "gS_") where T : Component
    {
        var screen = Object.FindObjectOfType<T>();
        if (!screen || screen == processed) return null;
        var info = typeof(T).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (info == null || (gameScript)info.GetValue(screen) != last) return null;
        processed = screen;
        return screen;
    }

    bool Publish()
    {
        if (!last.isOnMarket)
        {
            var dialog = Screen<Menu_DevGame_Complete>();
            if (dialog)
            {
                var own = dialog.uiObjects[11].GetComponent<Button>();
                self = original.publisherID == main.myID ||
                    (preferSelf && own && own.isActiveAndEnabled && own.IsInteractable());
                var button = dialog.uiObjects[self ? 11 : 22].GetComponent<Button>();
                if (!button || !button.isActiveAndEnabled || !button.IsInteractable()) return true;
                publishing = true;
                Debug.Log("ADDON publishing " + started + "/" + total);
                if (self)
                {
                    Debug.Log("ADDON self-publish");
                    dialog.BUTTON_SelfPublish();
                }
                else dialog.BUTTON_AddonPublisher();
                return true;
            }
        }
        if (!publishing) return false;
        if (!last.isOnMarket)
        {
            if (!self) return true;
            var pack = Screen<Menu_Packung>();
            if (pack) { pack.BUTTON_OK(); return true; }
            var date = Screen<Menu_ReleaseDate>();
            if (date) { date.BUTTON_Ok(); return true; }
            return true;
        }
        var xp = Screen<Menu_Dev_XP>();
        if (xp) { xp.BUTTON_Close(); return true; }
        var analysis = Screen<Menu_Dev_MarketAnalyse>();
        if (analysis) { analysis.BUTTON_Close(); return true; }
        var rating = Screen<Menu_Dev_USK>();
        if (rating) { rating.BUTTON_Close(); return true; }
        var review = Screen<Menu_Review>("game_");
        if (review)
        {
            review.BUTTON_Close();
            if (review && review.gameObject.activeInHierarchy)
            {
                processed = null;
                return true;
            }
            Debug.Log("ADDON released " + started + "/" + total);
        }
        publishing = false;
        processed = null;
        return false;
    }
}

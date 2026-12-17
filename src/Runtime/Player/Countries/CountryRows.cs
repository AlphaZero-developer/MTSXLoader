using UnityEngine;
using UnityEngine.UI;

namespace Mgs.Host;

[DefaultExecutionOrder(1200)]
internal sealed class CountryRows : MonoBehaviour
{
    internal int[] Ids;
    Dropdown box;
    mainScript main;
    int pending = -1;
    publisherScript selectedAt;

    internal void Bind(Dropdown owner, mainScript script)
    {
        if (box) box.onValueChanged.RemoveListener(Remember);
        main = script;
        box = owner;
        pending = -1;
        selectedAt = null;
        box.onValueChanged.AddListener(Remember);
    }

    void Remember(int index)
    {
        // Only explicit dropdown changes. CountryEras resorts with SetValueWithoutNotify.
        pending = index >= 0 && index < Ids.Length ? Ids[index] : -1;
        selectedAt = main.myPubS_;
    }

    // CountryEras may replace dropdown images with rectangular banners after a year change.
    // Use the game badge for that ID, including any historical variant, after the re-sort.
    void SyncBadges()
    {
        var flags = main.guiMain_.flagSprites;
        var options = box.options;
        if (flags == null || Ids.Length != options.Count) return;
        for (int i = 0; i < options.Count; i++)
        {
            var item = options[i];
            int id = Ids[i];
            if ((uint)id >= flags.Length || ReferenceEquals(item.image, flags[id])) continue;
            if (!flags[id]) continue;
            item.image = flags[id];
            if (i == box.value) box.captionImage.sprite = item.image;
        }
    }

    void LateUpdate()
    {
        if (box && main && main.guiMain_) SyncBadges();
        if (pending < 0 || !main || !main.mpLobbyOpen || !box || !box.IsInteractable()) return;
        if (box.value >= Ids.Length || Ids[box.value] != pending)
        {
            pending = -1;
            return;
        }
        // AddPlayerNew creates the host publisher and sets its country to 0.
        // Wait for that publisher, then commit the user's choice once via the game API.
        int current = main.GetCountryID();
        var local = main.myPubS_;
        if (!local || local.myID != main.myID || !local.isPlayer) return;
        int id = pending;
        pending = -1;
        if (current != id && (current == 0 || local != selectedAt)) main.SetCountryID(id);
        selectedAt = null;
    }

    void OnDestroy()
    {
        if (box) box.onValueChanged.RemoveListener(Remember);
    }
}

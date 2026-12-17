using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CountryEras;

internal sealed class GermanLocation : IDisposable
{
    Transform east;
    Dictionary<int, Transform> soloRows;

    internal bool Refresh(Menu_Firmenstandort menu, Transform template, string name, Sprite flag)
    {
        if (name == null)
        {
            if (!east) return false;
            Dispose();
            return true;
        }
        bool created = !east;
        if (created)
        {
            east = Object.Instantiate(template, template.parent, false);
            var button = east.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() => menu.BUTTON_Country(DividedGermany.East));
            // Countries 1.1 uses this index to filter the list on every keystroke.
            var solo = menu.GetComponent("SoloCountries");
            soloRows = solo?.GetType().GetField("rows", BindingFlags.Instance |
                BindingFlags.NonPublic)?.GetValue(solo) as Dictionary<int, Transform>;
            soloRows?.Add(DividedGermany.East, east);
        }
        bool changed = created || east.name != name;
        east.name = name;
        east.GetChild(3).GetComponent<Text>().text = name;
        east.GetChild(2).GetComponent<Image>().sprite = flag;
        return changed;
    }

    // SoloCountries sorts its own rows on open and can leave the extra one at the end.
    internal void SortIfLast(mainScript main)
    {
        if (east && east.GetSiblingIndex() == east.parent.childCount - 1)
            main.SortChildrenByName(east.parent.gameObject);
    }

    public void Dispose()
    {
        if (soloRows != null && soloRows.TryGetValue(DividedGermany.East, out var item) &&
            item == east) soloRows.Remove(DividedGermany.East);
        if (!east) return;
        east.gameObject.SetActive(false);
        east.SetParent(null, false);
        Object.Destroy(east.gameObject);
        east = null;
    }
}

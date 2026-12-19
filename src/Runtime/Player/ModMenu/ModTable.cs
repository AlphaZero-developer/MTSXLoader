using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Mgs.Host;

internal sealed partial class ModWindow
{
    ScrollRect scroll;
    int column;
    bool reverse;
    const int RowHeight = 44;
    const int VisibleRows = 9;
    static readonly int[] Widths = { 206, 112, 124, 160, 138, 156 };

    void Sort(int index)
    {
        reverse = column == index && !reverse;
        column = index;
        scroll = null;
        Draw();
    }

    string UpdateStatus(MenuMod mod)
    {
        if (check != null) return T("Проверка...", "Checking...");
        if (!compared) return T("Не проверено", "Unchecked");
        if (!published.TryGetValue(mod.Key, out var latest)) return T("Нет данных", "Unknown");
        if (latest > mod.Version) return T("Есть обновление", "Update available");
        return latest == mod.Version ? T("Актуально", "Up to date") : T("Новее каталога", "Newer");
    }

    string State(MenuMod mod) => mod.Blocked ? T("Блокировка", "Blocked") :
        mod.Disabled ? T("Отключён", "Disabled") : T("Включён", "Enabled");

    IComparable Value(MenuMod mod) => column switch
    {
        1 => mod.Version,
        2 => published.TryGetValue(mod.Key, out var v) ? v : null,
        3 => UpdateStatus(mod),
        4 => State(mod),
        _ => mod.Name
    };

    void DrawTable()
    {
        var titles = new[] { T("Название", "Name"), T("Версия", "Version"),
            T("В каталоге", "Catalog"), T("Обновление", "Update"),
            T("При запуске", "On startup"), T("Действие", "Action") };
        int edge = -448;
        for (int i = 0; i < titles.Length; i++)
        {
            int index = i;
            int x = edge + Widths[i] / 2;
            if (i == titles.Length - 1) Label(titles[i], x, 220, Widths[i]);
            else
            {
                string arrow = i == column ? reverse ? "  ▼" : "  ▲" : "";
                Action(titles[i] + arrow, x, 220, Widths[i] - 6, () => Sort(index))
                    .name = "Sort" + i;
            }
            edge += Widths[i];
        }

        float offset = scroll ? scroll.content.anchoredPosition.y : 0;
        var source = main.parent.Find("DropdownLanguage/Template").GetComponent<ScrollRect>();
        scroll = Object.Instantiate(source, window, false);
        scroll.name = "Table";
        Place((RectTransform)scroll.transform, 0, 0, 896, VisibleRows * RowHeight);
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = RowHeight;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        scroll.verticalScrollbar.gameObject.SetActive(mods.Count > VisibleRows);
        scroll.viewport.offsetMax = new Vector2(mods.Count > VisibleRows ? -20 : 0, 0);
        var content = scroll.content;
        content.Find("Item").gameObject.SetActive(false);
        content.pivot = Vector2.up;
        content.anchorMin = Vector2.up;
        content.anchorMax = Vector2.one;
        content.sizeDelta = new Vector2(0, Math.Max(VisibleRows, mods.Count) * RowHeight);
        content.anchoredPosition = new Vector2(0, offset);

        int row = 0;
        var sorted = reverse ? mods.OrderByDescending(Value) : mods.OrderBy(Value);
        foreach (var mod in sorted) AddRow(content, mod, row++);
        scroll.gameObject.SetActive(true);
        if (mods.Count == 0) Label(T("Моды не найдены", "No mods found"), 0, 0, 500);
    }

    void AddRow(RectTransform parent, MenuMod mod, int index)
    {
        var obj = new GameObject("Row" + index, typeof(RectTransform), typeof(Image));
        obj.layer = window.gameObject.layer;
        var row = (RectTransform)obj.transform;
        row.SetParent(parent, false);
        row.anchorMin = Vector2.up;
        row.anchorMax = Vector2.one;
        row.pivot = Vector2.up;
        row.sizeDelta = new Vector2(0, RowHeight);
        row.anchoredPosition = new Vector2(0, -index * RowHeight);
        var tint = template.GetComponentInChildren<Text>(true).color;
        tint.a = index % 2 == 0 ? .035f : .115f;
        obj.GetComponent<Image>().color = tint;
        bool disabled = mod.Disabled;
        string latest = published.TryGetValue(mod.Key, out var v) ? v.ToString() : "-";
        string[] values = { mod.Name, mod.Version?.ToString() ?? "-", latest,
            UpdateStatus(mod), State(mod) };
        int edge = 0;
        for (int i = 0; i < values.Length; i++)
        {
            var cell = Label(values[i], edge + Widths[i] / 2, 0, Widths[i] - 20, i == 0, row);
            cell.rectTransform.anchorMin = cell.rectTransform.anchorMax = new Vector2(0, .5f);
            edge += Widths[i];
        }
        var toggle = MakeButton(row, disabled ? T("Включить", "Enable") :
            T("Отключить", "Disable"), () => Toggle(mod, disabled));
        var rect = (RectTransform)toggle.transform;
        Place(rect, edge + 68, 0, 122, 30);
        rect.anchorMin = rect.anchorMax = new Vector2(0, .5f);
        toggle.interactable = !mod.Blocked;
        toggle.name = "Toggle_" + mod.Name;
    }
}

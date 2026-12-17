using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

internal static class BadgeChecks
{
    static void Square(Sprite icon, string label)
    {
        if (!icon || icon.rect.width != icon.rect.height)
            throw new Exception("Expected square flag badge: " + label);
    }

    internal static void Solo(Transform root, bool capture)
    {
        var rows = root.Cast<Transform>().ToArray();
        if (capture) CountryPreview.Grid(rows.Take(16).ToArray(), "solo-round");
        foreach (var row in rows) Square(row.GetChild(2).GetComponent<Image>().sprite, row.name);
    }

    internal static void Lobby(Dropdown box, Toggle[] rows, string query)
    {
        if (query == "")
            CountryPreview.Grid(rows.Take(16).Select(r => r.transform).ToArray(), "lobby-round");
        foreach (var option in box.options) Square(option.image, option.text);
        Square(box.captionImage.sprite, "caption");
        foreach (var row in rows)
        {
            var image = row.transform.Find("Mgs.Flag").GetComponent<Image>();
            Square(image.sprite, row.name);
            if (image.rectTransform.rect.size != new Vector2(16, 16))
                throw new Exception("Unexpected lobby flag dimensions");
        }
    }
}

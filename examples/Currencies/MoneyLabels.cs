using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace Currencies;

internal sealed class MoneyLabels : IDisposable
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    readonly FieldInfo textField = typeof(Text).GetField("m_Text", Private);
    readonly IList<ICanvasElement> dirty;
    readonly List<(Text label, string raw, string visible)> pending = new();
    readonly Text balance;
    readonly bool fit;
    readonly int min, max;
    Exchange exchange;

    internal MoneyLabels(Text balance)
    {
        this.balance = balance;
        var registry = CanvasUpdateRegistry.instance;
        dirty = typeof(CanvasUpdateRegistry).GetField("m_GraphicRebuildQueue", Private)
            ?.GetValue(registry) as IList<ICanvasElement>;
        if (dirty == null || textField?.FieldType != typeof(string))
            throw new InvalidOperationException("Unsupported Unity UI text rebuild queue");
        fit = balance.resizeTextForBestFit;
        min = balance.resizeTextMinSize;
        max = balance.resizeTextMaxSize;
        Canvas.preWillRenderCanvases += BeforeRender;
        // The registry subscribes before us. Restore source strings after it builds the meshes.
        Canvas.willRenderCanvases += Restore;
    }

    internal void Apply(Exchange next)
    {
        Restore();
        exchange = next;
        balance.resizeTextMinSize = next.Dollars ? min : 8;
        balance.resizeTextMaxSize = next.Dollars ? max : balance.fontSize;
        balance.resizeTextForBestFit = !next.Dollars || fit;
        Refresh();
    }

    void Refresh()
    {
        balance.SetVerticesDirty();
        foreach (var label in UnityEngine.Object.FindObjectsOfType<Text>())
            if (label.text.IndexOf('$') >= 0) label.SetVerticesDirty();
    }

    static bool IsChat(Text label)
    {
        for (var node = label.transform; node; node = node.parent)
            if (node.name == "PanelMultiplayerChat") return true;
        return false;
    }

    void BeforeRender()
    {
        Restore();
        if (exchange == null || exchange.Dollars) return;
        for (int i = 0; i < dirty.Count; i++)
        {
            if (!(dirty[i] is Text label) || !label || !label.isActiveAndEnabled) continue;
            var raw = label.text;
            bool hud = label == balance;
            if (!hud && (raw.IndexOf('$') < 0 || label.GetComponentInParent<InputField>() ||
                IsChat(label)))
                continue;
            var visible = exchange.Format(raw, hud);
            if (visible == raw) continue;
            pending.Add((label, raw, visible));
            textField.SetValue(label, visible);
        }
    }

    void Restore()
    {
        foreach (var item in pending)
            if (item.label && item.label.text == item.visible)
                textField.SetValue(item.label, item.raw);
        pending.Clear();
    }

    public void Dispose()
    {
        Canvas.preWillRenderCanvases -= BeforeRender;
        Canvas.willRenderCanvases -= Restore;
        Restore();
        if (!balance) return;
        balance.resizeTextForBestFit = fit;
        balance.resizeTextMinSize = min;
        balance.resizeTextMaxSize = max;
        Refresh();
    }
}

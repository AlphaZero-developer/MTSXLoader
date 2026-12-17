using System;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine.UI;

namespace Mgs.Host;

internal sealed partial class AddonTemplate
{
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly FieldInfo[] Fields = typeof(Menu_Dev_AddonDo).GetFields(Flags)
        .Where(f => f.Name.StartsWith("g_", StringComparison.Ordinal) ||
            f.Name is "buttonAdds" or "sprachen" or "gS_" or "rS_").ToArray();
    static readonly MethodInfo Cost = typeof(Menu_Dev_AddonDo).GetMethod("GetDevCosts", Flags);
    readonly object[] data;
    readonly InputField name;
    readonly Dropdown kind;
    readonly float[] priorities = new float[4];
    readonly int mode;
    readonly string title;
    readonly Menu_Dev_AddonDo menu;
    internal readonly roomScript Room;

    internal AddonTemplate(Menu_Dev_AddonDo menu)
    {
        this.menu = menu;
        Room = (roomScript)typeof(Menu_Dev_AddonDo).GetField("rS_", Flags).GetValue(menu);
        data = Fields.Select(f => f.GetValue(menu) is Array a ? a.Clone() : f.GetValue(menu)).ToArray();
        name = menu.uiObjects[12].GetComponent<InputField>();
        kind = menu.uiObjects[63].GetComponent<Dropdown>();
        title = name.text;
        mode = kind.value;
        for (int i = 0; i < 4; i++) priorities[i] = menu.uiObjects[42+i].GetComponent<Slider>().value;
    }

    void Apply(string value)
    {
        for (int i = 0; i < Fields.Length; i++)
            Fields[i].SetValue(menu, data[i] is Array a ? a.Clone() : data[i]);
        name.SetTextWithoutNotify(value);
        kind.SetValueWithoutNotify(mode);
        for (int i = 0; i < 4; i++)
            menu.uiObjects[42+i].GetComponent<Slider>().SetValueWithoutNotify(priorities[i]);
    }

    internal string Title(int number)
    {
        var prefix = Regex.Replace(title.TrimEnd(), @"(?<!\d)1$", "").TrimEnd();
        var suffix = " " + number;
        if (prefix == "") return number.ToString();
        if (name.characterLimit > 0 && prefix.Length + suffix.Length > name.characterLimit)
            prefix = prefix.Substring(0, Math.Max(0, name.characterLimit - suffix.Length));
        return prefix + suffix;
    }

    internal bool TryStart(mainScript main, int number)
    {
        if (kind.options.Count <= mode) menu.InitDropdowns();
        if (kind.options.Count <= mode) return true;
        var previous = new AddonTemplate(menu);
        try
        {
            Apply(Title(number));
            long cost = (long)Cost.Invoke(menu, null);
            if (cost < 0 || cost > int.MaxValue || (!main.sandbox_unlimitedMoney && main.money < cost))
                return false;
            menu.BUTTON_Start();
            return true;
        }
        finally { previous.Apply(previous.title); }
    }
}


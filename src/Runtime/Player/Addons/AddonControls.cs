using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Mgs.Host;

internal sealed class AddonControls : MonoBehaviour
{
    internal Toggle Auto;
    internal InputField Count;
    internal roomScript Room;
    internal Menu_Dev_AddonSelectGame Picker;
    internal mainScript Main;
    internal int Total => int.TryParse(Count.text, out int n) ? Mathf.Clamp(n, 1, 99) : 1;

    static RectTransform Place(GameObject go, float x, float width)
    {
        var r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, .5f);
        r.anchoredPosition = new Vector2(x, 0);
        r.sizeDelta = new Vector2(width, 30);
        return r;
    }

    internal static AddonControls Create(Menu_Dev_AddonSelectGame picker)
    {
        var window = picker.transform.Find("WindowMain");
        var scroll = window.Cast<Transform>().First(t => t.GetComponent<ScrollRect>()) as RectTransform;
        var source = Resources.FindObjectsOfTypeAll<Toggle>().First(t => t.name == "ToggleAutoGehalt");
        var input = window.GetComponentInChildren<InputField>(true);
        var row = new GameObject("Mgs.AutoAddons", typeof(RectTransform), typeof(AddonControls));
        row.layer = window.gameObject.layer;
        row.transform.SetParent(window, false);
        var r = (RectTransform)row.transform;
        r.anchorMin = r.anchorMax = r.pivot = Vector2.zero;
        r.anchoredPosition = new Vector2(14, 17);
        r.sizeDelta = new Vector2(586, 35);
        var c = row.GetComponent<AddonControls>();
        c.Picker = picker;
        var check = new GameObject("Auto", typeof(RectTransform), typeof(Toggle));
        check.transform.SetParent(r, false);
        check.layer = row.layer;
        Place(check, 0, 340);
        c.Auto = check.GetComponent<Toggle>();
        Image Part(Graphic graphic, Transform parent)
        {
            var obj = new GameObject("Image", typeof(RectTransform), typeof(Image));
            obj.layer = row.layer;
            obj.transform.SetParent(parent, false);
            var image = obj.GetComponent<Image>();
            image.sprite = ((Image)graphic).sprite;
            image.color = graphic.color;
            Place(obj, 0, 29).sizeDelta = new Vector2(29,29);
            return image;
        }
        c.Auto.targetGraphic = Part(source.targetGraphic, check.transform);
        c.Auto.graphic = Part(source.graphic, check.transform);
        c.Auto.toggleTransition = Toggle.ToggleTransition.None;
        c.Auto.colors = source.colors;
        c.Auto.isOn = false;
        Text Label(string name, Transform parent, int x, int w)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Text));
            obj.layer = row.layer;
            obj.transform.SetParent(parent, false);
            Place(obj,x,w);
            var label = obj.GetComponent<Text>();
            label.font = input.textComponent.font;
            label.fontSize = 16;
            label.alignment = TextAnchor.MiddleLeft;
            label.color = input.textComponent.color;
            label.text = name;
            return label;
        }
        Label("Автосоздание аддонов", check.transform, 36, 290);
        Label("Всего аддонов", r, 394, 132);
        var field = new GameObject("Total", typeof(RectTransform), typeof(Image));
        field.layer = row.layer;
        field.transform.SetParent(r, false);
        Place(field, 532, 54);
        var background = field.GetComponent<Image>();
        background.sprite = input.image.sprite;
        background.type = input.image.type;
        var count = field.AddComponent<AddonCount>();
        c.Count = count;
        c.Count.targetGraphic = background;
        c.Count.textComponent = Label("", field.transform, 3, 48);
        c.Count.onValueChanged = new InputField.OnChangeEvent();
        c.Count.onEndEdit = new InputField.EndEditEvent();
        c.Count.onSubmit = new InputField.SubmitEvent();
        c.Count.contentType = InputField.ContentType.IntegerNumber;
        c.Count.onValidateInput = (_, _, ch) => ch >= '0' && ch <= '9' ? ch : '\0';
        c.Count.characterLimit = 2;
        c.Count.textComponent.alignment = TextAnchor.MiddleCenter;
        c.Count.onEndEdit.AddListener(_ =>
        {
            count.Release();
            count.SetTextWithoutNotify(c.Total.ToString());
        });
        c.Auto.onValueChanged.AddListener(value =>
        {
            c.Count.interactable = value;
            if (!value && c.Room)
            {
                AddonQueue.Cancel(c.Room);
                c.transform.Find("Всего аддонов").GetComponent<Text>().text = "Всего аддонов";
            }
        });
        scroll.offsetMin += new Vector2(0, 38);
        return c;
    }

    internal void Open(mainScript main, roomScript room)
    {
        Main = main;
        Room = room;
        int left = AddonQueue.Remaining(room);
        transform.Find("Всего аддонов").GetComponent<Text>().text =
            left > 0 ? "Осталось" : "Всего аддонов";
        Auto.SetIsOnWithoutNotify(left > 0);
        Count.SetTextWithoutNotify(left > 0 ? left.ToString() : "3");
        Count.interactable = false;
        Count.gameObject.SetActive(true);
    }
}


using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Mgs.Host;

internal sealed class AddonCount : InputField
{
    GUI_Main owner;

    public override void OnSelect(BaseEventData data)
    {
        base.OnSelect(data);
        Capture();
    }

    public override void OnPointerClick(PointerEventData data)
    {
        base.OnPointerClick(data);
        if (data.button == PointerEventData.InputButton.Left) Capture();
    }

    void Capture()
    {
        if (owner || !IsInteractable() || !isActiveAndEnabled) return;
        var main = GetComponentInParent<AddonControls>().Main;
        if (!main || !main.guiMain_ || main.guiMain_.selectInputField) return;
        owner = main.guiMain_;
        owner.SelectInputField();
    }

    internal void Release()
    {
        if (owner) owner.DeselectInputField();
        owner = null;
    }

    public override void OnDeselect(BaseEventData data)
    {
        Release();
        base.OnDeselect(data);
    }

    protected override void OnDisable()
    {
        Release();
        base.OnDisable();
    }
}

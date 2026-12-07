using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ParentSafeButton : Button
{
    bool _inside;
    bool _suppressed;
    static readonly List<RaycastResult> _hits = new List<RaycastResult>();

    bool OverChildSelectable()
    {
        EventSystem es = EventSystem.current;
        if (es == null || Mouse.current == null) return false;
        PointerEventData e = new PointerEventData(es) { position = Mouse.current.position.ReadValue() };
        _hits.Clear();
        es.RaycastAll(e, _hits);
        if (_hits.Count == 0) return false;
        Selectable s = _hits[0].gameObject.GetComponentInParent<Selectable>();
        return s != null && s != this;
    }

    public override void OnPointerEnter(PointerEventData e)
    {
        _inside = true;
        _suppressed = OverChildSelectable();
        if (!_suppressed) base.OnPointerEnter(e);
    }

    public override void OnPointerExit(PointerEventData e)
    {
        _inside = false;
        _suppressed = false;
        base.OnPointerExit(e);
    }

    public override void OnPointerDown(PointerEventData e)
    {
        if (OverChildSelectable()) return;
        base.OnPointerDown(e);
    }

    public override void OnPointerClick(PointerEventData e)
    {
        if (OverChildSelectable()) return;
        base.OnPointerClick(e);
    }

    void Update()
    {
        if (!_inside || EventSystem.current == null) return;
        bool over = OverChildSelectable();
        if (over == _suppressed) return;
        _suppressed = over;
        PointerEventData e = new PointerEventData(EventSystem.current);
        if (over) base.OnPointerExit(e);
        else base.OnPointerEnter(e);
    }
}

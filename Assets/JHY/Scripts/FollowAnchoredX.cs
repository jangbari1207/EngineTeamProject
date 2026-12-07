using UnityEngine;

[ExecuteAlways]
public class FollowAnchoredX : MonoBehaviour
{
    [Tooltip("따라갈 UI (Play 버튼)")]
    public RectTransform target;

    [Tooltip("target 과의 가로 간격")]
    public float offsetX = 0f;

    RectTransform _rt;

    void LateUpdate()
    {
        if (target == null) return;
        if (_rt == null) _rt = (RectTransform)transform;
        Vector2 p = _rt.anchoredPosition;
        p.x = target.anchoredPosition.x + offsetX;
        _rt.anchoredPosition = p;
    }
}

using UnityEngine;

// 다른 UI 의 가로 위치(anchoredPosition.x)를 매 프레임 따라간다.
// Intro 의 Continue 버튼이 애니메이션으로 들어오는 Play 버튼과 같이 움직이게 하려고 사용.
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

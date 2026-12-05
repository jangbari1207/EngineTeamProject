using UnityEngine;
using UnityEngine.UI;

public class BottomBloodBorder : MonoBehaviour
{
    [Header("이미지")]
    [SerializeField] private Texture vignetteTexture;
    [SerializeField] private Color color = new Color(0.55f, 0f, 0f, 1f);

    [Header("다리 변형 단계별 진하기")]
    [Tooltip("변형 1, 2, 3단계일 때 진하기 (변형된 동안 계속 유지)")]
    [SerializeField] private float[] alphaByDegree = { 0.6f, 0.7f, 0.8f };
    [Tooltip("단계가 오르는 순간 잠깐 더 진해지는 양 (0 이면 번쩍임 없음)")]
    [SerializeField, Range(0f, 0.5f)] private float flashAlpha = 0.15f;
    [Tooltip("진하기 상한")]
    [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.85f;

    [Header("모양")]
    [Tooltip("테두리 이미지 크기 (클수록 테두리가 얇음). 단계와 상관없이 고정")]
    [SerializeField, Min(1f)] private float scale = 1.3f;
    [Tooltip("보이는 높이 (화면 높이 대비 0~1). 이 높이에서 완전히 투명해짐")]
    [SerializeField, Range(0.05f, 1f)] private float height = 0.6f;
    [Tooltip("위쪽이 흐려지는 구간 (화면 높이 대비). 클수록 부드럽게 옅어짐")]
    [SerializeField, Range(0f, 1f)] private float softness = 0.45f;

    [Header("속도 (초당)")]
    [Tooltip("아래에서 위로 올라오는 속도 (1 = 1초에 다 올라옴)")]
    [SerializeField, Min(0.01f)] private float riseSpeed = 1.2f;
    [SerializeField, Min(0.01f)] private float alphaChangeSpeed = 0.6f;
    [SerializeField, Min(0.01f)] private float flashFadeSpeed = 0.4f;

    private static int s_degree;
    private static bool s_flashRequested;

    private RectTransform _canvasRect;
    private RectTransform _maskRect;
    private RectMask2D _mask;
    private RawImage _image;
    private float _alpha;
    private float _flash;
    private float _rise;

    public static void SetDegree(int degree, bool flash)
    {
        s_degree = Mathf.Max(0, degree);
        if (flash) s_flashRequested = true;
    }

    private void Awake()
    {
        _canvasRect = (RectTransform)transform;
        CreateImage();
    }

    private void CreateImage()
    {
        var maskObj = new GameObject("BottomBloodBorder", typeof(RectTransform));
        _maskRect = (RectTransform)maskObj.transform;
        _maskRect.SetParent(transform, false);
        _maskRect.SetAsFirstSibling();
        _maskRect.pivot = new Vector2(0.5f, 0f);
        _maskRect.anchorMin = Vector2.zero;
        _maskRect.anchorMax = new Vector2(1f, 0f);
        _maskRect.offsetMin = Vector2.zero;
        _maskRect.offsetMax = Vector2.zero;
        _mask = maskObj.AddComponent<RectMask2D>();

        var imageObj = new GameObject("Vignette", typeof(RectTransform));
        var rect = (RectTransform)imageObj.transform;
        rect.SetParent(_maskRect, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);

        _image = imageObj.AddComponent<RawImage>();
        _image.texture = vignetteTexture;
        _image.raycastTarget = false;
        _image.enabled = false;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float target = TargetAlpha();

        if (s_flashRequested)
        {
            _flash = flashAlpha;
            s_flashRequested = false;
        }
        _flash = Mathf.MoveTowards(_flash, 0f, flashFadeSpeed * dt);
        _alpha = Mathf.MoveTowards(_alpha, target, alphaChangeSpeed * dt);
        _rise = Mathf.MoveTowards(_rise, target > 0f ? 1f : 0f, riseSpeed * dt);

        Apply();
    }

    private float TargetAlpha()
    {
        if (s_degree <= 0 || alphaByDegree == null || alphaByDegree.Length == 0) return 0f;
        return alphaByDegree[Mathf.Min(s_degree, alphaByDegree.Length) - 1];
    }

    private void Apply()
    {
        bool visible = _rise > 0f;
        _image.enabled = visible;
        if (!visible) return;

        RectTransform rect = _image.rectTransform;
        rect.sizeDelta = _canvasRect.rect.size;
        rect.position = _canvasRect.TransformPoint(_canvasRect.rect.center);
        rect.localScale = new Vector3(scale, scale, 1f);

        float screenH = _canvasRect.rect.height;
        float eased = 1f - Mathf.Pow(1f - _rise, 3f);
        float top = screenH * height * eased;
        float soft = Mathf.Min(screenH * softness, top);
        _maskRect.offsetMin = new Vector2(0f, -soft);
        _maskRect.offsetMax = new Vector2(0f, top);
        _mask.softness = new Vector2Int(0, Mathf.RoundToInt(soft));

        Color c = color;
        c.a = Mathf.Min(_alpha + _flash, maxAlpha);
        _image.color = c;
    }
}

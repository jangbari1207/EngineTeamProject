using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class OverusePenaltyBloodEffect : MonoBehaviour
{
    [Header("UI 연결")]
    [Tooltip("전체 화면을 덮는 붉은 테두리 이미지")]
    [SerializeField] private RawImage vignette;
    [Tooltip("핏자국이 생성될 영역 (보통 전체 화면)")]
    [SerializeField] private RectTransform splatArea;
    [Tooltip("복제해서 쓸 핏자국 이미지 (비활성 상태로 두기)")]
    [SerializeField] private RawImage splatTemplate;
    [Tooltip("핏자국 모양들 (랜덤 선택). 비우면 템플릿 텍스처 사용")]
    [SerializeField] private Texture2D[] splatTextures;

    [Header("붉은 테두리")]
    [SerializeField] private Color bloodColor = new Color(0.55f, 0f, 0f, 1f);
    [Tooltip("몇 번 만에 최대 넓이가 되는지 (작을수록 한 번에 많이 넓어짐)")]
    [SerializeField, Min(1)] private int stepsToFull = 5;
    [Tooltip("1번째 페널티 때 테두리 이미지 크기 (클수록 테두리가 얇음)")]
    [SerializeField, Min(1f)] private float scaleAtFirst = 1.6f;
    [Tooltip("최대일 때 테두리 이미지 크기 (1 = 가장 넓음)")]
    [SerializeField, Min(1f)] private float scaleAtFull = 1.0f;
    [SerializeField, Range(0f, 1f)] private float alphaAtFirst = 0.3f;
    [Tooltip("테두리 최대 진하기 (반투명 유지)")]
    [SerializeField, Range(0f, 1f)] private float alphaAtFull = 0.55f;
    [SerializeField, Min(0.01f)] private float widenSpeed = 2.5f;
    [Tooltip("맞는 순간 번쩍임 추가 진하기")]
    [SerializeField, Range(0f, 1f)] private float flashAlpha = 0.25f;
    [SerializeField, Min(0.01f)] private float flashFadeSpeed = 1.2f;

    [Header("피 튀김")]
    [SerializeField, Min(0)] private int splatsPerHit = 7;
    [SerializeField, Min(0.1f)] private float splatLifetime = 1.6f;
    [SerializeField, Range(0f, 1f)] private float splatMaxAlpha = 0.6f;
    [SerializeField] private Vector2 splatSizeRange = new Vector2(120f, 320f);
    [Tooltip("초당 흘러내리는 거리 (최소, 최대)")]
    [SerializeField] private Vector2 splatDripRange = new Vector2(10f, 35f);

    private readonly List<Splat> _splats = new List<Splat>();
    private int _level;
    private float _shownLevel;
    private float _flash;

    private class Splat
    {
        public RawImage image;
        public float age;
        public float targetScale;
        public Vector2 drift;
    }

    private static OverusePenaltyBloodEffect _instance;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;

        if (splatTemplate != null)
            splatTemplate.gameObject.SetActive(false);
        if (splatArea == null)
            splatArea = (RectTransform)transform;
        ApplyVignette();
    }

    private void OnEnable()
    {
        IOrgansEffects_JCY.OnOverusePenalty += HandlePenalty;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        IOrgansEffects_JCY.OnOverusePenalty -= HandlePenalty;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }

    // 씬이 바뀌면(사망/재시작 등) 연출 초기화
    private void HandleSceneLoaded(Scene s, LoadSceneMode m) => ResetEffect();

    public void ResetEffect()
    {
        _level = 0;
        _shownLevel = 0f;
        _flash = 0f;
        foreach (var sp in _splats)
            if (sp.image != null) Destroy(sp.image.gameObject);
        _splats.Clear();
        ApplyVignette();
    }

    private void HandlePenalty(IOrgansEffects_JCY organ)
    {
        _level = Mathf.Min(_level + 1, stepsToFull);
        _flash = flashAlpha;
        SpawnSplats();
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        _shownLevel = Mathf.MoveTowards(_shownLevel, _level, widenSpeed * dt);
        _flash = Mathf.MoveTowards(_flash, 0f, flashFadeSpeed * dt);
        ApplyVignette();
        UpdateSplats(dt);
    }

    private void ApplyVignette()
    {
        if (vignette == null) return;

        float t = stepsToFull <= 1 ? (_shownLevel > 0f ? 1f : 0f) : Mathf.Clamp01((_shownLevel - 1f) / (stepsToFull - 1f));
        float scale = Mathf.Lerp(scaleAtFirst, scaleAtFull, t);
        vignette.rectTransform.localScale = new Vector3(scale, scale, 1f);

        float alpha = _shownLevel > 0f ? Mathf.Lerp(alphaAtFirst, alphaAtFull, t) * Mathf.Clamp01(_shownLevel) : 0f;
        alpha = Mathf.Min(alpha + _flash, 0.85f);
        Color c = bloodColor; c.a = alpha;
        vignette.color = c;
    }

    private void SpawnSplats()
    {
        if (splatTemplate == null) return;

        Vector2 size = splatArea.rect.size;
        for (int i = 0; i < splatsPerHit; i++)
        {
            RawImage img = Instantiate(splatTemplate, splatArea);
            img.gameObject.SetActive(true);
            img.raycastTarget = false;
            if (splatTextures != null && splatTextures.Length > 0)
                img.texture = splatTextures[Random.Range(0, splatTextures.Length)];

            RectTransform rect = img.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            float px = Random.Range(splatSizeRange.x, splatSizeRange.y);
            rect.sizeDelta = new Vector2(px, px);
            rect.anchoredPosition = RandomEdgePoint(size);
            rect.localRotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
            rect.localScale = Vector3.zero;

            Color c = bloodColor * Random.Range(0.8f, 1.1f); c.a = 0f;
            img.color = c;

            _splats.Add(new Splat
            {
                image = img,
                targetScale = Random.Range(0.7f, 1.2f),
                drift = new Vector2(0f, -Random.Range(splatDripRange.x, splatDripRange.y)),
            });
        }
    }

    private void UpdateSplats(float dt)
    {
        for (int i = _splats.Count - 1; i >= 0; i--)
        {
            var sp = _splats[i];
            sp.age += dt;
            float k = sp.age / splatLifetime;
            if (k >= 1f || sp.image == null)
            {
                if (sp.image != null) Destroy(sp.image.gameObject);
                _splats.RemoveAt(i);
                continue;
            }

            float pop = Mathf.Min(sp.age / 0.08f, 1f);
            float s = sp.targetScale * (0.4f + 0.6f * EaseOutBack(pop));
            sp.image.rectTransform.localScale = new Vector3(s, s, 1f);
            sp.image.rectTransform.anchoredPosition += sp.drift * dt;

            float a = splatMaxAlpha * (k < 0.5f ? 1f : 1f - (k - 0.5f) / 0.5f);
            Color c = sp.image.color; c.a = a;
            sp.image.color = c;
        }
    }

    private Vector2 RandomEdgePoint(Vector2 size)
    {
        float inward = Mathf.Lerp(0.15f, 0.35f, Mathf.Clamp01((float)_level / stepsToFull));
        float hx = size.x * 0.5f, hy = size.y * 0.5f;
        switch (Random.Range(0, 4))
        {
            case 0:  return new Vector2(Random.Range(-hx, hx), hy - Random.Range(0f, size.y * inward));
            case 1:  return new Vector2(Random.Range(-hx, hx), -hy + Random.Range(0f, size.y * inward));
            case 2:  return new Vector2(-hx + Random.Range(0f, size.x * inward), Random.Range(-hy, hy));
            default: return new Vector2(hx - Random.Range(0f, size.x * inward), Random.Range(-hy, hy));
        }
    }

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3) + c1 * Mathf.Pow(x - 1f, 2);
    }
}

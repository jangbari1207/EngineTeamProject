using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 추적 연출: 적이 추적(Chase) 중이면 화면 테두리에 보랏빛 그라데이션이 짙어졌다 옅어진다.
// - 적과 가까울수록 짙어졌다 옅어지는 간격이 짧아진다.
// - 추적에서 벗어나면 서서히 사라진다.
// 씬에 따로 배치할 필요 없음. 게임 시작 시 자동 생성된다.
public class ChaseEdgeEffect_JCY : MonoBehaviour
{
    private static ChaseEdgeEffect_JCY _instance;

    [Header("색 / 진하기")]
    public Color color = new Color(0.55f, 0.1f, 0.7f);   // 진한 보라
    public float maxAlpha = 0.45f;     // 숨쉬기 최고 진하기
    public float minAlpha = 0.25f;     // 숨쉬기 최저 진하기 (완전히 꺼지지 않음)

    [Header("거리 → 깜박임 간격")]
    public float nearDistance = 1.5f;    // 이 거리 이하면 가장 빠르게
    public float farDistance = 12f;    // 이 거리 이상이면 가장 느리게
    public float fastInterval = 1.4f; // 가까울 때 한 번 숨쉬는 시간(초)
    public float slowInterval = 3.5f;  // 멀 때 한 번 숨쉬는 시간(초)

    [Header("켜짐 / 꺼짐")]
    public float fadeSpeed = 0.8f;       // 추적 시작/종료 시 전체가 나타나고 사라지는 속도

    private RawImage _image;
    private float _master;             // 0~1, 추적 중이면 1로 올라가고 아니면 0으로 내려감
    private float _phase;              // 숨쉬기 진행도 (0~1 반복)
    private float _interval = 3.5f;    // 실제로 쓰는 숨쉬기 간격 (부드럽게 보간됨)
    private readonly List<Enemy> _enemies = new();
    private float _refreshTimer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        if (_instance != null) return;

        var canvasObj = new GameObject("ChaseEdgeEffect_JCY");
        DontDestroyOnLoad(canvasObj);
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 898;     // BottomRedEdge(899) 바로 아래

        var imageObj = new GameObject("Edge");
        imageObj.transform.SetParent(canvasObj.transform, false);
        var rect = imageObj.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        _instance = canvasObj.AddComponent<ChaseEdgeEffect_JCY>();
        _instance._image = imageObj.AddComponent<RawImage>();
        _instance._image.texture = MakeEdgeTexture();
        _instance._image.raycastTarget = false;
        _instance._image.color = Color.clear;
    }

    // 모서리가 둥근 타원형 비네트: 각진 사각 테두리 대신 화면 바깥쪽이 둥글게 물드는 그라데이션
    private static Texture2D MakeEdgeTexture()
    {
        const int w = 320, h = 180;
        const float roundness = 2.6f;   // 2 = 완전한 타원, 클수록 사각형에 가까워짐
        const float inner = 0.55f;      // 이 안쪽은 완전히 투명
        const float outer = 1.15f;      // 이 바깥(모서리 쪽)은 가장 진함
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                // 화면 중심 기준 -1 ~ 1
                float ux = Mathf.Abs((float)x / (w - 1) * 2f - 1f);
                float uy = Mathf.Abs((float)y / (h - 1) * 2f - 1f);
                // 둥근 사각형(초타원) 거리: 모서리에 각진 선이 생기지 않음
                float e = Mathf.Pow(Mathf.Pow(ux, roundness) + Mathf.Pow(uy, roundness), 1f / roundness);

                float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inner, outer, e));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, t * t));
            }
        }
        tex.Apply();
        return tex;
    }

    private void Update()
    {
        // 1초마다 씬의 적 목록 갱신
        _refreshTimer -= Time.deltaTime;
        if (_refreshTimer <= 0f)
        {
            _refreshTimer = 1f;
            _enemies.Clear();
            _enemies.AddRange(FindObjectsByType<Enemy>(FindObjectsSortMode.None));
        }

        // 추적 중인 적 중 가장 가까운 거리
        float nearest = float.MaxValue;
        foreach (var e in _enemies)
        {
            if (e == null || !e.IsChasing || e.tracker == null) continue;
            float d = Vector2.Distance(e.transform.position, e.tracker.PPosition);
            if (d < nearest) nearest = d;
        }
        bool chasing = nearest < float.MaxValue;

        _master = Mathf.MoveTowards(_master, chasing ? 1f : 0f, fadeSpeed * Time.deltaTime);

        if (_master <= 0f)
        {
            _phase = 0f;
            _image.color = Color.clear;
            return;
        }

        // 가까울수록 간격이 짧아짐
        if (chasing)
        {
            float t = Mathf.InverseLerp(nearDistance, farDistance, nearest);   // 0=가까움, 1=멂
            float interval = Mathf.Lerp(fastInterval, slowInterval, t);
            // 간격이 갑자기 바뀌지 않도록 천천히 따라감
            _interval = Mathf.Lerp(_interval, interval, 1f - Mathf.Exp(-2f * Time.deltaTime));
            _phase = (_phase + Time.deltaTime / _interval) % 1f;
        }

        // 부드러운 사인 곡선: 깜박임이 아니라 천천히 짙어졌다 옅어짐
        float pulse = 0.5f + 0.5f * Mathf.Cos(_phase * Mathf.PI * 2f);
        Color c = color;
        c.a = Mathf.Lerp(minAlpha, maxAlpha, pulse) * _master;
        _image.color = c;
    }
}

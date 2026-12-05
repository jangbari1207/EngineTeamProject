using UnityEngine;
using UnityEngine.Rendering.Universal;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

// 수조 빛이 바닥에 일렁이는 물결무늬(카스틱) 빛.
// - Light Type 이 Sprite 인 Light2D 에 붙인다. 이 컴포넌트가 물결무늬 텍스처를 직접 만들어
//   Light2D 의 Sprite(쿠키)로 넣고, 정해진 FPS 마다 다시 그린다.
// - 무늬는 월드 좌표 기준 + 픽셀 격자(Pixels Per Unit)에 맞춰 끊어서 도트 타일과 줄이 맞는다.
// - 빛 색과 전체 세기는 Light2D 의 Color / Intensity 로 조절한다.
//   (LightShimmer_JCY 를 같은 오브젝트에 같이 붙여도 된다. 그쪽은 세기·색만, 이쪽은 무늬만 바꾼다.)
// - 조명을 받는 머티리얼(Sprite-Lit-Default 등)을 쓰는 바닥에만 보인다.
[ExecuteAlways]
[RequireComponent(typeof(Light2D))]
public class WaterCaustics_JCY : MonoBehaviour
{
    public enum MaskShape { Ellipse, Rectangle }

    [Header("영역")]
    [Tooltip("빛이 닿는 영역 크기 (월드 유닛). 오브젝트 위치가 중심.")]
    [SerializeField] private Vector2 areaSize = new Vector2(6f, 4f);
    [Tooltip("영역 바깥 모양")]
    [SerializeField] private MaskShape maskShape = MaskShape.Ellipse;
    [Tooltip("가장자리 페이드 폭 (0 = 딱 잘림, 1 = 중심부터 서서히)")]
    [SerializeField, Range(0f, 1f)] private float edgeSoftness = 0.45f;

    [Header("도트")]
    [Tooltip("1 유닛당 픽셀 수. 바닥 타일의 Pixels Per Unit 과 맞추면 픽셀이 타일과 같은 크기로 끊긴다.")]
    [SerializeField, Min(1)] private int pixelsPerUnit = 16;
    [Tooltip("밝기 단계 수 (0 = 부드럽게). 3~5 가 도트 느낌으로 깔끔하다.")]
    [SerializeField, Range(0, 8)] private int bands = 4;

    [Header("무늬")]
    [Tooltip("물결 칸 하나의 크기 (월드 유닛). 클수록 무늬가 굵고 성기다.")]
    [SerializeField, Min(0.1f)] private float cellSize = 1.1f;
    [Tooltip("빛 선 두께 (칸 크기에 대한 비율)")]
    [SerializeField, Range(0.02f, 0.6f)] private float lineWidth = 0.16f;
    [Tooltip("선이 구불구불한 정도")]
    [SerializeField, Range(0f, 1.5f)] private float warp = 0.55f;
    [Tooltip("두 번째 잔물결 무늬 세기 (자글자글한 정도)")]
    [SerializeField, Range(0f, 1f)] private float detail = 0.35f;
    [Tooltip("잔물결 무늬 크기 (첫 무늬에 대한 배율, 작을수록 잘다)")]
    [SerializeField, Range(0.2f, 1f)] private float detailScale = 0.55f;
    [Tooltip("선 사이 칸 안쪽에도 깔리는 바탕 빛")]
    [SerializeField, Range(0f, 0.6f)] private float baseGlow = 0.12f;
    [Tooltip("무늬 밝기 배율 (1 이 기본, Light2D Intensity 와 별개)")]
    [SerializeField, Range(0f, 2f)] private float patternStrength = 1f;

    [Header("움직임")]
    [Tooltip("물결이 일렁이는 속도")]
    [SerializeField, Min(0f)] private float speed = 0.6f;
    [Tooltip("무늬 전체가 흘러가는 방향과 속도 (월드 유닛/초)")]
    [SerializeField] private Vector2 drift = new Vector2(0.05f, -0.03f);
    [Tooltip("초당 다시 그리는 횟수. 낮을수록 도트 애니메이션처럼 뚝뚝 끊긴다 (8~12 권장).")]
    [SerializeField, Range(1, 30)] private int framesPerSecond = 10;
    [Tooltip("Time.timeScale 이 0 이어도 계속 움직이게")]
    [SerializeField] private bool useUnscaledTime = false;
    [Tooltip("플레이하지 않을 때도 Scene 뷰에서 움직이게 (배치·조절용)")]
#pragma warning disable 0414 // 빌드에서는 안 쓰는 에디터 전용 값
    [SerializeField] private bool animateInEditMode = false;
#pragma warning restore 0414

    private const int MaxTextureSize = 512;

    private Light2D light2D;
    private Texture2D texture;
    private Sprite sprite;
    private Color32[] pixels;
    private readonly CellLayer layerA = new CellLayer();
    private readonly CellLayer layerB = new CellLayer();
    private float nextDrawTime;
    private bool dirty = true;

    private void OnEnable()
    {
        light2D = GetComponent<Light2D>();
        if (light2D.lightType != Light2D.LightType.Sprite)
            Debug.LogWarning($"[WaterCaustics_JCY] '{name}' 의 Light2D Light Type 을 Sprite 로 바꿔야 물결무늬가 보입니다.", this);

        Redraw(CurrentTime());

#if UNITY_EDITOR
        EditorSceneManager.sceneSaving += OnSceneSaving;
        EditorSceneManager.sceneSaved += OnSceneSaved;
        EditorApplication.update += EditorTick;
        if (!Application.isPlaying)
            EditorApplication.QueuePlayerLoopUpdate();
#endif
    }

    private void OnDisable()
    {
#if UNITY_EDITOR
        EditorSceneManager.sceneSaving -= OnSceneSaving;
        EditorSceneManager.sceneSaved -= OnSceneSaved;
        EditorApplication.update -= EditorTick;
#endif
        if (light2D != null && sprite != null && light2D.lightCookieSprite == sprite)
            light2D.lightCookieSprite = null;
        ReleaseTexture();
    }

    private void OnValidate()
    {
        dirty = true;
    }

    private void Update()
    {
        if (!Application.isPlaying)
            return; // 에디터(플레이 전)에서는 EditorTick 이 그린다

        if (transform.hasChanged)
        {
            transform.hasChanged = false;
            dirty = true;
        }

        float now = CurrentTime();
        if (dirty || now >= nextDrawTime)
            Redraw(now);
    }

    private float CurrentTime()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
            return animateInEditMode ? (float)EditorApplication.timeSinceStartup : 0f;
#endif
        return useUnscaledTime ? Time.unscaledTime : Time.time;
    }

    private void Redraw(float now)
    {
        if (light2D == null)
            return;

        float step = 1f / Mathf.Max(1, framesPerSecond);
        // 시간을 FPS 단위로 끊어서, 같은 프레임 안에서는 무늬가 그대로 있게 한다
        float t = Mathf.Floor(now / step) * step;
        nextDrawTime = t + step;
        dirty = false;

        EnsureTexture();
        DrawPattern(t);

        if (light2D.lightCookieSprite != sprite)
            light2D.lightCookieSprite = sprite;
    }

    private void EnsureTexture()
    {
        int ppu = Mathf.Max(1, pixelsPerUnit);
        int w = Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(0.1f, areaSize.x) * ppu), 2, MaxTextureSize);
        int h = Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(0.1f, areaSize.y) * ppu), 2, MaxTextureSize);
        float texelsPerUnit = TexelsPerUnit(w, h);

        if (texture != null && texture.width == w && texture.height == h &&
            sprite != null && Mathf.Approximately(sprite.pixelsPerUnit, texelsPerUnit))
            return;

        Texture2D oldTexture = texture;
        Sprite oldSprite = sprite;

        texture = new Texture2D(w, h, TextureFormat.RGBA32, false, true)
        {
            name = "WaterCaustics_JCY (runtime)",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        sprite = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f),
            texelsPerUnit, 0, SpriteMeshType.FullRect);
        sprite.name = "WaterCaustics_JCY (runtime)";
        sprite.hideFlags = HideFlags.HideAndDontSave;
        pixels = new Color32[w * h];

        if (oldSprite != null && light2D.lightCookieSprite == oldSprite)
            light2D.lightCookieSprite = sprite;
        DestroySafe(oldSprite);
        DestroySafe(oldTexture);
    }

    // 텍스처가 최대 크기에 걸려 줄었을 때도 영역 크기는 대략 그대로 유지
    private float TexelsPerUnit(int w, int h)
    {
        float byWidth = w / Mathf.Max(0.1f, areaSize.x);
        float byHeight = h / Mathf.Max(0.1f, areaSize.y);
        return Mathf.Min(byWidth, byHeight);
    }

    private void DrawPattern(float t)
    {
        int w = texture.width;
        int h = texture.height;
        float texelsPerUnit = sprite.pixelsPerUnit;

        // 텍셀 중심의 월드 좌표 (오브젝트 회전·크기 반영) → 무늬가 월드에 고정된다
        Vector3 origin = transform.TransformPoint(new Vector3(-w * 0.5f / texelsPerUnit, -h * 0.5f / texelsPerUnit, 0f));
        Vector3 stepX = transform.TransformVector(new Vector3(1f / texelsPerUnit, 0f, 0f));
        Vector3 stepY = transform.TransformVector(new Vector3(0f, 1f / texelsPerUnit, 0f));

        float invCell = 1f / Mathf.Max(0.1f, cellSize);
        float wt = t * speed;
        Vector2 driftOffset = drift * t;
        float detailInv = 1f / Mathf.Max(0.2f, detailScale);
        Vector2 detailOffset = new Vector2(17.3f, -9.1f);
        float soft = Mathf.Max(0.0001f, edgeSoftness);
        float warpAmp = warp * 0.3f;

        // ---- 이번 프레임의 물결 칸 중심점들을 미리 계산 (텍셀마다 다시 계산하지 않게) ----
        Vector2 pMin = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 pMax = new Vector2(float.MinValue, float.MinValue);
        for (int c = 0; c < 4; c++)
        {
            Vector3 corner = origin + stepX * ((c & 1) * w) + stepY * ((c >> 1) * h);
            Vector2 pc = (new Vector2(corner.x, corner.y) - driftOffset) * invCell;
            pMin = Vector2.Min(pMin, pc);
            pMax = Vector2.Max(pMax, pc);
        }
        pMin -= Vector2.one * warpAmp;
        pMax += Vector2.one * warpAmp;
        layerA.Build(pMin, pMax, wt, 0u);
        layerB.Build(pMin * detailInv + detailOffset, pMax * detailInv + detailOffset, wt * 1.35f, 101u);

        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h * 2f - 1f;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w * 2f - 1f;

                // ---- 영역 모양 ----
                float mask;
                if (maskShape == MaskShape.Ellipse)
                {
                    float d = Mathf.Sqrt(u * u + v * v);
                    mask = 1f - SmoothStep(1f - soft, 1f, d);
                }
                else
                {
                    mask = (1f - SmoothStep(1f - soft, 1f, Mathf.Abs(u))) *
                           (1f - SmoothStep(1f - soft, 1f, Mathf.Abs(v)));
                }

                float value = 0f;
                if (mask > 0f)
                {
                    Vector3 wp = origin + stepX * (x + 0.5f) + stepY * (y + 0.5f);
                    Vector2 p = (new Vector2(wp.x, wp.y) - driftOffset) * invCell;

                    // ---- 완만한 굽이 (선이 곧은 다각형이 아니라 물결처럼 살짝 휘게) ----
                    // 주파수를 낮게 둬야 선 두께가 들쭉날쭉해지지 않는다
                    p.x += warpAmp * Mathf.Sin(p.y * 0.9f + wt * 0.9f);
                    p.y += warpAmp * Mathf.Cos(p.x * 0.8f - wt * 0.7f);

                    float width = lineWidth * 0.5f;
                    float lineA = layerA.Lines(p, width);
                    float lineB = layerB.Lines(p * detailInv + detailOffset, width * 0.7f);

                    float pattern = Mathf.Clamp01(lineA + lineB * detail * 0.65f) * patternStrength;
                    value = baseGlow + pattern * (1f - baseGlow);

                    // ---- 밝기 단계 (도트 느낌) ----
                    // 무늬와 가장자리 페이드를 따로 끊어야 가장자리에서 선이 가늘게 찢어지지 않는다
                    if (bands > 0)
                    {
                        value = Mathf.Floor(value * bands + 0.25f) / bands;
                        mask = Mathf.Floor(mask * bands + 0.5f) / bands;
                    }
                    value *= mask;
                }

                byte a = (byte)(Mathf.Clamp01(value) * 255f + 0.5f);
                // RGB 는 흰색, 알파에 세기를 넣는다 (Light2D 의 Additive / Alpha Blend 둘 다 맞게 동작)
                pixels[y * w + x] = new Color32(255, 255, 255, a);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false);
    }

    // 움직이는 보로노이 칸들. 칸 경계선 = 카스틱 빛 선.
    private class CellLayer
    {
        private int minX, minY, countX, countY;
        private float[] pointX = new float[0];
        private float[] pointY = new float[0];

        public void Build(Vector2 pMin, Vector2 pMax, float t, uint seed)
        {
            // 가까운 점은 ±1 칸, 경계 계산은 그 점에서 ±2 칸까지 보므로 3 칸 여유를 둔다
            minX = Mathf.FloorToInt(pMin.x) - 3;
            minY = Mathf.FloorToInt(pMin.y) - 3;
            countX = Mathf.FloorToInt(pMax.x) + 4 - minX;
            countY = Mathf.FloorToInt(pMax.y) + 4 - minY;
            int n = countX * countY;
            if (pointX.Length < n)
            {
                pointX = new float[n];
                pointY = new float[n];
            }

            for (int j = 0; j < countY; j++)
            {
                for (int i = 0; i < countX; i++)
                {
                    int gx = minX + i;
                    int gy = minY + j;
                    float h1 = Hash(gx, gy, seed);
                    float h2 = Hash(gx, gy, seed + 1u);
                    float h3 = Hash(gx, gy, seed + 2u);
                    float rate = 0.6f + 0.8f * h3;
                    int k = j * countX + i;
                    pointX[k] = gx + 0.5f + 0.38f * Mathf.Sin(t * rate + 6.2832f * h1);
                    pointY[k] = gy + 0.5f + 0.38f * Mathf.Cos(t * rate * 0.9f + 6.2832f * h2);
                }
            }
        }

        // 칸 경계선까지의 실제 거리로 선을 그린다 → 선 두께가 어디서나 같아서 교차점에 가시가 안 생긴다.
        // 경계 위 = 1 (밝은 선), 그 바깥 한 겹 = 0.4 (흐린 테두리), 칸 안쪽 = 0
        public float Lines(Vector2 p, float width)
        {
            int cx = Mathf.FloorToInt(p.x) - minX;
            int cy = Mathf.FloorToInt(p.y) - minY;

            // 1) 가장 가까운 점 찾기
            float best = 64f, nearX = 0f, nearY = 0f;
            int nearI = cx, nearJ = cy;
            for (int j = -1; j <= 1; j++)
            {
                int yy = Mathf.Clamp(cy + j, 0, countY - 1);
                for (int i = -1; i <= 1; i++)
                {
                    int xx = Mathf.Clamp(cx + i, 0, countX - 1);
                    int k = yy * countX + xx;
                    float dx = pointX[k] - p.x;
                    float dy = pointY[k] - p.y;
                    float d = dx * dx + dy * dy;
                    if (d < best) { best = d; nearX = dx; nearY = dy; nearI = xx; nearJ = yy; }
                }
            }

            // 2) 그 점의 칸 경계(이웃 점과의 수직이등분선)까지 거리
            float edge = 64f;
            for (int j = -2; j <= 2; j++)
            {
                int yy = Mathf.Clamp(nearJ + j, 0, countY - 1);
                for (int i = -2; i <= 2; i++)
                {
                    int xx = Mathf.Clamp(nearI + i, 0, countX - 1);
                    int k = yy * countX + xx;
                    float ox = pointX[k] - p.x;
                    float oy = pointY[k] - p.y;
                    float ex = ox - nearX;
                    float ey = oy - nearY;
                    float len = ex * ex + ey * ey;
                    if (len < 1e-6f) continue; // 자기 자신
                    len = Mathf.Sqrt(len);
                    float d = (0.5f * (nearX + ox) * ex + 0.5f * (nearY + oy) * ey) / len;
                    if (d < edge) edge = d;
                }
            }

            float core = 1f - SmoothStep(0f, width, edge);
            float halo = 1f - SmoothStep(width, width * 2.2f, edge);
            return Mathf.Max(core, halo * 0.4f);
        }
    }

    private static float Hash(int x, int y, uint seed)
    {
        unchecked
        {
            uint hsh = (uint)x * 374761393u + (uint)y * 668265263u + seed * 2246822519u;
            hsh = (hsh ^ (hsh >> 13)) * 1274126177u;
            hsh ^= hsh >> 16;
            return (hsh & 0x00FFFFFFu) / 16777216f;
        }
    }

    private static float SmoothStep(float a, float b, float x)
    {
        float k = Mathf.Clamp01((x - a) / Mathf.Max(0.00001f, b - a));
        return k * k * (3f - 2f * k);
    }

    private void ReleaseTexture()
    {
        DestroySafe(sprite);
        DestroySafe(texture);
        sprite = null;
        texture = null;
        pixels = null;
    }

    private static void DestroySafe(Object obj)
    {
        if (obj == null) return;
        if (Application.isPlaying) Destroy(obj);
        else DestroyImmediate(obj);
    }

#if UNITY_EDITOR
    private void EditorTick()
    {
        if (Application.isPlaying || this == null || !isActiveAndEnabled)
            return;

        if (transform.hasChanged)
        {
            transform.hasChanged = false;
            dirty = true;
        }

        float now = CurrentTime();
        if (dirty || (animateInEditMode && now >= nextDrawTime))
        {
            Redraw(now);
            // Light2D 가 바뀐 스프라이트를 반영하고 화면을 다시 그리게 한다
            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
        }
    }

    // 씬 파일에 저장되면 안 되는 임시 스프라이트가 씬에 기록되지 않도록, 저장하는 동안만 비워 둔다
    private void OnSceneSaving(UnityEngine.SceneManagement.Scene scene, string path)
    {
        if (light2D != null && sprite != null && gameObject.scene == scene && light2D.lightCookieSprite == sprite)
            light2D.lightCookieSprite = null;
    }

    private void OnSceneSaved(UnityEngine.SceneManagement.Scene scene)
    {
        if (light2D != null && sprite != null && gameObject.scene == scene)
            light2D.lightCookieSprite = sprite;
    }
#endif
}

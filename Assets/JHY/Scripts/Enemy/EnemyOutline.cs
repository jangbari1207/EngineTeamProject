using UnityEngine;

// 적 그림 둘레에 항상 일렁이는 색 테두리를 그린다 (광란 적: 보라색).
// 투명 적의 EyeWaveRevealable 감지 테두리와 같은 셰이더(Resources/NightVisionOutline_JCY)를 쓴다.
// 그림(SpriteRenderer)이 있는 오브젝트(Square)에 붙인다. 적이 숨으면(Square 비활성) 테두리도 같이 사라진다.
[RequireComponent(typeof(SpriteRenderer))]
public class EnemyOutline : MonoBehaviour
{
    [SerializeField] private Color outlineColor = new Color(0.62f, 0.25f, 0.95f, 1f);
    [SerializeField, Range(0f, 1f)] private float outlineAlpha = 0.85f;
    [Tooltip("게임 픽셀 단위 두께")]
    [SerializeField, Min(0.1f)] private float thickness = 3f;
    [Tooltip("테두리가 일렁이는 정도 / 속도")]
    [SerializeField, Min(0f)] private float waveAmount = 0.5f;
    [SerializeField, Min(0f)] private float waveSpeed = 0.5f;
    [Tooltip("숨쉬듯 밝아졌다 어두워지는 정도")]
    [SerializeField, Range(0f, 1f)] private float pulseAmount = 0.24f;

    private const float GamePixelsPerUnit = 64f;   // EyeWaveRevealable 과 같은 기준
    private static readonly int ThicknessId = Shader.PropertyToID("_Thickness");
    private static readonly int WaveAmpId = Shader.PropertyToID("_WaveAmp");
    private static readonly int WaveSpeedId = Shader.PropertyToID("_WaveSpeed");
    private static readonly int SeedId = Shader.PropertyToID("_Seed");
    private static readonly int UVRectId = Shader.PropertyToID("_UVRect");
    private static Material s_material;

    private SpriteRenderer _source;
    private SpriteRenderer _outline;
    private MaterialPropertyBlock _block;
    private float _seed;

    private void Awake()
    {
        _source = GetComponent<SpriteRenderer>();
        if (s_material == null)
        {
            Shader shader = Resources.Load<Shader>("NightVisionOutline_JCY");
            if (shader == null)
            {
                Debug.LogWarning("[EnemyOutline] Resources/NightVisionOutline_JCY 셰이더가 없어 테두리를 끕니다.", this);
                enabled = false;
                return;
            }
            s_material = new Material(shader);
        }

        GameObject go = new GameObject("EnemyOutline");
        go.transform.SetParent(transform, false);
        _outline = go.AddComponent<SpriteRenderer>();
        _outline.sharedMaterial = s_material;
        _block = new MaterialPropertyBlock();
        _seed = Random.value * 100f;
    }

    // Animator 가 그림을 바꾼 뒤에 따라 그리도록 LateUpdate
    private void LateUpdate()
    {
        if (_outline == null) return;

        Sprite sprite = _source.sprite;
        bool visible = _source.enabled && sprite != null && _source.color.a > 0.01f;
        _outline.enabled = visible;
        if (!visible) return;

        _outline.sprite = sprite;
        _outline.flipX = _source.flipX;
        _outline.flipY = _source.flipY;
        _outline.sortingLayerID = _source.sortingLayerID;
        _outline.sortingOrder = _source.sortingOrder + 2;

        Vector3 scale = _outline.transform.lossyScale;
        float worldScale = Mathf.Max(0.0001f, (Mathf.Abs(scale.x) + Mathf.Abs(scale.y)) * 0.5f);
        float texelsPerGamePixel = sprite.pixelsPerUnit / GamePixelsPerUnit / worldScale;

        Vector4 uvRect = new Vector4(0f, 0f, 1f, 1f);
        Texture2D tex = sprite.texture;
        if (tex != null && !(sprite.packed && sprite.packingMode == SpritePackingMode.Tight))
        {
            Rect r = sprite.textureRect;
            uvRect = new Vector4(r.xMin / tex.width, r.yMin / tex.height, r.xMax / tex.width, r.yMax / tex.height);
        }

        _outline.GetPropertyBlock(_block);
        _block.SetFloat(ThicknessId, thickness * texelsPerGamePixel);
        _block.SetFloat(WaveAmpId, waveAmount * texelsPerGamePixel);
        _block.SetFloat(WaveSpeedId, waveSpeed);
        _block.SetFloat(SeedId, _seed);
        _block.SetVector(UVRectId, uvRect);
        _outline.SetPropertyBlock(_block);

        float pulse = 1f - pulseAmount * Mathf.PerlinNoise(Time.time * 1.5f, _seed + 71f);
        Color c = outlineColor;
        c.a = Mathf.Clamp01(outlineAlpha * pulse * _source.color.a);
        _outline.color = c;
    }
}

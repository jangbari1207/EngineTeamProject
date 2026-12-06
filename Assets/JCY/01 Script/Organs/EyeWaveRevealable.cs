using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

public sealed class EyeWaveRevealable : MonoBehaviour
{
    [Header("야간 투시경 색 (파란 계열)")]
    [Tooltip("감지됐을 때 스프라이트에 곱해지는 색")]
    [SerializeField] private Color nightVisionColor = new Color(0.42f, 0.78f, 1f, 1f);
    [Tooltip("감지됐을 때 자식 텍스트 색")]
    [SerializeField] private Color nightVisionTextColor = new Color(0.5f, 0.82f, 1f, 1f);
    [Tooltip("야간 투시경처럼 밝기가 미세하게 떨리는 정도 (0 = 끔)")]
    [SerializeField, Range(0f, 0.5f)] private float flickerStrength = 0.15f;
    [Tooltip("떨림 속도")]
    [SerializeField, Min(0f)] private float flickerSpeed = 14f;

    [Tooltip("본체를 파란 흑백(야간 투시경)으로 바꿀 때 어두운 부분 색")]
    [SerializeField] private Color nightVisionDark = new Color(0.02f, 0.1f, 0.3f, 1f);
    [Tooltip("본체를 파란 흑백(야간 투시경)으로 바꿀 때 밝은 부분 색")]
    [SerializeField] private Color nightVisionLight = new Color(0.7f, 0.95f, 1f, 1f);

    [Header("형광 번짐 / 반짝임")]
    [Tooltip("스프라이트 둘레로 흐릿하게 번지는 형광 빛 색")]
    [SerializeField] private Color glowColor = new Color(0.3f, 0.85f, 1f, 1f);
    [Tooltip("번짐 전체 진하기")]
    [SerializeField, Range(0f, 2f)] private float glowStrength = 0.62f;
    [Tooltip("번짐 층 크기들 (원래 크기 = 1). 클수록 멀리 번진다")]
    [SerializeField] private float[] glowLayerScales = { 1.06f, 1.2f, 1.42f };
    [Tooltip("층마다 진하기 (glowLayerScales 와 같은 순서)")]
    [SerializeField] private float[] glowLayerAlphas = { 0.85f, 0.5f, 0.28f };
    [Tooltip("번짐이 천천히 숨쉬듯 밝아졌다 어두워지는 정도")]
    [SerializeField, Range(0f, 1f)] private float glowPulseAmount = 0.15f;
    [SerializeField, Min(0f)] private float glowPulseSpeed = 5f;
    [Tooltip("가끔 확 밝아지며 반짝이는 정도")]
    [SerializeField, Range(0f, 2f)] private float sparkleFlash = 0.25f;
    [SerializeField, Min(0f)] private float sparkleSpeed = 9f;

    [Header("평소 테두리 일렁임 (감지 전에도 살짝 보이게)")]
    [Tooltip("완전히 투명하지 않고, 테두리에 파란 빛이 희미하게 일렁인다.\n" +
             "스프라이트가 없고 글자만 있으면 글자 자리에 흐릿한 파란 빛이 일렁인다")]
    [SerializeField] private Color idleOutlineColor = new Color(0.26f, 0.6f, 0.84f, 1f);
    [Tooltip("끄면 감지 전에는 테두리도 안 보인다.\n" +
             "적(Enemy)이 붙은 오브젝트는 이 값과 상관없이 항상 안 보인다 (투명 상태로 돌아다니는 적)")]
    [SerializeField] private bool showIdleOutline = true;
    [Tooltip("테두리 진하기 (작을수록 희미함)")]
    [SerializeField, Range(0f, 1f)] private float idleOutlineAlpha = 0.2f;
    [Tooltip("테두리 두께 (게임 픽셀 = 1/64 유닛 단위. 그림 해상도나 Scale 과 상관없이 같은 굵기)")]
    [SerializeField, Min(0.1f)] private float idleOutlineThickness = 2f;
    [Tooltip("테두리가 물결처럼 흔들리는 정도 (게임 픽셀 = 1/64 유닛 단위, 0 = 안 흔들림)")]
    [SerializeField, Min(0f)] private float idleWaveAmount = 0.5f;
    [Tooltip("일렁이는 속도")]
    [SerializeField, Min(0f)] private float idleWaveSpeed = 0.5f;
    [Tooltip("테두리 밝기가 천천히 오르내리는 정도")]
    [SerializeField, Range(0f, 1f)] private float idlePulseAmount = 0.24f;
    [Tooltip("켜면 페놀프탈레인을 벽에 쓰기 전에도 파란 일렁임은 보인다 (글자는 사용 후에만 보임)")]
    [SerializeField] private bool idleBeforePhenolphthalein = true;

    [Header("글자만 있는 오브젝트 (스프라이트 없음)")]
    [Tooltip("스프라이트 없이 글자만 있을 때, 글자 자리에 흐릿한 파란 빛이 일렁인다 (글자 자체는 안 보임)")]
    [SerializeField, Range(0f, 1f)] private float idleHazeAlpha = 0.25f;
    [Tooltip("글자 영역보다 얼마나 크게 번질지 (1 = 글자 크기)")]
    [SerializeField, Min(1f)] private float idleHazePadding = 1.5f;
    [Tooltip("일렁일 때 크기가 늘었다 줄었다 하는 정도")]
    [SerializeField, Range(0f, 0.5f)] private float idleHazeWobble = 0.1f;

    [Header("감지 연출 시간")]
    [SerializeField, Min(0f)] private float colorChangeDuration = 3f;
    [SerializeField, Min(0f)] private float holdDuration = 3f;
    [SerializeField, Min(0f)] private float restoreDuration = 3f;
    [SerializeField] private bool hideUntilDetected = true;
    [Tooltip("켜면 PhenolphthaleinWall_JCY 로 페놀프탈레인을 벽에 사용한 뒤에만 눈 변형에 보인다")]
    [SerializeField] private bool requiresPhenolphthalein;

    private bool phenolphthaleinApplied;
    public bool IsPhenolphthaleinApplied => phenolphthaleinApplied;
    public bool RequiresPhenolphthalein => requiresPhenolphthalein;

    private bool hasBeenRevealed;
    /// <summary>눈 변형 파동으로 한 번이라도 완전히 드러났는지 (페놀프탈레인이 필요하면 사용 뒤에만 켜짐)</summary>
    public bool HasBeenRevealed => hasBeenRevealed;

    [Header("자식 텍스트 (TMP)")]
    [Tooltip("비워두면 자식에서 TextMeshPro를 자동으로 찾는다")]
    [SerializeField] private TMP_Text childText;

    // 숨겨진 상호작용 오브젝트: 안 보일 때는 Default, 이만큼 드러난 동안에만 Object 레이어 (상호작용 가능)
    private const float InteractableRevealAmount = 0.1f;
    private readonly List<GameObject> interactTargets = new List<GameObject>();
    private int shownLayer;
    private int hiddenLayer;

    private SpriteRenderer spriteRenderer;
    private Color restingColor;
    private Color textRestingColor;
    private float revealAmount;
    private Tween revealTween;
    private float flickerSeed;
    private SpriteRenderer[] glowLayers;
    private SpriteRenderer bodyLayer;
    private SpriteRenderer outlineLayer;
    private static Material s_glowMaterial;
    private static Material s_tintMaterial;
    private static Material s_outlineMaterial;
    private static readonly int DarkColorId = Shader.PropertyToID("_DarkColor");
    private static readonly int LightColorId = Shader.PropertyToID("_LightColor");
    private static readonly int ThicknessId = Shader.PropertyToID("_Thickness");
    private static readonly int WaveAmpId = Shader.PropertyToID("_WaveAmp");
    private static readonly int WaveSpeedId = Shader.PropertyToID("_WaveSpeed");
    private static readonly int SeedId = Shader.PropertyToID("_Seed");
    private static readonly int UVRectId = Shader.PropertyToID("_UVRect");
    private const float GamePixelsPerUnit = 64f;
    private MaterialPropertyBlock outlineBlock;

    // 글자만 있는 오브젝트용: 글자 자리에 까는 흐릿한 파란 덩어리
    private static Sprite s_hazeSprite;
    private SpriteRenderer hazeLayer;
    private Vector3 hazeCenter;
    private Vector2 hazeSize;

    // 일렁임이 따라 그릴 모양: 스프라이트가 있으면 그것, 없으면 글자 자리의 흐릿한 덩어리
    private Sprite IdleSourceSprite =>
        spriteRenderer.sprite != null ? spriteRenderer.sprite : (hazeLayer != null ? hazeLayer.sprite : null);

    private void Awake()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>(true);
        if (spriteRenderer == null)
        {
            Debug.LogWarning("[EyeWaveRevealable] SpriteRenderer 를 찾지 못했습니다.", this);
            enabled = false;
            return;
        }
        spriteRenderer.enabled = true;  
        restingColor = spriteRenderer.color;
        if (hideUntilDetected)
            restingColor.a = 0f;

        if (childText == null)
            childText = GetComponentInChildren<TMP_Text>(true);

        if (childText != null)
        {
            textRestingColor = childText.color;
            if (hideUntilDetected)
                textRestingColor.a = 0f;
        }

        // 투명 상태로 돌아다니는 적은 평소 테두리(실루엣)가 보이면 안 된다
        if (GetComponentInParent<Enemy>() != null)
            showIdleOutline = false;

        // 글자만 있는 오브젝트는 글자가 바닥/벽 타일에 가려지지 않게 본체와 같은 정렬 레이어 맨 위로 올린다
        if (childText != null && spriteRenderer.sprite == null)
        {
            Renderer textRenderer = childText.GetComponent<Renderer>();
            if (textRenderer != null)
            {
                textRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
                textRenderer.sortingOrder = spriteRenderer.sortingOrder + 3;
            }
        }

        flickerSeed = Random.value * 100f;
        CreateGlowLayers();
        if (showIdleOutline)
        {
            if (spriteRenderer.sprite == null && childText != null)
                CreateTextHaze();
            CreateOutlineLayer();
        }
        if (hideUntilDetected)
            CollectInteractTargets();
        revealAmount = 0f;
        ApplyReveal(revealAmount);
    }

    // PlayerInterecttion_JCY 는 Object 레이어의 콜라이더만 찾으므로, 상호작용이 달린 콜라이더만 레이어를 바꾼다
    private void CollectInteractTargets()
    {
        shownLayer = LayerMask.NameToLayer("Object");
        hiddenLayer = LayerMask.NameToLayer("Default");
        if (shownLayer < 0) return;

        foreach (Collider2D col in GetComponentsInChildren<Collider2D>(true))
        {
            if (col.TryGetComponent(out IObject_JCY _) || col.TryGetComponent(out IObjectDescription_JCY _))
                interactTargets.Add(col.gameObject);
        }
    }

    private void UpdateInteractLayer(float amount)
    {
        int layer = amount > InteractableRevealAmount ? shownLayer : hiddenLayer;
        foreach (GameObject target in interactTargets)
        {
            if (target != null && target.layer != layer)
                target.layer = layer;
        }
    }

    // 본체 위에 파란 흑백 그림을 덮고, 뒤에는 조금씩 크게 복사한 층을 깔아 흐릿하게 번지게 한다
    private void CreateGlowLayers()
    {
        if (s_tintMaterial == null)
        {
            Shader tintShader = Resources.Load<Shader>("NightVisionTint_JCY");
            if (tintShader != null)
                s_tintMaterial = new Material(tintShader);
            else
                Debug.LogWarning("[EyeWaveRevealable] Resources/NightVisionTint_JCY 셰이더가 없어 색 곱하기로만 파랗게 합니다.", this);
        }

        if (s_tintMaterial != null)
        {
            var bodyObject = new GameObject("NightVisionBody");
            bodyObject.transform.SetParent(spriteRenderer.transform, false);
            bodyLayer = bodyObject.AddComponent<SpriteRenderer>();
            bodyLayer.sharedMaterial = s_tintMaterial;
            bodyLayer.enabled = false;
            var block = new MaterialPropertyBlock();
            bodyLayer.GetPropertyBlock(block);
            block.SetColor(DarkColorId, nightVisionDark);
            block.SetColor(LightColorId, nightVisionLight);
            bodyLayer.SetPropertyBlock(block);
        }

        if (glowLayerScales == null || glowLayerScales.Length == 0) return;

        if (s_glowMaterial == null)
        {
            Shader shader = Resources.Load<Shader>("NightVisionGlow_JCY");
            if (shader == null)
            {
                Debug.LogWarning("[EyeWaveRevealable] Resources/NightVisionGlow_JCY 셰이더가 없어 형광 번짐을 끕니다.", this);
                return;
            }
            s_glowMaterial = new Material(shader);
        }

        glowLayers = new SpriteRenderer[glowLayerScales.Length];
        for (int i = 0; i < glowLayerScales.Length; i++)
        {
            var layerObject = new GameObject($"NightVisionGlow_{i}");
            layerObject.transform.SetParent(spriteRenderer.transform, false);
            var layer = layerObject.AddComponent<SpriteRenderer>();
            layer.sharedMaterial = s_glowMaterial;
            layer.enabled = false;
            glowLayers[i] = layer;
        }
    }

    // 감지 전에도 테두리만 희미하게 일렁이도록 맨 위에 테두리 전용 층을 하나 깐다
    private void CreateOutlineLayer()
    {
        if (s_outlineMaterial == null)
        {
            Shader shader = Resources.Load<Shader>("NightVisionOutline_JCY");
            if (shader == null)
            {
                Debug.LogWarning("[EyeWaveRevealable] Resources/NightVisionOutline_JCY 셰이더가 없어 테두리 일렁임을 끕니다.", this);
                return;
            }
            s_outlineMaterial = new Material(shader);
        }

        var outlineObject = new GameObject("NightVisionIdleOutline");
        // 글자만 있으면 흐릿한 덩어리를 따라 같이 일렁이도록 그 밑에 둔다
        Transform parent = hazeLayer != null ? hazeLayer.transform : spriteRenderer.transform;
        outlineObject.transform.SetParent(parent, false);
        outlineLayer = outlineObject.AddComponent<SpriteRenderer>();
        outlineLayer.sharedMaterial = s_outlineMaterial;
        outlineLayer.enabled = false;
        outlineBlock = new MaterialPropertyBlock();
    }

    // 스프라이트 없이 글자만 있는 오브젝트: 글자 자리에 흐릿한 파란 덩어리를 깔아 '뭔가 있다'는 느낌만 준다
    private void CreateTextHaze()
    {
        if (s_glowMaterial == null)
        {
            Shader shader = Resources.Load<Shader>("NightVisionGlow_JCY");
            if (shader == null)
            {
                Debug.LogWarning("[EyeWaveRevealable] Resources/NightVisionGlow_JCY 셰이더가 없어 글자 자리 일렁임을 끕니다.", this);
                return;
            }
            s_glowMaterial = new Material(shader);
        }

        // 글자 색이 투명이어도 글자 영역 크기는 구할 수 있다
        childText.ForceMeshUpdate();
        Bounds bounds = childText.textBounds;
        if (bounds.size.x < 0.001f || bounds.size.y < 0.001f)
        {
            Rect rect = childText.rectTransform.rect;
            bounds = new Bounds(rect.center, rect.size);
        }

        hazeCenter = new Vector3(bounds.center.x, bounds.center.y, 0f);
        hazeSize = new Vector2(bounds.size.x, bounds.size.y) * idleHazePadding;

        var hazeObject = new GameObject("NightVisionIdleHaze");
        hazeObject.transform.SetParent(childText.transform, false);
        hazeObject.transform.localPosition = hazeCenter;
        hazeObject.transform.localScale = new Vector3(hazeSize.x, hazeSize.y, 1f);
        hazeLayer = hazeObject.AddComponent<SpriteRenderer>();
        hazeLayer.sharedMaterial = s_glowMaterial;
        hazeLayer.sprite = GetHazeSprite();
        hazeLayer.enabled = false;
    }

    // 가운데는 차 있고 가장자리로 갈수록 흐려지는 둥근 그림 (1유닛 크기)
    private static Sprite GetHazeSprite()
    {
        if (s_hazeSprite != null) return s_hazeSprite;

        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "NightVisionIdleHaze",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.9f, distance));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply();

        s_hazeSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        s_hazeSprite.name = "NightVisionIdleHaze";
        return s_hazeSprite;
    }

    // 두께 / 흔들림을 셰이더에 넘긴다. 매 프레임 불러서 플레이 중 Inspector 값을 바꿔도 바로 반영된다
    private void UpdateOutlineProperties(Sprite sprite)
    {
        // 게임 픽셀(1/64 유닛) → 그림 픽셀로 바꾼다. 큰 그림을 Scale 로 줄여 써도 같은 굵기가 되도록
        Vector3 scale = outlineLayer.transform.lossyScale;
        float worldScale = Mathf.Max(0.0001f, (Mathf.Abs(scale.x) + Mathf.Abs(scale.y)) * 0.5f);
        float texelsPerGamePixel = sprite.pixelsPerUnit / GamePixelsPerUnit / worldScale;

        // 여러 그림이 든 시트에서 잘라 쓴 스프라이트면 그 칸 밖은 투명으로 보게 칸 범위를 넘긴다
        Vector4 uvRect = new Vector4(0f, 0f, 1f, 1f);
        Texture2D texture = sprite.texture;
        if (texture != null && !(sprite.packed && sprite.packingMode == SpritePackingMode.Tight))
        {
            Rect r = sprite.textureRect;
            uvRect = new Vector4(r.xMin / texture.width, r.yMin / texture.height,
                                 r.xMax / texture.width, r.yMax / texture.height);
        }

        outlineLayer.GetPropertyBlock(outlineBlock);
        outlineBlock.SetFloat(ThicknessId, idleOutlineThickness * texelsPerGamePixel);
        outlineBlock.SetFloat(WaveAmpId, idleWaveAmount * texelsPerGamePixel);
        outlineBlock.SetFloat(WaveSpeedId, idleWaveSpeed);
        outlineBlock.SetFloat(SeedId, flickerSeed);
        outlineBlock.SetVector(UVRectId, uvRect);
        outlineLayer.SetPropertyBlock(outlineBlock);
    }

    public void Reveal()
    {
        if (spriteRenderer == null) return;
        // 페놀프탈레인을 가지고만 있는 게 아니라, 벽에 실제로 사용해야 보인다
        if (requiresPhenolphthalein && !phenolphthaleinApplied)
            return;

        revealTween?.Kill();
        revealTween = TweenRevealAmount(1f, colorChangeDuration)
            .OnComplete(() =>
            {
                revealTween = DOVirtual.DelayedCall(holdDuration, () =>
                        revealTween = TweenRevealAmount(0f, restoreDuration))
                    .SetLink(gameObject);
            });
    }

    /// <summary>벽에 페놀프탈레인을 사용함 → 이후 눈 변형 파동에 텍스트가 드러난다</summary>
    public void ApplyPhenolphthalein() => phenolphthaleinApplied = true;

    public void ShowInstant()
    {
        if (spriteRenderer == null) return;
        revealTween?.Kill();
        revealAmount = 1f;
        ApplyReveal(1f);
    }

    public void FadeOut(float duration)
    {
        if (spriteRenderer == null) return;
        revealTween?.Kill();
        revealTween = TweenRevealAmount(0f, duration);
    }

    private Tween TweenRevealAmount(float target, float duration)
    {
        return DOTween.To(() => revealAmount, value =>
            {
                revealAmount = value;
                ApplyReveal(value);
                // 거의 다 드러난 순간 = 플레이어가 글자를 확인함 (퀘스트 완료 조건에서 쓴다)
                // 파동을 연달아 써서 트윈이 다시 시작돼도 걸리도록 끝(OnComplete)이 아니라 값으로 본다
                if (value >= 0.9f)
                    hasBeenRevealed = true;
            }, target, duration)
            .SetLink(gameObject);
    }

    // 보이는 동안에는 매 프레임 밝기를 흔들고 번짐을 반짝이게 한다.
    // LateUpdate: Animator 가 스프라이트를 바꾼 뒤에 번짐 층도 같은 그림으로 맞추기 위해
    private void LateUpdate()
    {
        if (spriteRenderer == null) return;

        if (revealAmount > 0f)
            ApplyReveal(revealAmount);
        else if (outlineLayer != null || hazeLayer != null)
            ApplyIdleOutline(0f, Application.isPlaying ? Time.time : 0f);
    }

    private void ApplyReveal(float amount)
    {
        float time = Application.isPlaying ? Time.time : 0f;
        float brightness = 1f;
        if (flickerStrength > 0f)
            brightness -= flickerStrength * Mathf.PerlinNoise(time * flickerSpeed, flickerSeed);

        spriteRenderer.color = Color.Lerp(restingColor, Brighten(nightVisionColor, brightness), amount);

        if (childText != null)
            childText.color = Color.Lerp(textRestingColor, Brighten(nightVisionTextColor, brightness), amount);

        ApplyGlow(amount, brightness, time);
        ApplyIdleOutline(amount, time);
        UpdateInteractLayer(amount);
    }

    // 감지 전 테두리: 감지될수록(amount → 1) 사라지고 본래 형광 연출로 넘어간다
    private void ApplyIdleOutline(float amount, float time)
    {
        if (outlineLayer == null && hazeLayer == null) return;

        // idleBeforePhenolphthalein 를 끄면 페놀프탈레인을 벽에 사용하기 전까지 일렁임도 안 보인다
        bool allowed = idleBeforePhenolphthalein || !requiresPhenolphthalein || phenolphthaleinApplied;
        float fade = 1f - amount;
        Sprite source = IdleSourceSprite;
        bool visible = allowed && fade > 0.001f && source != null;

        // 천천히 숨쉬듯 밝아졌다 어두워짐
        float pulse = 1f - idlePulseAmount * Mathf.PerlinNoise(time * 1.5f, flickerSeed + 71f);

        if (hazeLayer != null)
        {
            bool hazeVisible = visible && idleHazeAlpha > 0f;
            hazeLayer.enabled = hazeVisible;
            if (hazeVisible)
            {
                // 크기와 위치가 물결처럼 천천히 흔들린다
                float speed = Mathf.Max(0.05f, idleWaveSpeed) * 2f;
                float wobbleX = Mathf.PerlinNoise(time * speed, flickerSeed + 13f) - 0.5f;
                float wobbleY = Mathf.PerlinNoise(time * speed, flickerSeed + 29f) - 0.5f;
                Transform hazeTransform = hazeLayer.transform;
                hazeTransform.localScale = new Vector3(hazeSize.x * (1f + idleHazeWobble * 2f * wobbleX),
                                                       hazeSize.y * (1f + idleHazeWobble * 2f * wobbleY), 1f);
                hazeTransform.localPosition = hazeCenter + new Vector3(wobbleY * hazeSize.x, wobbleX * hazeSize.y, 0f) * idleHazeWobble * 0.3f;

                hazeLayer.sortingLayerID = spriteRenderer.sortingLayerID;
                hazeLayer.sortingOrder = spriteRenderer.sortingOrder + 1;
                Color hazeColor = idleOutlineColor;
                hazeColor.a = Mathf.Clamp01(idleHazeAlpha * pulse * fade);
                hazeLayer.color = hazeColor;
            }
        }

        if (outlineLayer == null) return;

        bool outlineVisible = visible && idleOutlineAlpha > 0f;
        outlineLayer.enabled = outlineVisible;
        if (!outlineVisible) return;

        outlineLayer.sprite = source;
        outlineLayer.flipX = spriteRenderer.flipX;
        outlineLayer.flipY = spriteRenderer.flipY;
        outlineLayer.sortingLayerID = spriteRenderer.sortingLayerID;
        outlineLayer.sortingOrder = spriteRenderer.sortingOrder + 2;
        UpdateOutlineProperties(source);

        Color color = idleOutlineColor;
        color.a = Mathf.Clamp01(idleOutlineAlpha * pulse * fade);
        outlineLayer.color = color;
    }

    private void ApplyGlow(float amount, float brightness, float time)
    {
        if (bodyLayer != null)
        {
            bool bodyVisible = amount > 0.001f && spriteRenderer.sprite != null;
            bodyLayer.enabled = bodyVisible;
            if (bodyVisible)
            {
                bodyLayer.sprite = spriteRenderer.sprite;
                bodyLayer.flipX = spriteRenderer.flipX;
                bodyLayer.flipY = spriteRenderer.flipY;
                bodyLayer.sortingLayerID = spriteRenderer.sortingLayerID;
                bodyLayer.sortingOrder = spriteRenderer.sortingOrder + 1;
                bodyLayer.color = new Color(brightness, brightness, brightness, amount);
            }
        }

        if (glowLayers == null) return;

        bool visible = amount > 0.001f && glowStrength > 0f && spriteRenderer.sprite != null;
        // 숨쉬듯 천천히 + 가끔 확 반짝
        float pulse = 1f - glowPulseAmount * (0.5f + 0.5f * Mathf.Sin(time * glowPulseSpeed + flickerSeed));
        float twinkle = Mathf.InverseLerp(0.62f, 0.9f, Mathf.PerlinNoise(time * sparkleSpeed, flickerSeed + 37f));
        float glowFactor = glowStrength * amount * (pulse * brightness + twinkle * sparkleFlash);

        Sprite sprite = spriteRenderer.sprite;
        Vector3 center = sprite != null ? sprite.bounds.center : Vector3.zero;
        if (spriteRenderer.flipX) center.x = -center.x;
        if (spriteRenderer.flipY) center.y = -center.y;

        for (int i = 0; i < glowLayers.Length; i++)
        {
            SpriteRenderer layer = glowLayers[i];
            if (layer == null) continue;
            layer.enabled = visible;
            if (!visible) continue;

            float scale = glowLayerScales[i];
            // 피벗이 가운데가 아니어도 번짐이 그림 중심에 맞도록 위치를 보정
            layer.transform.localScale = new Vector3(scale, scale, 1f);
            layer.transform.localPosition = center * (1f - scale);
            layer.sprite = sprite;
            layer.flipX = spriteRenderer.flipX;
            layer.flipY = spriteRenderer.flipY;
            layer.sortingLayerID = spriteRenderer.sortingLayerID;
            // 본체 뒤에 깔아서 그림 디테일은 살리고 테두리 밖으로만 빛이 번지게
            layer.sortingOrder = spriteRenderer.sortingOrder - 1;

            float layerAlpha = glowLayerAlphas != null && i < glowLayerAlphas.Length ? glowLayerAlphas[i] : 0.3f;
            Color color = glowColor;
            color.a = Mathf.Clamp01(layerAlpha * glowFactor);
            layer.color = color;
        }
    }

    private static Color Brighten(Color color, float brightness)
    {
        return new Color(color.r * brightness, color.g * brightness, color.b * brightness, color.a);
    }

    private void OnDestroy() => revealTween?.Kill();
}

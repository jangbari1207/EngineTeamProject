using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 오른쪽 위 눈 HUD (eye-hud-compact.aseprite 사용).
/// 레이어: 눈 프레임 / 눈 사진 / 기력(빨간 십자가) / 덩굴
/// - 눈 사진 자리에는 eye-only-20px.aseprite 를 넣는다. 태그(0 - Normal, 1 - Bloodshot, 2 - Blood-filled) 하나가
///   변형 단계 하나이고, 눈이 변형될수록 다음 태그의 깜빡임 애니메이션으로 바뀐다 (마지막 태그 이후는 마지막 태그 유지)
/// - 기력 : 현재 기력 비율만큼 십자가의 빨간색이 아래에서부터 차 있다 (줄어들면 위에서부터 빠지고, 수면이 살짝 출렁인다)
///          평상시에도 진한 색 물결 무늬가 흘러가며 일렁이고, 기력이 줄어드는 중이거나 적을수록 더 심해진다 (HudLiquidFill_JCY 셰이더)
///          '흔들림 방식' 을 물결로 바꾸면 수면이 위아래로 출렁이고 기울며 경계가 물결친다 (HudLiquidWave_JCY 셰이더)
/// - 다이아 : 변형 단계만큼 채워짐 (0단계 = 모두 빈 칸)
/// 캔버스 아래 빈 오브젝트에 붙이고 컴포넌트 ⋮ 메뉴의 "HUD 만들기 (다시 만들기)" 를 누르면 자식 UI를 만든다.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class OrganHudPanel_JCY : MonoBehaviour
{
    private const string AsepritePath = "Assets/JCY/02 Sprite/eye-hud-compact.aseprite";
    private const string EyeAsepritePath = "Assets/JCY/02 Sprite/eye-only-20px.aseprite";
    private const string FrameLayer = "눈 프레임";
    private const string EyeLayer = "눈 사진";
    private const string StaminaLayer = "기력";
    private const string VineLayer = "덩굴";

    // 다이아 안쪽 빈칸(5x5)의 왼쪽 위 좌표 (aseprite 캔버스 기준, 원점 왼쪽 위, 단위 픽셀)
    private static readonly Vector2Int[] DiamondInnerPos = { new Vector2Int(64, 48), new Vector2Int(73, 48) };
    private const int DiamondInnerSize = 5;

    [Header("대상 장기 (비우면 씬의 Eye_JCY를 찾음)")]
    [SerializeField] private IOrgansEffects_JCY organ;

    [Header("배치 (바꾸면 HUD 다시 만들기)")]
    [Tooltip("aseprite 픽셀 1칸 = UI 몇 칸 (캔버스 기준 해상도 1920x1080 기준). 픽셀이 고르게 보이려면 정수 권장")]
    [SerializeField, Min(0.1f)] private float pixelScale = 4f;
    [Tooltip("화면 오른쪽 위에서 떨어진 거리")]
    [SerializeField] private Vector2 margin = new Vector2(40f, 40f);

    [Header("색")]
    [Tooltip("기력이 빠진 부분(빈 십자가) 색")]
    [SerializeField] private Color staminaEmptyColor = new Color(0.18f, 0.16f, 0.2f, 1f);
    [Tooltip("변형 단계 다이아 채우는 색")]
    [SerializeField] private Color diamondFilledColor = new Color(0.78f, 0.09f, 0.23f, 1f);
    [Tooltip("체크하면 기력 게이지를 픽셀 한 줄 단위로 줄인다 (도트 느낌 유지)")]
    [SerializeField] private bool snapStaminaToPixels = true;

    [Header("기력 출렁임 (기력이 줄어들 때마다 수면이 잠깐 출렁인다)")]
    [SerializeField] private bool staminaSlosh = true;
    [Tooltip("출렁이는 높이 (픽셀 줄 수). 1~2 정도가 '살짝'")]
    [SerializeField, Min(0f)] private float sloshAmplitude = 1.5f;
    [Tooltip("초당 출렁이는 횟수")]
    [SerializeField, Min(0.1f)] private float sloshFrequency = 3f;
    [Tooltip("클수록 빨리 잦아든다")]
    [SerializeField, Min(0.1f)] private float sloshDamping = 3f;

    [Header("기력 일렁임 (평상시에도 진한 색 무늬가 흘러가며 흔들거림)")]
    [SerializeField] private bool staminaShimmer = true;
    [Tooltip("비우면 Resources/HudLiquidFill_JCY 셰이더를 사용")]
    [SerializeField] private Shader shimmerShader;
    [Tooltip("진한 물결 색 (a = 최대 진하기)")]
    [SerializeField] private Color shimmerDarkColor = new Color(0.32f, 0.02f, 0.07f, 0.85f);
    [Tooltip("밝은 반짝임 색 (a = 최대 진하기)")]
    [SerializeField] private Color shimmerLightColor = new Color(1f, 0.55f, 0.55f, 0.5f);
    [Tooltip("평상시 세기 (0~1)")]
    [SerializeField, Range(0f, 1f)] private float shimmerIdle = 0.35f;
    [Tooltip("기력이 줄어드는 동안 더해지는 세기")]
    [SerializeField, Range(0f, 1f)] private float shimmerDrainBoost = 0.4f;
    [Tooltip("기력이 적을수록 더해지는 세기 (기력 0일 때 최대)")]
    [SerializeField, Range(0f, 1f)] private float shimmerLowStaminaBoost = 0.3f;
    [Tooltip("평상시 흐르는 속도")]
    [SerializeField, Min(0f)] private float shimmerSpeed = 0.8f;
    [Tooltip("세기 1일 때 속도가 몇 배 더 빨라지는지")]
    [SerializeField, Min(0f)] private float shimmerSpeedBoost = 2.5f;
    [Tooltip("기력이 안 줄어들면 '줄어드는 중' 세기가 초당 얼마나 빠지는지")]
    [SerializeField, Min(0.01f)] private float shimmerDrainFade = 0.8f;
    [Tooltip("무늬 갱신 횟수 (초당). 낮을수록 도트 애니메이션처럼 끊겨 보임. 0 = 매 프레임")]
    [SerializeField, Min(0f)] private float shimmerFps = 12f;

    public enum ShakeMode
    {
        [InspectorName("기존 (줄어들 때 출렁 + 일렁임)")] Classic,
        [InspectorName("물결 (수면이 파도처럼 일렁임)")] Wave,
    }

    [Header("흔들림 방식 (플레이 중에 바꿔도 바로 적용)")]
    [Tooltip("기존 = 위의 '기력 출렁임 / 일렁임' 그대로.\n물결 = 수면이 위아래로 출렁이고, 기울고, 경계가 물결친다 (아래 '물결 모드' 값 사용)")]
    [SerializeField] private ShakeMode shakeMode = ShakeMode.Classic;

    [Header("물결 모드 (흔들림 방식 = 물결 일 때만 사용)")]
    [Tooltip("비우면 Resources/HudLiquidWave_JCY 셰이더를 사용")]
    [SerializeField] private Shader waveShader;
    [Tooltip("전체 세기 배율 (0 = 잔잔함)")]
    [SerializeField, Range(0f, 3f)] private float waveStrength = 1f;
    [Tooltip("전체 속도 배율")]
    [SerializeField, Range(0f, 4f)] private float waveSpeed = 1f;
    [Tooltip("위아래 출렁임 높이 (픽셀 줄 수)")]
    [SerializeField, Min(0f)] private float waveBobRows = 0.8f;
    [Tooltip("기울기 : 수면 양 끝이 위아래로 움직이는 정도 (픽셀 줄 수)")]
    [SerializeField, Min(0f)] private float waveTiltRows = 1f;
    [Tooltip("수면 경계 물결 높이 (픽셀 줄 수)")]
    [SerializeField, Min(0f)] private float waveRippleRows = 0.8f;
    [Tooltip("가로 폭 안에 들어가는 물결 개수")]
    [SerializeField, Min(0.1f)] private float waveRippleCount = 1.5f;
    [Tooltip("기력이 줄어든 순간 세기가 몇 배까지 더해지는지 (0 = 줄어들어도 그대로)")]
    [SerializeField, Min(0f)] private float waveDrainBoost = 1.5f;
    [Tooltip("줄어들 때 더해진 세기가 잦아드는 빠르기 (클수록 빨리)")]
    [SerializeField, Min(0.1f)] private float waveDrainDamping = 2f;
    [Tooltip("수면 바로 아래 밝은 줄 색 (a = 진하기, 0 이면 줄 없음)")]
    [SerializeField] private Color waveSurfaceColor = new Color(1f, 0.6f, 0.6f, 0.6f);
    [Tooltip("물결 갱신 횟수 (초당). 낮을수록 도트 애니메이션처럼 끊겨 보임. 0 = 매 프레임")]
    [SerializeField, Min(0f)] private float waveFps = 0f;
    [Tooltip("체크하면 HUD 전체도 위아래로 살짝 떠다니고 기울어진다")]
    [SerializeField] private bool waveMoveWholeHud = false;
    [Tooltip("HUD 전체 위아래 움직임 (aseprite 픽셀 단위)")]
    [SerializeField, Min(0f)] private float waveHudBobPixels = 1f;
    [Tooltip("HUD 전체 기울기 (도)")]
    [SerializeField, Min(0f)] private float waveHudTiltDegrees = 1.5f;

    [Header("생성된 UI (자동으로 채워짐)")]
    [SerializeField] private OrganHudIcon_JCY eyeIcon;
    [SerializeField] private Image staminaFill;
    [SerializeField] private Image[] diamonds;

    private int shownDegree = -1;
    private float shownStaminaLevel = -1f;   // 마지막으로 표시한 기력 높이 (출렁임 제외)
    private float sloshTime = -1f;           // 출렁임 시작 후 지난 시간 (음수 = 출렁이지 않음)

    private Material shimmerMaterial;
    private float lastStamina = -1f;
    private float drainAmount;               // 0~1, 기력이 줄어드는 중일수록 1
    private float shimmerPhase;
    private float shimmerStepTimer;

    // 물결 모드
    private ShakeMode appliedMode = ShakeMode.Classic; // 지금 실제로 적용된 방식
    private Material baseFillMaterial;       // 기존 모드로 돌아갈 때 쓸 원래 머티리얼
    private Material waveMaterial;
    private float waveTime;
    private float waveExcite;                // 0~1, 기력이 줄어든 직후일수록 1
    private float waveShownRatio = -1f;
    private float waveStepTimer;
    private bool hudMoved;
    private Vector2 hudBasePosition;
    private Quaternion hudBaseRotation;

    private static readonly int SpriteUVId = Shader.PropertyToID("_SpriteUV");
    private static readonly int SpriteSizeId = Shader.PropertyToID("_SpriteSize");
    private static readonly int FillLevelId = Shader.PropertyToID("_FillLevel");
    private static readonly int MinRowsId = Shader.PropertyToID("_MinRows");
    private static readonly int BobId = Shader.PropertyToID("_Bob");
    private static readonly int TiltId = Shader.PropertyToID("_Tilt");
    private static readonly int RippleAmpId = Shader.PropertyToID("_RippleAmp");
    private static readonly int RippleCountId = Shader.PropertyToID("_RippleCount");
    private static readonly int RipplePhaseId = Shader.PropertyToID("_RipplePhase");
    private static readonly int SnapId = Shader.PropertyToID("_Snap");
    private static readonly int SurfaceColorId = Shader.PropertyToID("_SurfaceColor");

    private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
    private static readonly int PhaseId = Shader.PropertyToID("_Phase");
    private static readonly int TexSizeId = Shader.PropertyToID("_TexSize");
    private static readonly int DarkColorId = Shader.PropertyToID("_DarkColor");
    private static readonly int LightColorId = Shader.PropertyToID("_LightColor");
    private static Sprite diamondSprite;

    private void Awake()
    {
        if (organ == null)
            organ = FindFirstObjectByType<Eye_JCY>();

        if (eyeIcon == null)
            Debug.LogWarning($"{name}: HUD가 아직 만들어지지 않았습니다. 컴포넌트 ⋮ 메뉴의 'HUD 만들기 (다시 만들기)'를 눌러주세요.", this);
        else
            eyeIcon.SetOrgan(organ);

        if (diamonds != null)
        {
            Sprite sprite = GetDiamondSprite();
            foreach (Image diamond in diamonds)
            {
                if (diamond == null) continue;
                diamond.sprite = sprite;
                diamond.color = diamondFilledColor;
                diamond.enabled = false;
            }
        }

        if (staminaFill != null)
            baseFillMaterial = staminaFill.material == staminaFill.defaultMaterial ? null : staminaFill.material;

        SetupShimmer();

        if (shakeMode != appliedMode)
            ApplyShakeMode();
    }

    private void OnDisable()
    {
        RestoreHudTransform();
    }

    private void OnDestroy()
    {
        if (shimmerMaterial != null)
            Destroy(shimmerMaterial);
        if (waveMaterial != null)
            Destroy(waveMaterial);
    }

    // 기력 채움 이미지에 일렁임 셰이더 머티리얼을 씌운다 (런타임에만, 씬 데이터는 그대로)
    private void SetupShimmer()
    {
        if (!staminaShimmer || staminaFill == null)
            return;

        Shader shader = shimmerShader != null ? shimmerShader : Resources.Load<Shader>("HudLiquidFill_JCY");
        if (shader == null || !shader.isSupported)
        {
            Debug.LogWarning($"{name}: 기력 일렁임 셰이더(HudLiquidFill_JCY)를 찾지 못했거나 지원되지 않아 일렁임 없이 표시합니다.", this);
            return;
        }

        shimmerMaterial = new Material(shader) { name = "HudLiquidFill (Instance)" };
        staminaFill.material = shimmerMaterial;
        ApplyShimmer(shimmerMaterial, 0f);
    }

    private void UpdateShimmer() => UpdateShimmer(shimmerMaterial);

    private void UpdateShimmer(Material target)
    {
        if (target == null)
            return;

        float dt = Time.deltaTime;
        float stamina = organ.Stamina;

        // 기력이 줄어드는 중이면 빠르게 세지고, 멈추면 천천히 잦아든다
        bool draining = lastStamina >= 0f && stamina < lastStamina - 0.0001f;
        lastStamina = stamina;
        drainAmount = draining
            ? Mathf.MoveTowards(drainAmount, 1f, dt * 4f)
            : Mathf.MoveTowards(drainAmount, 0f, dt * shimmerDrainFade);

        float ratio = Mathf.Clamp01(stamina / organ.MaxStamina);
        float intensity = Mathf.Clamp01(shimmerIdle + drainAmount * shimmerDrainBoost + (1f - ratio) * shimmerLowStaminaBoost);

        shimmerPhase += dt * shimmerSpeed * (1f + intensity * shimmerSpeedBoost);

        // 도트 느낌: 정해진 간격으로만 무늬 갱신
        if (shimmerFps > 0f)
        {
            shimmerStepTimer += dt;
            if (shimmerStepTimer < 1f / shimmerFps)
                return;
            shimmerStepTimer %= 1f / shimmerFps;
        }

        ApplyShimmer(target, intensity);
    }

    private void ApplyShimmer(Material target, float intensity)
    {
        target.SetFloat(IntensityId, intensity);
        target.SetFloat(PhaseId, shimmerPhase);
        target.SetColor(DarkColorId, shimmerDarkColor);
        target.SetColor(LightColorId, shimmerLightColor);

        Texture texture = staminaFill.sprite != null ? staminaFill.sprite.texture : null;
        if (texture != null)
            target.SetVector(TexSizeId, new Vector4(texture.width, texture.height, 0f, 0f));
    }

    private void Update()
    {
        if (organ == null)
            return;

        int degree = organ.CurrentDegree;
        if (degree != shownDegree)
        {
            shownDegree = degree;
            RefreshDiamonds(degree);
        }

        if (shakeMode != appliedMode)
            ApplyShakeMode();

        if (staminaFill != null && organ.MaxStamina > 0f)
        {
            if (appliedMode == ShakeMode.Wave && waveMaterial != null)
            {
                UpdateWave();
            }
            else
            {
                UpdateStaminaFill();
                UpdateShimmer();
            }
        }
    }

    // ───────────────────────── 물결 모드 ─────────────────────────

    // 흔들림 방식을 바꾼다. 기존 모드로 돌아가면 기존 머티리얼 / 위치를 그대로 되돌린다.
    private void ApplyShakeMode()
    {
        appliedMode = shakeMode;

        // 두 모드가 서로의 상태를 이어받지 않도록 초기화
        shownStaminaLevel = -1f;
        sloshTime = -1f;
        waveShownRatio = -1f;
        waveExcite = 0f;
        waveStepTimer = 0f;
        RestoreHudTransform();

        if (staminaFill == null)
            return;

        if (appliedMode == ShakeMode.Wave)
        {
            SetupWave();
            if (waveMaterial != null)
                staminaFill.material = waveMaterial;
        }
        else
        {
            staminaFill.material = shimmerMaterial != null ? shimmerMaterial : baseFillMaterial;
        }
    }

    private void SetupWave()
    {
        if (waveMaterial != null)
            return;

        Shader shader = waveShader != null ? waveShader : Resources.Load<Shader>("HudLiquidWave_JCY");
        if (shader == null || !shader.isSupported)
        {
            Debug.LogWarning($"{name}: 물결 셰이더(HudLiquidWave_JCY)를 찾지 못했거나 지원되지 않아 기존 흔들림으로 표시합니다.", this);
            return;
        }

        waveMaterial = new Material(shader) { name = "HudLiquidWave (Instance)" };
        ApplyShimmer(waveMaterial, 0f);
    }

    private void UpdateWave()
    {
        float dt = Time.deltaTime;
        float rows = staminaFill.sprite != null ? staminaFill.sprite.rect.height : 100f;
        bool snap = snapStaminaToPixels && staminaFill.sprite != null;

        float ratio = Mathf.Clamp01(organ.Stamina / organ.MaxStamina);
        if (snap)
            ratio = Mathf.Ceil(ratio * rows) / rows; // 조금이라도 남아 있으면 한 줄은 보이게

        // 보이는 높이가 줄어든 순간 크게 출렁이고, 천천히 잦아든다
        if (waveShownRatio >= 0f && ratio < waveShownRatio - 0.0001f)
            waveExcite = 1f;
        waveShownRatio = ratio;
        waveExcite *= Mathf.Exp(-waveDrainDamping * dt);

        float energy = waveStrength * (1f + waveExcite * waveDrainBoost);
        waveTime += dt * waveSpeed * (1f + waveExcite * 0.8f); // 출렁일 때는 조금 더 빨리

        // 일렁임 무늬는 기존과 같은 계산을 쓴다 (staminaShimmer 가 꺼져 있으면 무늬 없음)
        if (staminaShimmer)
            UpdateShimmer(waveMaterial);

        if (waveFps > 0f)
        {
            waveStepTimer += dt;
            if (waveStepTimer < 1f / waveFps)
                return;
            waveStepTimer %= 1f / waveFps;
        }

        // 서로 어긋난 주기의 사인파를 겹쳐서 규칙적이지 않게
        float t = waveTime;
        float bob = Mathf.Sin(t * 2.3f) * 0.7f + Mathf.Sin(t * 3.7f + 1.1f) * 0.3f;
        float tilt = Mathf.Sin(t * 1.7f + 0.6f) * 0.75f + Mathf.Sin(t * 2.9f + 2.4f) * 0.25f;

        staminaFill.fillAmount = 1f; // 자르는 건 셰이더가 한다

        Material m = waveMaterial;
        Sprite sprite = staminaFill.sprite;
        if (sprite != null)
        {
            m.SetVector(SpriteUVId, UnityEngine.Sprites.DataUtility.GetOuterUV(sprite));
            m.SetVector(SpriteSizeId, new Vector4(sprite.rect.width, sprite.rect.height, 0f, 0f));
        }

        bool empty = ratio <= 0f;
        m.SetFloat(FillLevelId, empty ? -10000f : ratio * rows);
        m.SetFloat(MinRowsId, empty ? -10000f : 1f);          // 출렁여도 남은 기력이 사라져 보이지 않게
        m.SetFloat(BobId, bob * waveBobRows * energy);
        m.SetFloat(TiltId, tilt * waveTiltRows * energy);
        m.SetFloat(RippleAmpId, waveRippleRows * energy);
        m.SetFloat(RippleCountId, waveRippleCount);
        m.SetFloat(RipplePhaseId, t * 3.1f);
        m.SetFloat(SnapId, snap ? 1f : 0f);
        m.SetColor(SurfaceColorId, waveSurfaceColor);

        if (waveMoveWholeHud)
            MoveHud(t, energy);
        else
            RestoreHudTransform();
    }

    // HUD 전체를 가운데 기준으로 살짝 띄우고 기울인다
    private void MoveHud(float t, float energy)
    {
        RectTransform rect = (RectTransform)transform;
        if (!hudMoved)
        {
            hudBasePosition = rect.anchoredPosition;
            hudBaseRotation = rect.localRotation;
            hudMoved = true;
        }

        float bob = (Mathf.Sin(t * 1.3f) * 0.8f + Mathf.Sin(t * 2.1f + 0.9f) * 0.2f) * waveHudBobPixels * pixelScale * energy;
        float angle = (Mathf.Sin(t * 1.1f + 0.4f) * 0.8f + Mathf.Sin(t * 1.9f + 2.2f) * 0.2f) * waveHudTiltDegrees * energy;

        // pivot(오른쪽 위)이 아니라 HUD 가운데를 기준으로 돌도록 위치를 보정
        Quaternion spin = Quaternion.Euler(0f, 0f, angle);
        Vector2 center = (new Vector2(0.5f, 0.5f) - rect.pivot) * rect.rect.size;
        Vector3 shift = Vector3.Scale(rect.localScale, (Vector3)center - spin * (Vector3)center);
        Vector2 correction = hudBaseRotation * shift;

        rect.localRotation = hudBaseRotation * spin;
        rect.anchoredPosition = hudBasePosition + correction + new Vector2(0f, bob);
    }

    private void RestoreHudTransform()
    {
        if (!hudMoved)
            return;

        RectTransform rect = (RectTransform)transform;
        rect.anchoredPosition = hudBasePosition;
        rect.localRotation = hudBaseRotation;
        hudMoved = false;
    }

    private void UpdateStaminaFill()
    {
        float ratio = Mathf.Clamp01(organ.Stamina / organ.MaxStamina);
        bool snap = snapStaminaToPixels && staminaFill.sprite != null;
        float rows = staminaFill.sprite != null ? staminaFill.sprite.rect.height : 100f;
        if (snap)
            ratio = Mathf.Ceil(ratio * rows) / rows; // 조금이라도 남아 있으면 한 줄은 보이게

        // 보이는 높이가 줄어든 순간 출렁임 시작 (처음 표시 / 늘어날 때는 출렁이지 않음)
        if (staminaSlosh && shownStaminaLevel >= 0f && ratio < shownStaminaLevel - 0.0001f)
            sloshTime = 0f;
        shownStaminaLevel = ratio;

        float level = ratio;
        if (sloshTime >= 0f && ratio > 0f)
        {
            sloshTime += Time.deltaTime;
            float envelope = Mathf.Exp(-sloshDamping * sloshTime);
            if (envelope < 0.05f)
            {
                sloshTime = -1f; // 충분히 잦아들면 종료
            }
            else
            {
                // 먼저 아래로 출렁였다가 위아래로 점점 작게 흔들리며 원래 높이로 돌아온다
                float offsetRows = -sloshAmplitude * envelope * Mathf.Sin(2f * Mathf.PI * sloshFrequency * sloshTime);
                if (snap)
                    offsetRows = Mathf.Round(offsetRows);
                level = Mathf.Clamp01(ratio + offsetRows / rows);
                if (level <= 0f)
                    level = 1f / rows; // 출렁여도 남은 기력이 사라져 보이지 않게
            }
        }
        else if (ratio <= 0f)
        {
            sloshTime = -1f;
        }

        staminaFill.fillAmount = level;
    }

    private void RefreshDiamonds(int degree)
    {
        if (diamonds == null)
            return;

        for (int i = 0; i < diamonds.Length; i++)
        {
            if (diamonds[i] != null)
                diamonds[i].enabled = i < degree;
        }
    }

    // 다이아 안쪽 채우기용 5x5 마름모 스프라이트 (런타임 생성)
    private static Sprite GetDiamondSprite()
    {
        if (diamondSprite != null)
            return diamondSprite;

        Texture2D texture = new Texture2D(DiamondInnerSize, DiamondInnerSize, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "HudDiamondFill"
        };
        int c = DiamondInnerSize / 2;
        for (int y = 0; y < DiamondInnerSize; y++)
        for (int x = 0; x < DiamondInnerSize; x++)
            texture.SetPixel(x, y, Mathf.Abs(x - c) + Mathf.Abs(y - c) <= c ? Color.white : Color.clear);
        texture.Apply();

        diamondSprite = Sprite.Create(texture, new Rect(0, 0, DiamondInnerSize, DiamondInnerSize), new Vector2(0.5f, 0.5f), 100f);
        diamondSprite.name = "HudDiamondFill";
        return diamondSprite;
    }

#if UNITY_EDITOR
    // 컴포넌트를 처음 붙이면 HUD를 만든다
    private void Reset()
    {
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null)
                BuildHud();
        };
    }

    [ContextMenu("HUD 만들기 (다시 만들기)")]
    private void BuildHud()
    {
        if (!PrepareAsepriteImport())
            return;

        if (!AsepriteHudUtil_JCY.ReadInfo(AsepritePath, out Vector2 canvasSize, out _, out _))
            return;

        if (!LoadEyeStages(out OrganHudIcon_JCY.Stage[] eyeStages))
            return;

        Dictionary<string, List<Sprite>> layers = LoadLayerSprites();
        Sprite frameSprite = FirstSprite(layers, FrameLayer);
        Sprite staminaSprite = FirstSprite(layers, StaminaLayer);
        Sprite vineSprite = FirstSprite(layers, VineLayer);
        List<Sprite> eyeFrames = GetLayer(layers, EyeLayer);

        if (frameSprite == null || staminaSprite == null || eyeFrames == null || eyeFrames.Count == 0)
        {
            Debug.LogError($"[OrganHudPanel_JCY] {AsepritePath} 에서 레이어 스프라이트를 찾지 못했습니다. " +
                           $"레이어 이름({FrameLayer}, {EyeLayer}, {StaminaLayer}, {VineLayer})을 확인하세요. " +
                           $"찾은 레이어: {string.Join(", ", layers.Keys)}", this);
            return;
        }

        UnityEditor.Undo.RegisterFullObjectHierarchyUndo(gameObject, "Build Organ HUD");

        // 이전에 만든 자식 정리
        for (int i = transform.childCount - 1; i >= 0; i--)
            UnityEditor.Undo.DestroyObjectImmediate(transform.GetChild(i).gameObject);

        // 루트: 화면 오른쪽 위 고정
        RectTransform root = (RectTransform)transform;
        root.anchorMin = root.anchorMax = new Vector2(1f, 1f);
        root.pivot = new Vector2(1f, 1f);
        root.anchoredPosition = new Vector2(-margin.x, -margin.y);
        root.sizeDelta = canvasSize * pixelScale;
        root.localScale = Vector3.one;

        // aseprite 레이어 순서 그대로 (아래 → 위)
        CreateLayerImage("Frame", frameSprite, canvasSize);

        // 기존 눈 사진 자리(위치/크기)에 eye-only-20px 눈을 맞춰 넣는다
        Image eyeImage = CreateLayerImage("Eye", eyeFrames[0], canvasSize);
        eyeImage.preserveAspect = true;
        eyeIcon = eyeImage.gameObject.AddComponent<OrganHudIcon_JCY>();
        eyeIcon.SetStagesEditor(eyeStages);

        Image staminaBack = CreateLayerImage("StaminaBack", staminaSprite, canvasSize);
        staminaBack.color = staminaEmptyColor;

        staminaFill = CreateLayerImage("StaminaFill", staminaSprite, canvasSize);
        staminaFill.type = Image.Type.Filled;
        staminaFill.fillMethod = Image.FillMethod.Vertical;
        staminaFill.fillOrigin = (int)Image.OriginVertical.Bottom;
        staminaFill.fillAmount = 1f;

        if (vineSprite != null)
            CreateLayerImage("Vine", vineSprite, canvasSize);

        diamonds = new Image[DiamondInnerPos.Length];
        for (int i = 0; i < DiamondInnerPos.Length; i++)
        {
            diamonds[i] = CreateImage($"Diamond_{i}", null, DiamondInnerPos[i], new Vector2(DiamondInnerSize, DiamondInnerSize));
            diamonds[i].color = diamondFilledColor;
            diamonds[i].enabled = false; // 플레이 중 변형 단계만큼 켜짐
        }

        UnityEditor.EditorUtility.SetDirty(this);
        Debug.Log($"[OrganHudPanel_JCY] HUD 생성 완료 (캔버스 {canvasSize.x}x{canvasSize.y}, 배율 {pixelScale})", this);
    }

    // 레이어를 따로 쓰려면 aseprite 를 '레이어별' 로 임포트해야 한다. 아니면 설정을 바꾸고 다시 임포트.
    private bool PrepareAsepriteImport()
    {
        var importer = UnityEditor.AssetImporter.GetAtPath(AsepritePath) as UnityEditor.U2D.Aseprite.AsepriteImporter;
        if (importer == null)
        {
            Debug.LogError($"[OrganHudPanel_JCY] aseprite 파일을 찾지 못했습니다: {AsepritePath}", this);
            return false;
        }

        bool changed = false;
        if (importer.layerImportMode != UnityEditor.U2D.Aseprite.LayerImportModes.IndividualLayers)
        {
            importer.layerImportMode = UnityEditor.U2D.Aseprite.LayerImportModes.IndividualLayers;
            changed = true;
        }
        // 스프라이트 pivot 으로 캔버스 위치를 계산하므로 캔버스 기준 / 아래 가운데로 고정
        if (importer.pivotSpace != UnityEditor.U2D.Aseprite.PivotSpaces.Canvas)
        {
            importer.pivotSpace = UnityEditor.U2D.Aseprite.PivotSpaces.Canvas;
            changed = true;
        }
        if (importer.pivotAlignment != SpriteAlignment.BottomCenter)
        {
            importer.pivotAlignment = SpriteAlignment.BottomCenter;
            changed = true;
        }

        if (changed)
        {
            Debug.Log($"[OrganHudPanel_JCY] {AsepritePath} 를 레이어별(Individual Layers) 임포트로 변경합니다.", this);
            // 이 세 설정은 임포터가 스스로 Dirty 표시를 안 해서, 직접 해줘야 meta 에 저장되고 다시 임포트된다
            UnityEditor.EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
        }

        if (importer.layerImportMode != UnityEditor.U2D.Aseprite.LayerImportModes.IndividualLayers)
        {
            Debug.LogError($"[OrganHudPanel_JCY] {AsepritePath} 임포트 설정 변경에 실패했습니다. " +
                           "파일을 선택해서 Inspector 의 Layer Import Mode 를 'Individual Layers' 로 바꾸고 Apply 한 뒤 다시 시도하세요.", this);
            return false;
        }
        return true;
    }

    // eye-only-20px.aseprite 를 태그별 단계로 나눈다. 태그가 없으면 전체 프레임을 단계 하나로 쓴다.
    private bool LoadEyeStages(out OrganHudIcon_JCY.Stage[] stages)
    {
        stages = null;
        if (!AsepriteHudUtil_JCY.ReadInfo(EyeAsepritePath, out _, out float[] durations, out List<AsepriteHudUtil_JCY.Tag> tags))
            return false;

        SortedList<int, Sprite> frames = AsepriteHudUtil_JCY.LoadFrameSprites(EyeAsepritePath);
        if (frames.Count == 0)
            return false;

        if (tags.Count == 0)
            tags.Add(new AsepriteHudUtil_JCY.Tag { name = "All", from = 0, to = durations.Length - 1 });

        var result = new List<OrganHudIcon_JCY.Stage>();
        foreach (AsepriteHudUtil_JCY.Tag tag in tags)
        {
            OrganHudIcon_JCY.Stage stage = AsepriteHudUtil_JCY.BuildAnim(frames, durations, tag.from, tag.to);
            if (stage != null)
                result.Add(stage);
        }

        if (result.Count == 0)
        {
            Debug.LogError($"[OrganHudPanel_JCY] {EyeAsepritePath} 의 태그에 맞는 프레임이 없습니다.", this);
            return false;
        }

        stages = result.ToArray();
        return true;
    }

    // "기력_Frame_2" → 레이어 "기력" 의 2번 프레임. 프레임이 1개뿐이면 이름이 레이어 이름 그대로.
    private static Dictionary<string, List<Sprite>> LoadLayerSprites()
    {
        var sorted = new SortedDictionary<string, SortedList<int, Sprite>>();
        foreach (Object asset in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(AsepritePath))
        {
            if (!(asset is Sprite sprite))
                continue;

            string layerName = sprite.name;
            int frame = 0;
            int mark = sprite.name.LastIndexOf("_Frame_", System.StringComparison.Ordinal);
            if (mark >= 0 && int.TryParse(sprite.name.Substring(mark + 7), out int parsed))
            {
                layerName = sprite.name.Substring(0, mark);
                frame = parsed;
            }

            if (!sorted.TryGetValue(layerName, out SortedList<int, Sprite> frames))
                sorted[layerName] = frames = new SortedList<int, Sprite>();
            frames[frame] = sprite;
        }

        var result = new Dictionary<string, List<Sprite>>();
        foreach (var pair in sorted)
            result[pair.Key] = new List<Sprite>(pair.Value.Values);
        return result;
    }

    private static Sprite FirstSprite(Dictionary<string, List<Sprite>> layers, string layerName)
    {
        List<Sprite> frames = GetLayer(layers, layerName);
        return frames != null && frames.Count > 0 ? frames[0] : null;
    }

    // aseprite 임포터가 한글 레이어 이름(UTF-8)을 바이트 그대로 글자로 읽어서 "기력" → "ê¸°ë ¥" 처럼 깨진 이름이 된다.
    // 원래 이름과 깨진 이름 둘 다로 찾는다.
    private static List<Sprite> GetLayer(Dictionary<string, List<Sprite>> layers, string layerName)
    {
        if (layers.TryGetValue(layerName, out List<Sprite> frames))
            return frames;
        if (layers.TryGetValue(ToImporterName(layerName), out frames))
            return frames;
        return null;
    }

    private static string ToImporterName(string name)
    {
        byte[] utf8 = System.Text.Encoding.UTF8.GetBytes(name);
        char[] chars = new char[utf8.Length];
        for (int i = 0; i < utf8.Length; i++)
            chars[i] = (char)utf8[i];
        return new string(chars);
    }

    // 레이어 스프라이트를 aseprite 캔버스의 원래 위치에 배치
    // (캔버스 기준 pivot = 캔버스 아래 가운데 - 스프라이트 왼쪽 아래 위치)
    private Image CreateLayerImage(string objectName, Sprite sprite, Vector2 canvasSize)
    {
        Vector2 bottomLeft = new Vector2(canvasSize.x * 0.5f, 0f) - sprite.pivot;
        Vector2 size = sprite.rect.size;
        Vector2 topLeft = new Vector2(bottomLeft.x, canvasSize.y - (bottomLeft.y + size.y));
        return CreateImage(objectName, sprite, topLeft, size);
    }

    // pos: aseprite 캔버스 기준 왼쪽 위 좌표(픽셀)
    private Image CreateImage(string objectName, Sprite sprite, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        UnityEditor.Undo.RegisterCreatedObjectUndo(go, "Build Organ HUD");
        go.layer = gameObject.layer;
        go.transform.SetParent(transform, false);

        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(pos.x, -pos.y) * pixelScale;
        rect.sizeDelta = size * pixelScale;

        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }
#endif
}

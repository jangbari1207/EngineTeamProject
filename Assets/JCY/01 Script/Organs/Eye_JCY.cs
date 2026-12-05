using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public class Eye_JCY : IOrgansEffects_JCY
{
    [SerializeField] private Light2D light;
    [SerializeField] private int degree;
    [SerializeField] private int currentLight = 25;
    [SerializeField] private int[] damageValue;
    [SerializeField] private int[] healthValue;
    private bool isStoryLightRadiusOverridden;
    private bool deformationRiskPending;
    [Header("눈 파장")]
    [SerializeField, Min(0.1f)] private float waveRadius = 7f;
    [SerializeField, Min(0.1f)] private float waveDuration = 1.2f;
    [SerializeField] private Color waveColor = new Color(0.25f, 0.8f, 1f, 0.55f);
    [Tooltip("파동 선 두께 (월드 단위). 플레이 중에 바꿔도 바로 적용")]
    [SerializeField, Min(0.001f)] private float waveThickness = 0.045f;
    [Tooltip("비워두면 가장 위 Sorting Layer 를 자동으로 사용")]
    [SerializeField] private string waveSortingLayer = "";
    [Tooltip("같은 Sorting Layer 안에서의 순서 (클수록 위)")]
    [SerializeField] private int waveSortingOrder = 1000;
    [Header("피눈물 연출 (선택)")]
    [SerializeField] private ParticleSystem bloodTearEffect;
    [Header("변형 화면 효과")]
    [SerializeField, Range(0f, 1f)] private float finalRedOverlayAlpha = 0.3f;
    [SerializeField, Min(0f)] private float redReturnBaseDuration = 3f;
    [SerializeField, Min(0f)] private float extraRedReturnDurationPerDeformation = 1f;

    private EyeWavePulse wavePulse;
    private BloodTearPuddle bloodTearPuddle;
    private float normalLightRadius;
    private Image redOverlay;
    private GameObject redOverlayCanvas;
    private Tween redOverlayTween;
    private int deformationCount;

    public override int CurrentDegree => degree;
    /// <summary>플레이어 시야 빛 (암전 연출에서 이 빛만 남길 때 사용)</summary>
    public Light2D StoryLight => light;

    private void Update()
    {
        if (isStoryLightRadiusOverridden || light == null) return;
        float targetRadius = normalLightRadius * GetVisionMultiplier();
        light.pointLightOuterRadius = Mathf.MoveTowards(light.pointLightOuterRadius, targetRadius, 0.1f);
    }

    private void Start()
    {
        if (light != null)
        {
            normalLightRadius = light.pointLightOuterRadius > 0f ? light.pointLightOuterRadius : currentLight;
            light.pointLightOuterRadius = normalLightRadius * GetVisionMultiplier();
        }
        CreateRedOverlay();

        SetupWavePulse();

        if (bloodTearEffect != null)
            bloodTearPuddle = bloodTearEffect.GetComponent<BloodTearPuddle>();
    }

    public override void Deformation(int amount)
    {
        // 이미 최고 단계에서 또 쓰면 파장은 나가지만 기력 페널티
        if (amount > 0 && degree >= MaxDegree)
        {
            deformationRiskPending = false;
            EmitWave();
            ApplyOverusePenalty();
            return;
        }

        if (amount > 0 && degree < MaxDegree)
        {
            if (!deformationRiskPending)
            {
                deformationRiskPending = true;
                Debug.Log("[Eye_JCY] 눈 변형 위험: 다음 변형 입력에서 실제 변형됩니다.", this);
                EmitWave();
                return;
            }

            deformationRiskPending = false;
            OragonDamage();
            wavePulse?.Emit();
            if (bloodTearEffect != null)
            {
                if (bloodTearPuddle != null)
                    bloodTearPuddle.SetBloodActive(true);
                else
                    bloodTearEffect.Play(true);
            }
            Debug.Log($"[Eye_JCY] 눈 실제 변형: 현재 단계 {degree}", this);
        }
        else if (amount < 0 && degree > 0)
        {
            OragonHealth();
            deformationRiskPending = false;
            Debug.Log($"[Eye_JCY] 눈 치유: 현재 단계 {degree}. 다음 변형 입력은 위험 단계부터 시작합니다.", this);
            if (degree == 0 && bloodTearEffect != null)
            {
                if (bloodTearPuddle != null)
                    bloodTearPuddle.SetBloodActive(false);
                else
                    bloodTearEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }

    public void EmitWave()
    {
        if (wavePulse == null)
            SetupWavePulse();

        Debug.Log("[Eye_JCY] 파장 발사", this);
        wavePulse.Emit();
    }

    private void SetupWavePulse()
    {
        if (wavePulse == null)
        {
            wavePulse = GetComponent<EyeWavePulse>();
            if (wavePulse == null)
                wavePulse = gameObject.AddComponent<EyeWavePulse>();
        }
        wavePulse.Configure(waveRadius, waveDuration, waveColor, waveThickness, waveSortingLayer, waveSortingOrder);
    }

    // 플레이 중 인스펙터에서 두께 / 레이어 등을 바꾸면 바로 반영
    private void OnValidate()
    {
        if (Application.isPlaying && wavePulse != null)
            SetupWavePulse();
    }

    public override void OragonDamage()
    {
        degree = Mathf.Clamp(degree + 1, 0, 3);
        deformationCount++;
        ApplyDegree();
        TriggerRedOverlay();
    }

    public override void OragonHealth()
    {
        degree = Mathf.Clamp(degree - 1, 0, 3);
        ApplyDegree();
    }

    protected override void RestoreDegree(int restoredDegree)
    {
        degree = Mathf.Clamp(restoredDegree, 0, 3);
        deformationCount = degree;       // 다음 변형 때 붉은 화면 지속 시간 계산용
        deformationRiskPending = false;
        ApplyDegree();
        // 시야(빛 반경)를 천천히 줄이지 않고 바로 단계에 맞춤
        if (light != null && !isStoryLightRadiusOverridden && normalLightRadius > 0f)
            light.pointLightOuterRadius = normalLightRadius * GetVisionMultiplier();

        // 변형된 상태면 피눈물도 계속 흐르게 (붉은 화면 번쩍임은 하지 않음)
        if (bloodTearEffect != null && degree > 0)
        {
            if (bloodTearPuddle == null)
                bloodTearPuddle = bloodTearEffect.GetComponent<BloodTearPuddle>();
            if (bloodTearPuddle != null)
                bloodTearPuddle.SetBloodActive(true);
            else
                bloodTearEffect.Play(true);
        }
    }

    public void OverrideStoryLightRadius(float radius)
    {
        if (light == null) return;
        isStoryLightRadiusOverridden = true;
        light.pointLightOuterRadius = Mathf.Max(0f, radius);
    }

    public void RestoreStoryLightRadius()
    {
        isStoryLightRadiusOverridden = false;
        if (light != null) light.pointLightOuterRadius = normalLightRadius * GetVisionMultiplier();
    }

    private void ApplyDegree()
    {
        // 두 번째 단계부터 시야를 좁히고, 마지막 단계에서 반경을 절반으로 줄인다.
        if (light != null)
            light.color = Color.white;
    }

    private void CreateRedOverlay()
    {
        redOverlayCanvas = new GameObject("EyeRedDeformationOverlay");
        var canvas = redOverlayCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var overlayObject = new GameObject("RedOverlay");
        overlayObject.transform.SetParent(redOverlayCanvas.transform, false);
        var rect = overlayObject.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        redOverlay = overlayObject.AddComponent<Image>();
        redOverlay.color = new Color(1f, 0f, 0f, 0f);
        redOverlay.raycastTarget = false;
        redOverlay.enabled = false;
    }

    private float GetVisionMultiplier()
    {
        if (degree >= 3) return 0.5f;
        if (degree >= 2) return 0.75f;
        return 1f;
    }

    private void TriggerRedOverlay()
    {
        if (redOverlay == null) return;

        redOverlayTween?.Kill();
        redOverlay.enabled = true;
        redOverlay.color = new Color(1f, 0f, 0f, finalRedOverlayAlpha);
        float returnDuration = redReturnBaseDuration + (deformationCount - 1) * extraRedReturnDurationPerDeformation;
        redOverlayTween = redOverlay.DOFade(0f, returnDuration)
            .SetLink(redOverlayCanvas)
            .OnComplete(() => redOverlay.enabled = false);
        Debug.Log($"[Eye_JCY] 화면 붉은 효과 시작: {returnDuration:0.#}초에 걸쳐 원래대로 돌아옵니다.", this);
    }

    private void OnDestroy()
    {
        redOverlayTween?.Kill();
        if (redOverlayCanvas != null)
            Destroy(redOverlayCanvas);
    }
}

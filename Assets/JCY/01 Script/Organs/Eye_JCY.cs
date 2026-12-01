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

        wavePulse = GetComponent<EyeWavePulse>();
        if (wavePulse == null)
            wavePulse = gameObject.AddComponent<EyeWavePulse>();
        wavePulse.Configure(waveRadius, waveDuration, waveColor);

        if (bloodTearEffect != null)
            bloodTearPuddle = bloodTearEffect.GetComponent<BloodTearPuddle>();
    }

    public override void Deformation(int amount)
    {
        if (amount > 0 && degree < 3)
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
        {
            wavePulse = GetComponent<EyeWavePulse>();
            if (wavePulse == null)
                wavePulse = gameObject.AddComponent<EyeWavePulse>();
            wavePulse.Configure(waveRadius, waveDuration, waveColor);
        }

        Debug.Log("[Eye_JCY] 파장 발사", this);
        wavePulse.Emit();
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

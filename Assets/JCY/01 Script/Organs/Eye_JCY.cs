using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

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
    [Header("눈 변형 쿨타임 / 연속 파동")]
    [Tooltip("눈 변형 입력 후 다음 입력까지 기다리는 시간 (초)")]
    [SerializeField, Min(0f)] private float deformCooldown = 3f;
    [Tooltip("한 번 변형할 때 발사되는 파동 수")]
    [SerializeField, Min(1)] private int waveBurstCount = 3;
    [Tooltip("연속 파동 사이 간격 (초)")]
    [SerializeField, Min(0f)] private float waveBurstInterval = 1f;
    [Header("피눈물 연출 (선택)")]
    [SerializeField] private ParticleSystem bloodTearEffect;
    [Header("변형 화면 효과 (붉은 테두리)")]
    [Tooltip("1단계로 변형될 때 테두리 진하기")]
    [SerializeField, Range(0f, 1f)] private float borderAlphaAtFirst = 0.6f;
    [Tooltip("단계가 하나 오를 때마다 더해지는 진하기")]
    [SerializeField, Range(0f, 0.5f)] private float borderAlphaPerDegree = 0.1f;
    [Tooltip("1단계로 변형될 때 테두리가 사라지는 데 걸리는 시간 (초)")]
    [SerializeField, Min(0f)] private float borderFadeBaseDuration = 3f;
    [Tooltip("단계가 하나 오를 때마다 더해지는 사라지는 시간 (초)")]
    [SerializeField, Min(0f)] private float borderFadeExtraPerDegree = 1f;

    private EyeWavePulse wavePulse;
    private Coroutine waveBurstRoutine;
    private float nextDeformTime;
    private BloodTearPuddle bloodTearPuddle;
    private float normalLightRadius;
    private Color normalLightColor;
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
            normalLightColor = light.color;
            normalLightRadius = light.pointLightOuterRadius > 0f ? light.pointLightOuterRadius : currentLight;
            light.pointLightOuterRadius = normalLightRadius * GetVisionMultiplier();
        }
        SetupWavePulse();

        if (bloodTearEffect != null)
            bloodTearPuddle = bloodTearEffect.GetComponent<BloodTearPuddle>();
    }

    public override void Deformation(int amount)
    {
        if (amount > 0)
        {
            if (Time.time < nextDeformTime)
            {
                Debug.Log($"[Eye_JCY] 눈 변형 쿨타임 중: {nextDeformTime - Time.time:0.0}초 남음", this);
                return;
            }
            nextDeformTime = Time.time + deformCooldown;
        }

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
            EmitWave();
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

    /// <summary>파동을 waveBurstInterval 간격으로 waveBurstCount 번 연속 발사</summary>
    public void EmitWave()
    {
        if (wavePulse == null)
            SetupWavePulse();

        if (waveBurstRoutine != null)
            StopCoroutine(waveBurstRoutine);
        waveBurstRoutine = StartCoroutine(WaveBurst());
    }

    private IEnumerator WaveBurst()
    {
        int count = Mathf.Max(1, waveBurstCount);
        for (int i = 0; i < count; i++)
        {
            if (i > 0 && waveBurstInterval > 0f)
                yield return new WaitForSeconds(waveBurstInterval);

            if (wavePulse == null)
                SetupWavePulse();
            Debug.Log($"[Eye_JCY] 파장 발사 {i + 1}/{count}", this);
            wavePulse.Emit();
        }
        waveBurstRoutine = null;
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

    private void OnValidate()
    {
        if (Application.isPlaying && wavePulse != null)
            SetupWavePulse();
    }

    public override void OragonDamage()
    {
        degree = Mathf.Clamp(degree + 1, 0, MaxDegree);
        ApplyDegree();
        TriggerBloodBorder();
    }

    public override void OragonHealth()
    {
        degree = Mathf.Clamp(degree - 1, 0, MaxDegree);
        ApplyDegree();
    }

    protected override void RestoreDegree(int restoredDegree)
    {
        degree = Mathf.Clamp(restoredDegree, 0, MaxDegree);
        deformationRiskPending = false;
        ApplyDegree();
        if (light != null && !isStoryLightRadiusOverridden && normalLightRadius > 0f)
            light.pointLightOuterRadius = normalLightRadius * GetVisionMultiplier();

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
        if (light != null)
            light.color = normalLightColor;
    }

    private float GetVisionMultiplier()
    {
        // 0, 1단계 = 그대로 / 2단계(최종) = 절반
        if (degree >= MaxDegree) return 0.5f;
        return 1f;
    }

    private void TriggerBloodBorder()
    {
        int step = Mathf.Max(0, degree - 1);
        float alpha = borderAlphaAtFirst + step * borderAlphaPerDegree;
        float fade = borderFadeBaseDuration + step * borderFadeExtraPerDegree;
        DeformationFlashEffect.Play(alpha, fade);
        Debug.Log($"[Eye_JCY] 붉은 테두리 연출: 진하기 {alpha:0.##}, {fade:0.#}초에 걸쳐 사라짐", this);
    }
}

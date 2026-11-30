using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

public class Eye_JCY : IOrgansEffects_JCY
{
    private int useCount;
    private bool isStoryLightRadiusOverridden;
    [SerializeField] private Light2D light;
    [SerializeField] private int degree;

    private float baseRadius;

    [Header("응시(눈 사용)")]
    [Tooltip("몇 번 사용할 때마다 변형이 1단계 진행되는지")]
    [SerializeField, Min(1)] private int usesPerStage = 2;
    [Tooltip("투명 적이 드러나는 거리이자 파동 반지름")]
    [SerializeField, Min(0f)] private float revealRange = 7f;
    [SerializeField] private Color waveColor = new Color(0.35f, 0.65f, 1f, 1f);
    [SerializeField, Min(0.01f)] private float waveExpandTime = 1f;
    [SerializeField, Min(0.01f)] private float waveFadeTime = 0.3f;
    [SerializeField, Min(0.01f)] private float waveRingWidth = 0.12f;
    [SerializeField, Min(0f)] private float waveLightIntensity = 0.35f;

    [Header("변형 발현(화면 가장자리 붉어짐)")]
    [SerializeField] private Color redEdgeColor = new Color(0.45f, 0f, 0f, 1f);
    [Tooltip("변형 1, 2, 3단계일 때 진하기 (0~1)")]
    [SerializeField] private float[] redEdgeIntensityByDegree = { 0.35f, 0.5f, 0.65f };
    [Tooltip("변형 1, 2, 3단계일 때 번지는 넓이 (0~1)")]
    [SerializeField] private float[] redEdgeSpreadByDegree = { 0.2f, 0.5f, 0.85f };
    [SerializeField, Min(0.01f)] private float redEdgeChangeSpeed = 0.4f;

    public event Action<int> OnDeformed;
    public override int CurrentDegree => degree;

    private float nextUseTime;   

    public void Use()
    {
        if (Time.time < nextUseTime)
            return;
        nextUseTime = Time.time + waveExpandTime + waveFadeTime;

        Vector2 center = light != null ? (Vector2)light.transform.position : (Vector2)transform.position;
        EyeWave_JCY.Spawn(center, revealRange, waveExpandTime, waveFadeTime,
                          waveColor, waveRingWidth, waveLightIntensity, light);
        InvisibleEnemy.NotifyEyeUsed(center, revealRange, waveExpandTime);
        Deformation(1);
    }

    public override void Deformation(int amount)
    {
        if (amount > 0)
        {
            if(degree >= 3)
                return;
            
            useCount++;
            if (useCount >= usesPerStage)
            {
                useCount = 0;
                OragonDamage();
            }
        }
        else if(amount < 0)
        {
            if(degree <= 0)
                return;

            OragonHealth();
        }
    }

    public override void Awake()
    {
        base.Awake();
        baseRadius = light != null ? light.pointLightOuterRadius : 0f;
    }

    public void OverrideStoryLightRadius(float radius)
    {
        if (light == null)
            return;

        isStoryLightRadiusOverridden = true;
        light.pointLightOuterRadius = Mathf.Max(0f, radius);
    }

    public void RestoreStoryLightRadius()
    {
        isStoryLightRadiusOverridden = false;
        if (light != null)
            light.pointLightOuterRadius = baseRadius;
    }

    public override void OragonDamage()
    {
        degree++;
        ApplyRedTint();
        OnDeformed?.Invoke(degree);
    }
    
    public override void OragonHealth()
    {
        degree--;
        useCount = 0;
        ApplyRedTint();
    }

    private void ApplyRedTint()
    {
        float intensity = 0f;
        float spread = 0f;
        if (degree > 0)
        {
            intensity = redEdgeIntensityByDegree[degree - 1];
            spread = redEdgeSpreadByDegree[degree - 1];
        }
        ScreenFlash_JCY.SetVignette(redEdgeColor, intensity, spread, redEdgeChangeSpeed);
    }
}

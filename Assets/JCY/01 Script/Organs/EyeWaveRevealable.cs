using DG.Tweening;
using TMPro;
using UnityEngine;

public sealed class EyeWaveRevealable : MonoBehaviour
{
    [Header("야간 투시경 색 (파란 계열)")]
    [Tooltip("감지됐을 때 스프라이트에 곱해지는 색")]
    [SerializeField] private Color nightVisionColor = new Color(0.3f, 0.62f, 1f, 1f);
    [Tooltip("감지됐을 때 자식 텍스트 색")]
    [SerializeField] private Color nightVisionTextColor = new Color(0.5f, 0.82f, 1f, 1f);
    [Tooltip("야간 투시경처럼 밝기가 미세하게 떨리는 정도 (0 = 끔)")]
    [SerializeField, Range(0f, 0.5f)] private float flickerStrength = 0.15f;
    [Tooltip("떨림 속도")]
    [SerializeField, Min(0f)] private float flickerSpeed = 14f;
    [SerializeField, Min(0f)] private float colorChangeDuration = 3f;
    [SerializeField, Min(0f)] private float holdDuration = 3f;
    [SerializeField, Min(0f)] private float restoreDuration = 3f;
    [SerializeField] private bool hideUntilDetected = true;
    [Tooltip("켜면 PhenolphthaleinWall_JCY 로 페놀프탈레인을 벽에 사용한 뒤에만 눈 변형에 보인다")]
    [SerializeField] private bool requiresPhenolphthalein;

    private bool phenolphthaleinApplied;
    public bool IsPhenolphthaleinApplied => phenolphthaleinApplied;

    [Header("자식 텍스트 (TMP)")]
    [Tooltip("비워두면 자식에서 TextMeshPro를 자동으로 찾는다")]
    [SerializeField] private TMP_Text childText;

    private SpriteRenderer spriteRenderer;
    private Color restingColor;
    private Color textRestingColor;
    private float revealAmount;
    private Tween revealTween;
    private float flickerSeed;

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

        flickerSeed = Random.value * 100f;
        revealAmount = 0f;
        ApplyReveal(revealAmount);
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
            }, target, duration)
            .SetLink(gameObject);
    }

    // 보이는 동안에는 매 프레임 밝기를 살짝 흔들어 야간 투시경 화면처럼 보이게 한다
    private void Update()
    {
        if (revealAmount > 0f && flickerStrength > 0f && spriteRenderer != null)
            ApplyReveal(revealAmount);
    }

    private void ApplyReveal(float amount)
    {
        float brightness = 1f;
        if (flickerStrength > 0f && Application.isPlaying)
            brightness -= flickerStrength * Mathf.PerlinNoise(Time.time * flickerSpeed, flickerSeed);

        spriteRenderer.color = Color.Lerp(restingColor, Brighten(nightVisionColor, brightness), amount);

        if (childText != null)
            childText.color = Color.Lerp(textRestingColor, Brighten(nightVisionTextColor, brightness), amount);
    }

    private static Color Brighten(Color color, float brightness)
    {
        return new Color(color.r * brightness, color.g * brightness, color.b * brightness, color.a);
    }

    private void OnDestroy() => revealTween?.Kill();
}

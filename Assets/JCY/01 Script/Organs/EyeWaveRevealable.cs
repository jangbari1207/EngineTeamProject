using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>Attach to a trace or transparent creature that should appear when an eye wave reaches it.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public sealed class EyeWaveRevealable : MonoBehaviour
{
    [SerializeField] private Color revealedColor = new Color(0.55f, 0.9f, 1f, 1f);
    [SerializeField, Min(0f)] private float colorChangeDuration = 3f;
    [SerializeField, Min(0f)] private float holdDuration = 3f;
    [SerializeField, Min(0f)] private float restoreDuration = 3f;
    [SerializeField] private bool hideUntilDetected = true;
    [SerializeField] private bool requiresPhenolphthalein;

    [Header("자식 텍스트 (TMP)")]
    [Tooltip("비워두면 자식에서 TextMeshPro를 자동으로 찾는다")]
    [SerializeField] private TMP_Text childText;

    private SpriteRenderer spriteRenderer;
    private Color restingColor;
    private Color textRevealedColor;
    private float textRestingAlpha;
    private float revealAmount;   // 0 = 평소 상태, 1 = 완전히 드러난 상태
    private Tween revealTween;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        restingColor = spriteRenderer.color;
        if (hideUntilDetected)
            restingColor.a = 0f;

        if (childText == null)
            childText = GetComponentInChildren<TMP_Text>(true);

        if (childText != null)
        {
            // 인스펙터에서 정한 텍스트 색이 드러났을 때의 색
            textRevealedColor = childText.color;
            textRestingAlpha = hideUntilDetected ? 0f : textRevealedColor.a;
        }

        revealAmount = 0f;
        ApplyReveal(revealAmount);
    }

    public void Reveal()
    {
        if (spriteRenderer == null) return;
        if (requiresPhenolphthalein &&
            (InventoryManager.instance == null || !InventoryManager.instance.HasItem("Phenolphthalein")))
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

    private Tween TweenRevealAmount(float target, float duration)
    {
        return DOTween.To(() => revealAmount, value =>
            {
                revealAmount = value;
                ApplyReveal(value);
            }, target, duration)
            .SetLink(gameObject);
    }

    private void ApplyReveal(float amount)
    {
        spriteRenderer.color = Color.Lerp(restingColor, revealedColor, amount);

        if (childText != null)
        {
            Color textColor = textRevealedColor;
            textColor.a = Mathf.Lerp(textRestingAlpha, textRevealedColor.a, amount);
            childText.color = textColor;
        }
    }

    private void OnDestroy() => revealTween?.Kill();
}

using DG.Tweening;
using TMPro;
using UnityEngine;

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
    private float revealAmount;   
    private Tween revealTween;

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

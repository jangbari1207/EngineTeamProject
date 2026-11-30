using DG.Tweening;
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

    private SpriteRenderer spriteRenderer;
    private Color restingColor;
    private Tween revealTween;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        restingColor = spriteRenderer.color;
        if (hideUntilDetected)
        {
            restingColor.a = 0f;
            spriteRenderer.color = restingColor;
        }
    }

    public void Reveal()
    {
        if (spriteRenderer == null) return;
        revealTween?.Kill();
        revealTween = spriteRenderer.DOColor(revealedColor, colorChangeDuration)
            .SetLink(gameObject)
            .OnComplete(() =>
            {
                revealTween = DOVirtual.DelayedCall(holdDuration, () =>
                    revealTween = spriteRenderer.DOColor(restingColor, restoreDuration).SetLink(gameObject))
                    .SetLink(gameObject);
            });
    }

    private void OnDestroy() => revealTween?.Kill();
}

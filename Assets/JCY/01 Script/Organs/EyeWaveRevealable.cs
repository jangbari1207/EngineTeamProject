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

    private SpriteRenderer[] spriteRenderers;
    private TMP_Text[] childTexts;
    private Color[] restingSpriteColors;
    private Color[] restingTextColors;
    private Tween revealTween;

    private void Awake()
    {
        spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        childTexts = GetComponentsInChildren<TMP_Text>(true);

        restingSpriteColors = new Color[spriteRenderers.Length];
        for (int i = 0; i < spriteRenderers.Length; i++)
            restingSpriteColors[i] = spriteRenderers[i].color;

        restingTextColors = new Color[childTexts.Length];
        for (int i = 0; i < childTexts.Length; i++)
            restingTextColors[i] = childTexts[i].color;

        if (hideUntilDetected)
            ApplyAlpha(0f);
    }

    public void Reveal()
    {
        if (spriteRenderers == null || spriteRenderers.Length == 0) return;

        revealTween?.Kill();
        revealTween = DOVirtual.Float(0f, 1f, colorChangeDuration, ApplyRevealProgress)
            .SetLink(gameObject)
            .OnComplete(() =>
            {
                revealTween = DOVirtual.DelayedCall(holdDuration, () =>
                    revealTween = DOVirtual.Float(1f, 0f, restoreDuration, ApplyRevealProgress)
                        .SetLink(gameObject))
                    .SetLink(gameObject);
            });
    }

    private void ApplyRevealProgress(float progress)
    {
        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            if (spriteRenderers[i] == null) continue;
            spriteRenderers[i].color = Color.Lerp(
                WithAlpha(restingSpriteColors[i], 0f),
                WithAlpha(revealedColor, restingSpriteColors[i].a),
                progress);
        }

        for (int i = 0; i < childTexts.Length; i++)
        {
            if (childTexts[i] == null) continue;
            childTexts[i].color = WithAlpha(restingTextColors[i], restingTextColors[i].a * progress);
        }
    }

    private void ApplyAlpha(float alpha)
    {
        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            if (spriteRenderers[i] != null)
                spriteRenderers[i].color = WithAlpha(restingSpriteColors[i], restingSpriteColors[i].a * alpha);
        }

        for (int i = 0; i < childTexts.Length; i++)
        {
            if (childTexts[i] != null)
                childTexts[i].color = WithAlpha(restingTextColors[i], restingTextColors[i].a * alpha);
        }
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }

    private void OnDestroy() => revealTween?.Kill();
}

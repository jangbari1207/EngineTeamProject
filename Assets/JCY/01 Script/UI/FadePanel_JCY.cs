using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class FadePanel_JCY : MonoBehaviour
{
    private Image _image;
    [Tooltip("이동 직후 완전히 검은 화면을 유지하는 시간(초)")]
    [SerializeField, Min(0f)] private float blackHoldDuration = 0.25f;
    [Tooltip("검은 화면이 걷히는 시간(초). 0이면 바로 원래 화면으로 돌아온다")]
    [SerializeField, Min(0f)] private float returnDuration = 0f;
    private Sequence _fadeSequence;
    private Action _pendingBlack;

    private void Awake()
    {
        _image = GetComponent<Image>();
        if (_image != null) _image.raycastTarget = false;
        gameObject.SetActive(false);
    }
    
    public void FadeInOut(float inDuration, float holdDuration, float outDuration, Action onBlack = null)
    {
        _fadeSequence?.Kill();
        RunPendingBlack();

        gameObject.SetActive(true);
        _pendingBlack = onBlack;
        _image.color = new Color(0f, 0f, 0f, 0f);

        _fadeSequence = DOTween.Sequence()
            .Append(_image.DOFade(1f, inDuration))
            .AppendCallback(RunPendingBlack)
            .AppendInterval(holdDuration)
            .Append(_image.DOFade(0f, outDuration))
            .SetUpdate(true)
            .SetLink(gameObject, LinkBehaviour.KillOnDestroy)
            .OnComplete(() => gameObject.SetActive(false));
    }

    private void RunPendingBlack()
    {
        Action action = _pendingBlack;
        _pendingBlack = null;
        action?.Invoke();
    }

    public void Fade()
    {
        _fadeSequence?.Kill();
        RunPendingBlack();
        _image.gameObject.SetActive(true);
        gameObject.SetActive(true);
        _image.color = Color.black;

        _fadeSequence = DOTween.Sequence()
            .AppendInterval(blackHoldDuration)
            .Append(_image.DOFade(0, returnDuration))
            .SetUpdate(true)
            .OnComplete(() => gameObject.SetActive(false));
    }
}

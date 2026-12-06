using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class FadePanel_JCY : MonoBehaviour
{
    private Image _image;
    // 필드 이름을 바꿔서 씬에 저장돼 있던 예전 값(1초)이 아니라 아래 기본값이 적용되게 했다
    [Tooltip("이동 직후 완전히 검은 화면을 유지하는 시간(초)")]
    [SerializeField, Min(0f)] private float blackHoldDuration = 0.25f;
    [Tooltip("검은 화면이 걷히는 시간(초). 0이면 바로 원래 화면으로 돌아온다")]
    [SerializeField, Min(0f)] private float returnDuration = 0f;
    private Sequence _fadeSequence;
    // FadeInOut 에서 화면이 다 어두워지면 할 일 (아직 안 했으면 남아 있음)
    private Action _pendingBlack;

    private void Awake()
    {
        _image = GetComponent<Image>();
        // 연출용 패널이라 클릭을 막지 않는다 (투명해진 뒤에도 켜져 있으면 인벤토리·자물쇠 버튼을 가로챘음)
        if (_image != null) _image.raycastTarget = false;
        gameObject.SetActive(false);
    }
    
    /// <summary>서서히 어두워졌다가 다시 밝아진다. onBlack 은 화면이 완전히 어두워진 순간에 한 번 부른다</summary>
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
        RunPendingBlack();   // 다른 페이드가 끼어들어도 할 일은 빠뜨리지 않는다
        _image.gameObject.SetActive(true);
        gameObject.SetActive(true);
        _image.color = Color.black;

        _fadeSequence = DOTween.Sequence()
            .AppendInterval(blackHoldDuration)            // 0.25초 동안 완전히 검은색
            .Append(_image.DOFade(0, returnDuration))     // 그 뒤 원래 화면으로
            .SetUpdate(true)   // 인벤토리 등으로 Time.timeScale = 0 이 돼도 페이드가 멈추지 않고 끝나게
            .OnComplete(() => gameObject.SetActive(false));
    }
}

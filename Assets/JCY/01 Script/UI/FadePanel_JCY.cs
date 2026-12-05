using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class FadePanel_JCY : MonoBehaviour
{
    private Image _image;
    [Tooltip("이동 직후 검은 화면을 유지하는 시간(초)")]
    [SerializeField, Min(0f)] private float holdDuration = 1f;
    [Tooltip("검은 화면이 사라지는 시간(초). 짧을수록 빠르게 꺼진다")]
    [SerializeField, Min(0f)] private float fadeOutDuration = 0.2f;
    private Sequence _fadeSequence;

    private void Awake()
    {
        _image = GetComponent<Image>();
        // 연출용 패널이라 클릭을 막지 않는다 (투명해진 뒤에도 켜져 있으면 인벤토리·자물쇠 버튼을 가로챘음)
        if (_image != null) _image.raycastTarget = false;
        gameObject.SetActive(false);
    }
    
    public void Fade()
    {
        _fadeSequence?.Kill();
        _image.gameObject.SetActive(true);
        gameObject.SetActive(true);
        _image.color = Color.black;
        Debug.Log( _image.color.a);
        
         _fadeSequence = DOTween.Sequence()
         .AppendInterval(holdDuration)                 // 1초 동안 검은색 유지
         .Append(_image.DOFade(0, fadeOutDuration).SetEase(Ease.OutQuad))   // 그 뒤 빠르게 꺼짐
         .SetUpdate(true)   // 인벤토리 등으로 Time.timeScale = 0 이 돼도 페이드가 멈추지 않고 끝나게
         .OnComplete(() => gameObject.SetActive(false));
    }
}

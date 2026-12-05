using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 문고리 UI 이미지에 붙인다.
// 왼쪽/오른쪽 버튼을 누르면 문고리가 "딸깍" 하고 돌아갔다가 다시 원래 각도로 돌아온다.
// DoorKnob 패널이 열려 있는 동안 Time.timeScale = 0 이라서 unscaled time으로 재생한다.
public class DoorKnobTurn_JCY : MonoBehaviour
{
    [Header("버튼 (자동으로 연결된다)")]
    [SerializeField] private Button _leftButton;
    [SerializeField] private Button _rightButton;

    [Header("회전")]
    [Tooltip("돌아가는 각도")]
    [SerializeField] private float _turnAngle = 60f;
    [Tooltip("돌아가는 시간 (짧을수록 딸깍 느낌)")]
    [SerializeField] private float _turnDuration = 0.12f;
    [Tooltip("끝까지 돌린 상태로 멈춰 있는 시간")]
    [SerializeField] private float _holdDuration = 0.08f;
    [Tooltip("원래 각도로 돌아오는 시간")]
    [SerializeField] private float _returnDuration = 0.25f;

    [Header("딸깍 느낌")]
    [Tooltip("다 돌아갔을 때 살짝 튀는 크기")]
    [SerializeField] private float _clickPunch = 0.06f;

    [Header("사운드 (선택, SoundLibrary에 등록된 이름표)")]
    [SerializeField] private SoundId _clickSound = SoundId.None;
    [SerializeField] private SoundId _returnSound = SoundId.None;

    private Quaternion _baseRotation;
    private Vector3 _baseScale;
    private Sequence _sequence;

    private void Awake()
    {
        _baseRotation = transform.localRotation;
        _baseScale = transform.localScale;

        if (_leftButton != null) _leftButton.onClick.AddListener(TurnLeft);
        if (_rightButton != null) _rightButton.onClick.AddListener(TurnRight);
    }

    private void OnDestroy()
    {
        if (_leftButton != null) _leftButton.onClick.RemoveListener(TurnLeft);
        if (_rightButton != null) _rightButton.onClick.RemoveListener(TurnRight);
        _sequence?.Kill();
    }

    // 정답을 맞혀 패널이 바로 꺼지거나 창을 닫았을 때, 다음에 열면 원래 모습이어야 한다
    private void OnDisable()
    {
        ResetPose();
    }

    public void TurnLeft()
    {
        Play(_turnAngle);       // 2D에서 +Z = 반시계 방향
    }

    public void TurnRight()
    {
        Play(-_turnAngle);      // -Z = 시계 방향
    }

    private void Play(float angle)
    {
        // 연타하면 이전 연출을 끊고 원래 자세에서 다시 시작
        ResetPose();

        Vector3 baseEuler = _baseRotation.eulerAngles;
        Vector3 turnedEuler = baseEuler + new Vector3(0f, 0f, angle);

        _sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);

        // 1) 빠르게 돌아가며 끝에서 살짝 넘어갔다 멈춤 (딸깍)
        _sequence.Append(transform.DOLocalRotate(turnedEuler, _turnDuration, RotateMode.Fast)
            .SetEase(Ease.OutBack, 2.5f));
        _sequence.AppendCallback(() => PlaySound(_clickSound));
        if (_clickPunch > 0f)
            _sequence.Join(transform.DOPunchScale(Vector3.one * _clickPunch, _holdDuration + 0.05f, 6, 0.5f));

        // 2) 잠깐 걸려 있는 느낌
        _sequence.AppendInterval(_holdDuration);

        // 3) 스프링처럼 원래 각도로 복귀
        _sequence.AppendCallback(() => PlaySound(_returnSound));
        _sequence.Append(transform.DOLocalRotate(baseEuler, _returnDuration, RotateMode.Fast)
            .SetEase(Ease.OutBack, 1.2f));

        _sequence.OnComplete(() => transform.localScale = _baseScale);
    }

    private void ResetPose()
    {
        _sequence?.Kill();
        _sequence = null;
        transform.localRotation = _baseRotation;
        transform.localScale = _baseScale;
    }

    private void PlaySound(SoundId id)
    {
        if (id != SoundId.None && SoundManager.Instance != null)
            SoundManager.Instance.PlaySFX(id);
    }
}

using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 문고리 UI 이미지에 붙인다.
// 왼쪽/오른쪽 버튼을 누르면 문고리가 "딸깍" 하고 돌아갔다가 다시 원래 각도로 돌아온다.
// 한 번 돌릴 때마다 아래 입력 칸이 왼쪽부터 하나씩 켜지고(처음엔 모두 꺼짐),
// 다섯 번 돌리면 판정: 정답(오른쪽 3번, 왼쪽 2번)이면 문을 열고 패널을 닫고, 틀리면 패널만 닫는다.
// "돌리지 않는다"(X) 버튼도 여기서 연결해 패널을 닫는다 (버튼 OnClick 에 아무것도 연결하지 않아도 된다).
// DoorKnob 패널이 열려 있는 동안 Time.timeScale = 0 이라서 unscaled time으로 재생한다.
public class DoorKnobTurn_JCY : MonoBehaviour
{
    [Header("버튼 (자동으로 연결된다)")]
    [SerializeField] private Button _leftButton;
    [SerializeField] private Button _rightButton;
    [Tooltip("\"돌리지 않는다\" 버튼. 비워두면 패널 안에서 이름이 X 인 버튼을 찾는다")]
    [SerializeField] private Button _closeButton;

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
    [Tooltip("돌리기 시작할 때 바로 나는 소리 (문고리 덜컥)")]
    [SerializeField] private SoundId _turnSound = SoundId.DoorKnobTurn;
    [Tooltip("끝까지 돌아갔을 때 나는 소리")]
    [SerializeField] private SoundId _clickSound = SoundId.None;
    [Tooltip("원래 각도로 돌아올 때 나는 소리")]
    [SerializeField] private SoundId _returnSound = SoundId.None;

    [Header("입력 칸 (돌린 횟수 표시)")]
    [Tooltip("왼쪽부터 순서대로. 비워두면 _slotRoot 의 자식들을 순서대로 쓴다")]
    [SerializeField] private GameObject[] _slots;
    [Tooltip("입력 칸들의 부모 (Horizontal Layout Group 이 붙은 오브젝트)")]
    [SerializeField] private Transform _slotRoot;

    [Header("정답")]
    [Tooltip("R = 오른쪽, L = 왼쪽. 글자 수만큼 돌리면 판정한다 (DoorKnob 의 정답과 같게 맞춘다)")]
    [SerializeField] private string _answer = "RRRLL";
    [Tooltip("마지막 칸이 켜진 걸 보여 주고 판정하기까지 기다리는 시간")]
    [SerializeField, Min(0f)] private float _judgeDelay = 0.4f;

    [Header("패널 닫기 / 문 열기")]
    [Tooltip("닫을 패널. 비워두면 이 문고리 이미지의 부모(handle)")]
    [SerializeField] private GameObject _panel;
    [Tooltip("이 패널을 연 DoorKnob. 비워두면 부모나 씬에서 찾는다. 닫을 때 Quit() 을 불러 열림 상태를 초기화한다")]
    [SerializeField] private DoorKnob _doorKnob;
    [Tooltip("정답일 때 열 문. 비워두면 DoorKnob 과 같은 오브젝트의 Door_JCY")]
    [SerializeField] private Door_JCY _door;

    private Quaternion _baseRotation;
    private Vector3 _baseScale;
    private Sequence _sequence;

    private string _input = "";
    private bool _judging;

    private void Awake()
    {
        _baseRotation = transform.localRotation;
        _baseScale = transform.localScale;

        // Slots 배열이 비었거나 빈 칸이 있으면 Slot Root 의 자식으로 채운다
        if (_slotRoot != null && (_slots == null || _slots.Length == 0 || System.Array.IndexOf(_slots, null) >= 0))
        {
            _slots = new GameObject[_slotRoot.childCount];
            for (int i = 0; i < _slotRoot.childCount; i++)
                _slots[i] = _slotRoot.GetChild(i).gameObject;
        }

        if (_panel == null && transform.parent != null)
            _panel = transform.parent.gameObject;

        if (_doorKnob == null)
            _doorKnob = GetComponentInParent<DoorKnob>(true);
        if (_doorKnob == null)
            _doorKnob = FindFirstObjectByType<DoorKnob>(FindObjectsInactive.Include);

        if (_door == null && _doorKnob != null)
            _door = _doorKnob.GetComponent<Door_JCY>();
        if (_door == null && _doorKnob != null)
        {
            // DoorKnob(JHY)의 private door 칸을 그대로 쓴다
            var doorField = typeof(DoorKnob).GetField("door",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            _door = doorField?.GetValue(_doorKnob) as Door_JCY;
        }

        if (_closeButton == null && _panel != null)
            _closeButton = FindButtonInPanel("X");

        if (_leftButton != null) _leftButton.onClick.AddListener(TurnLeft);
        if (_rightButton != null) _rightButton.onClick.AddListener(TurnRight);
        if (_closeButton != null) _closeButton.onClick.AddListener(Close);

        ResetInput();
    }

    // 패널이 열릴 때마다 입력 칸은 모두 꺼진 상태로 시작
    private void OnEnable()
    {
        ResetInput();
    }

    private void OnDestroy()
    {
        if (_leftButton != null) _leftButton.onClick.RemoveListener(TurnLeft);
        if (_rightButton != null) _rightButton.onClick.RemoveListener(TurnRight);
        if (_closeButton != null) _closeButton.onClick.RemoveListener(Close);
        _sequence?.Kill();
    }

    private Button FindButtonInPanel(string buttonName)
    {
        foreach (Button button in _panel.GetComponentsInChildren<Button>(true))
            if (button.name == buttonName)
                return button;
        return null;
    }

    // 정답을 맞혀 패널이 바로 꺼지거나 창을 닫았을 때, 다음에 열면 원래 모습이어야 한다
    private void OnDisable()
    {
        ResetPose();
        ResetInput();
    }

    public void TurnLeft()
    {
        if (!TryAddInput('L')) return;
        Play(_turnAngle);       // 2D에서 +Z = 반시계 방향
        CheckInput();
    }

    public void TurnRight()
    {
        if (!TryAddInput('R')) return;
        Play(-_turnAngle);      // -Z = 시계 방향
        CheckInput();
    }

    // ───────── 입력 / 판정 ─────────

    private bool TryAddInput(char direction)
    {
        // 정답을 맞혀 DoorKnob 이 같은 클릭에서 먼저 패널을 닫았으면 아무것도 안 한다
        if (!isActiveAndEnabled || _judging || string.IsNullOrEmpty(_answer) || _input.Length >= _answer.Length)
            return false;

        _input += direction;
        RefreshSlots();
        return true;
    }

    private void CheckInput()
    {
        if (_input.Length < _answer.Length)
            return;

        _judging = true;
        SetButtonsInteractable(false);
        StartCoroutine(JudgeRoutine(_input == _answer.ToUpperInvariant()));
    }

    private IEnumerator JudgeRoutine(bool correct)
    {
        // 다섯 번째 칸과 돌아가는 모습을 잠깐 보여 준다 (패널이 열린 동안 timeScale = 0)
        if (_judgeDelay > 0f)
            yield return new WaitForSecondsRealtime(_judgeDelay);

        if (correct)
        {
            if (_door != null)
                _door.SetLocked(false);
            else
                Debug.LogWarning("정답이지만 열 문(Door)을 찾지 못했습니다. DoorKnobTurn_JCY 의 Door 칸을 채워 주세요.", this);
        }

        // 정답이면 문을 연 뒤, 틀리면 바로 패널을 닫는다
        Close();
    }

    /// <summary>패널을 닫는다. "돌리지 않는다"(X) 버튼에도 자동으로 연결된다</summary>
    public void Close()
    {
        // DoorKnob.Quit 이 패널 끄기 / 시간 되돌리기 / 열림 상태 초기화를 한다
        if (_doorKnob != null)
            _doorKnob.Quit();

        // DoorKnob 이 없거나 다른 패널을 가리키고 있어도 이 패널은 확실히 닫는다
        if (_panel != null && _panel.activeSelf)
        {
            if (_doorKnob != null)
                Debug.LogWarning($"{_doorKnob.name} 의 DoorKnob 이 이 문고리 패널({_panel.name})을 닫지 않아 직접 닫습니다. DoorKnob 의 Panel 칸을 확인해 주세요.", this);

            _panel.SetActive(false);
            Time.timeScale = 1f;
        }

        // 패널이 안 닫히는 구조여도 다시 입력할 수 있게
        if (isActiveAndEnabled)
            ResetInput();
    }

    private void ResetInput()
    {
        StopAllCoroutines();
        _input = "";
        _judging = false;
        SetButtonsInteractable(true);
        RefreshSlots();
    }

    private void RefreshSlots()
    {
        if (_slots == null) return;

        for (int i = 0; i < _slots.Length; i++)
        {
            if (_slots[i] == null) continue;

            bool on = i < _input.Length;

            // 오브젝트를 끄면 Horizontal Layout Group 이 칸을 빼고 다시 정렬해 위치가 밀리므로,
            // 그림(Image)만 켜고 끈다. 그림이 없으면 오브젝트를 켜고 끈다.
            // (패널이 꺼지는 중에는 오브젝트를 켤 수 없으므로 켜야 할 때만 SetActive 를 부른다)
            if (_slots[i].TryGetComponent(out Graphic graphic))
            {
                if (on && !_slots[i].activeSelf)
                    _slots[i].SetActive(true);
                graphic.enabled = on;
            }
            else if (_slots[i].activeSelf != on && (on || isActiveAndEnabled))
            {
                _slots[i].SetActive(on);
            }
        }
    }

    private void SetButtonsInteractable(bool interactable)
    {
        if (_leftButton != null) _leftButton.interactable = interactable;
        if (_rightButton != null) _rightButton.interactable = interactable;
    }

    private void Play(float angle)
    {
        // 연타하면 이전 연출을 끊고 원래 자세에서 다시 시작
        ResetPose();
        PlaySound(_turnSound);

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

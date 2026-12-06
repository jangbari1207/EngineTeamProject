using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;

// Player.Update(입력 → 이동 방향) 다음에 돌아야 대사창이 떠 있는 동안 이동을 덮어써서 막을 수 있다
[DefaultExecutionOrder(100)]
public class TalkManager : MonoSingleton<TalkManager>
{
    /// <summary>주인공 이름. 대사창 제목에 쓴다 (아이템 획득 독백 등)</summary>
    public const string PlayerName = "필리아";

    // 예전 대사 데이터에 남아 있는 화자 이름 → 주인공 이름으로 바꿔서 보여준다
    private const string LegacyPlayerName = "주인공";

    /// <summary>대사창 제목으로 보여줄 이름 ("주인공" 은 필리아로)</summary>
    public static string ToDisplayName(string name)
    {
        if (string.IsNullOrEmpty(name))
            return string.Empty;
        return name.Trim() == LegacyPlayerName ? PlayerName : name;
    }

    [SerializeField] private RectTransform talkPanel;
    [SerializeField] private float duration;
    [SerializeField] private TextMeshProUGUI titleTxt;
    [SerializeField] private TextMeshProUGUI descTxt;
    [SerializeField] private Button speedButton;
    [SerializeField] private TMP_Text speedButtonLabel;
    [Tooltip("패널 등장 애니메이션. 비워두면 talkPanel 에서 찾음. 없으면 기존 스케일 연출 사용")]
    [SerializeField] private TalkPanelAppearAnim_JCY appearAnim;
    public bool _isDisplay;

    [Header("선택지")]
    [Tooltip("선택지 버튼들을 담은 오브젝트 (TalkCanvas 안). 비워두면 첫 버튼의 부모를 켜고 끈다")]
    [SerializeField] private GameObject selectionPanel;
    [Tooltip("선택지 버튼들. 글자는 버튼 자식의 TMP_Text 에 들어간다. 선택지가 버튼보다 많으면 마지막 버튼을 복제한다")]
    [SerializeField] private List<Button> selectionButtons = new List<Button>();
    [Tooltip("선택지가 떠 있는 동안 게임을 멈춘다 (플레이어 이동 막기)")]
    [SerializeField] private bool pauseWhileSelecting = true;

    /// <summary>선택지가 떠 있는 중인지</summary>
    public bool IsSelecting
    {
        get => _isSelecting;
        private set
        {
            _isSelecting = value;
            AnySelecting = value;
        }
    }
    private bool _isSelecting;

    /// <summary>
    /// 선택지가 떠 있는지 (TalkManager 가 없는 씬에서도 새로 만들지 않고 확인할 수 있다).
    /// TalkManager.Instance 는 없으면 빈 TalkManager 를 만들어 버리므로 매 입력마다 부를 때는 이걸 쓴다.
    /// </summary>
    public static bool AnySelecting { get; private set; }

    private Action<int> _onSelected;
    private float _timeScaleBeforeSelection = 1f;

    private bool _isFastMode;
    private bool _isDialogue;
    private bool _isTyping;
    private bool _skipTypingRequested;
    private bool _advanceRequested;
    private bool _closeOnAdvance;

    private float CurrentSpeedMultiplier => _isFastMode ? 1.5f : 1f;

    protected override void Awake()
    {
        base.Awake();

        // 씬에 켜진 채로 저장돼 있어도 시작할 때는 대사창이 닫힌 상태 (Start 에서 패널을 숨긴다)
        _isDisplay = false;
        IsSelecting = false;
        if (speedButton == null && talkPanel != null)
            speedButton = talkPanel.GetComponentInChildren<Button>(true);

        if (speedButton != null)
        {
            speedButton.onClick.AddListener(ToggleFastMode);
            if (speedButtonLabel == null)
                speedButtonLabel = speedButton.GetComponentInChildren<TMP_Text>(true);
        }

        RefreshSpeedButtonLabel();

        if (appearAnim == null && talkPanel != null)
            appearAnim = talkPanel.GetComponent<TalkPanelAppearAnim_JCY>();
    }

    private bool UseAppearAnim => appearAnim != null && appearAnim.HasFrames;

    /// <summary>패널을 보이게 하고 등장 연출 시작 (이미 떠 있으면 연출 없음)</summary>
    private void OpenPanel(bool wasDisplayed)
    {
        talkPanel.DOKill();
        if (UseAppearAnim)
        {
            talkPanel.localScale = Vector3.one;
            if (!wasDisplayed)
                appearAnim.Play(() => CurrentSpeedMultiplier);
        }
        else
        {
            if (!wasDisplayed)
                talkPanel.localScale = Vector3.zero;
            talkPanel.DOScale(1, duration).SetEase(Ease.OutQuart);
        }
    }

    private IEnumerator WaitAppear()
    {
        if (UseAppearAnim)
            yield return appearAnim.WaitUntilDone();
    }

    protected override void OnDestroy()
    {
        if (speedButton != null)
            speedButton.onClick.RemoveListener(ToggleFastMode);
        CloseSelection();   // 멈춰 둔 게임 시간 되돌리기
        base.OnDestroy();
    }

    [Header("이동 막기")]
    [Tooltip("대사창(TalkPanel)이 떠 있는 동안 플레이어가 움직이지 못하게 한다")]
    [SerializeField] private bool lockPlayerWhileTalking = true;

    private Player _player;
    private bool _playerLocked;

    /// <summary>
    /// 대사창이 떠 있으면 Player.Update 가 넣은 이동 방향을 0 으로 덮어쓴다 (걷는 애니메이션도 멈춤).
    /// 바라보는 방향은 그대로 둔다. 대사창이 닫히면 다음 프레임부터 원래대로 입력을 받는다.
    /// </summary>
    private void LockPlayerMovement()
    {
        bool shouldLock = lockPlayerWhileTalking && (_isDisplay || IsSelecting);
        if (!shouldLock)
        {
            _playerLocked = false;
            return;
        }

        if (_player == null)
            _player = FindAnyObjectByType<Player>();
        if (_player == null)
            return;

        if (_player.MoveCompo != null)
        {
            _player.MoveCompo.SetDir(Vector2.zero);
            // 막 잠글 때 미끄러지지 않게 속도도 바로 0 (대시 중이면 대시는 끝까지 간다)
            if (!_playerLocked && _player.MoveCompo.RbCompo != null && !_player.MoveCompo.IsDashing)
                _player.MoveCompo.RbCompo.linearVelocity = Vector2.zero;
        }

        if (_player.AnimCompo != null)
            _player.AnimCompo.SetAnimation(Vector2.zero);

        _playerLocked = true;
    }

    private void Update()
    {
        LockPlayerMovement();

        // 선택지는 버튼으로만 고른다 (Space 로 대사창이 닫히지 않게)
        if (IsSelecting)
            return;

        if (!_isDisplay || Keyboard.current == null ||
            !Keyboard.current.spaceKey.wasPressedThisFrame)
            return;

        if (UseAppearAnim && appearAnim.IsPlaying)
            appearAnim.Skip();
        else if (_isTyping)
            _skipTypingRequested = true;
        else if (_closeOnAdvance)
            CloseTalk();
        else if (_isDialogue)
            _advanceRequested = true;
    }

    public void ToggleFastMode()
    {
        _isFastMode = !_isFastMode;
        RefreshSpeedButtonLabel();
    }

    private void RefreshSpeedButtonLabel()
    {
        if (speedButtonLabel != null)
            speedButtonLabel.text = _isFastMode ? "1.5x" : "1x";
    }

    private void Start()
    {
        talkPanel.localScale = new Vector3(0, 0, 0);
        SetSelectionVisible(false);
    }

    // ───────── 선택지 ─────────

    /// <summary>
    /// 선택지 버튼을 띄운다. 고르면 onSelected(고른 번호: 0, 1, 2 …)가 불린다.
    /// 예) TalkManager.Instance.Selection(i => Debug.Log(i), "가져간다", "지나친다");
    /// 버튼이 하나도 연결되지 않았으면 false.
    /// </summary>
    public bool Selection(Action<int> onSelected, params string[] choices)
    {
        if (choices == null || choices.Length == 0)
            return false;

        if (selectionButtons == null || selectionButtons.Count == 0 || selectionButtons[0] == null)
        {
            Debug.LogWarning("[TalkManager] 선택지 버튼(selectionButtons)이 연결되지 않았습니다.", this);
            return false;
        }

        EnsureSelectionButtons(choices.Length);

        for (int i = 0; i < selectionButtons.Count; i++)
        {
            Button button = selectionButtons[i];
            if (button == null)
                continue;

            bool used = i < choices.Length;
            button.gameObject.SetActive(used);
            button.onClick.RemoveAllListeners();
            if (!used)
                continue;

            int index = i;
            button.onClick.AddListener(() => OnSelectionClicked(index));

            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
                label.text = choices[i];
        }

        _onSelected = onSelected;
        IsSelecting = true;
        SetSelectionVisible(true);

        if (pauseWhileSelecting)
        {
            _timeScaleBeforeSelection = Time.timeScale;
            Time.timeScale = 0f;
        }

        return true;
    }

    /// <summary>선택지를 고르지 않고 닫는다 (콜백 안 부름)</summary>
    public void CloseSelection()
    {
        if (!IsSelecting)
            return;

        IsSelecting = false;
        _onSelected = null;
        SetSelectionVisible(false);

        if (pauseWhileSelecting)
            Time.timeScale = _timeScaleBeforeSelection > 0f ? _timeScaleBeforeSelection : 1f;

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    private void OnSelectionClicked(int index)
    {
        if (!IsSelecting)
            return;

        Action<int> callback = _onSelected;
        CloseSelection();
        callback?.Invoke(index);
    }

    // 선택지가 버튼 수보다 많으면 마지막 버튼을 복제해서 채운다
    private void EnsureSelectionButtons(int count)
    {
        Button template = selectionButtons[selectionButtons.Count - 1];
        if (template == null)
            template = selectionButtons[0];

        while (selectionButtons.Count < count)
        {
            Button copy = Instantiate(template, template.transform.parent);
            copy.name = $"{template.name} ({selectionButtons.Count})";
            selectionButtons.Add(copy);
        }
    }

    private void SetSelectionVisible(bool visible)
    {
        if (selectionPanel != null)
            selectionPanel.SetActive(visible);

        // 패널을 안 넣었으면 버튼만 끈다 (켤 때는 Selection 이 쓸 버튼만 켠다)
        if (!visible && selectionButtons != null)
        {
            foreach (Button button in selectionButtons)
            {
                if (button != null)
                    button.gameObject.SetActive(false);
            }
        }
    }

    /// <summary>
    /// 오브젝트 설명을 출력한 뒤 그 아래에 선택지를 띄운다. 고르면 대사창을 닫고 onSelected(번호)를 부른다.
    /// 선택지 버튼이 없으면 평소 설명처럼 출력만 하고 닫는다.
    /// </summary>
    public void ShowObjectInfo(string title, string description, Action<int> onSelected, params string[] choices)
    {
        StartCoroutine(ShowObjectInfoWithSelectionRoutine(title, description, onSelected, choices));
    }

    private IEnumerator ShowObjectInfoWithSelectionRoutine(string title, string description,
        Action<int> onSelected, string[] choices)
    {
        _isDialogue = false;
        _isTyping = true;
        _closeOnAdvance = false;   // 선택하기 전에는 Space 로 닫히지 않게
        _skipTypingRequested = false;
        _advanceRequested = false;

        titleTxt.text = ToDisplayName(title);
        descTxt.text = string.Empty;
        descTxt.maxVisibleCharacters = int.MaxValue;

        bool wasDisplayed = _isDisplay;
        _isDisplay = true;
        OpenPanel(wasDisplayed);
        yield return WaitAppear();

        yield return TextTypewriter.Instance.TypeText(
            descTxt,
            description,
            0.06f,
            () => CurrentSpeedMultiplier,
            () => _skipTypingRequested);

        _isTyping = false;
        _skipTypingRequested = false;

        int chosen = -1;
        if (Selection(i => chosen = i, choices))
        {
            yield return new WaitUntil(() => !IsSelecting);
        }
        else
        {
            _closeOnAdvance = true;
            yield return WaitForNextLine(1.5f);
        }

        if (_isDisplay)
            CloseTalk();

        if (chosen >= 0)
            onSelected?.Invoke(chosen);
    }

    public void TalkOn()
    {
        TalkStart();
    }

    public void ShowObjectInfo(string title, string description)
    {
        StartCoroutine(ShowObjectInfoRoutine(title, description));
    }

    private IEnumerator ShowObjectInfoRoutine(string title, string description)
    {
        _isDialogue = false;
        _isTyping = true;
        _closeOnAdvance = true;
        _skipTypingRequested = false;
        _advanceRequested = false;

        titleTxt.text = ToDisplayName(title);
        descTxt.text = string.Empty;
        descTxt.maxVisibleCharacters = int.MaxValue;

        bool wasDisplayed = _isDisplay;
        _isDisplay = true;
        OpenPanel(wasDisplayed);
        yield return WaitAppear();

        yield return TextTypewriter.Instance.TypeText(
            descTxt,
            description,
            0.06f,
            () => CurrentSpeedMultiplier,
            () => _skipTypingRequested);

        _isTyping = false;
        _skipTypingRequested = false;

        yield return WaitForNextLine(1.5f);
        if (_isDisplay)
            CloseTalk();
    }

    public void ShowTalk(string speakerName, string dialogue)
    {
        StartCoroutine(ShowTalkRoutine(speakerName, dialogue));
    }

    public void ShowTalk(TalkTextSO dialogue)
    {
        if (dialogue != null)
            StartCoroutine(ShowTalkRoutine(dialogue));
    }

    public IEnumerator ShowTalkRoutine(TalkTextSO dialogue, bool isLastLine = true)
    {
        if (dialogue == null)
            yield break;

        // 대사 직전 효과음 (예: "메인홀에서 큰 소리가 들렸어" 앞에 유리 깨지는 소리)
        if (dialogue.soundBeforeLine != SoundId.None && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(dialogue.soundBeforeLine);
            if (dialogue.delayAfterSound > 0f)
                yield return new WaitForSecondsRealtime(dialogue.delayAfterSound);
        }

        // 한 SO 에 여러 줄이 있으면 차례로. 마지막 줄만 부른 쪽의 isLastLine 을 따른다
        IReadOnlyList<string> lines = dialogue.Lines;
        int last = lines.Count - 1;
        for (int i = 0; i <= last; i++)
        {
            bool isFinal = i == last;
            yield return ShowTalkRoutine(dialogue.speakerName, lines[i], isFinal && isLastLine);

            if (!isFinal)
            {
                yield return WaitForNextLine(dialogue.delayBetweenLines);
                if (!_isDisplay)
                    yield break;   // 중간에 대사창이 닫혔으면 그만
            }
        }
    }

    public IEnumerator ShowTalkRoutine(string speakerName, string dialogue, bool isLastLine = true)
    {
        _isDialogue = true;
        _isTyping = true;
        _closeOnAdvance = isLastLine;
        _skipTypingRequested = false;
        _advanceRequested = false;
        talkPanel.DOKill();
        titleTxt.text = ToDisplayName(speakerName);
        descTxt.text = string.Empty;
        descTxt.maxVisibleCharacters = int.MaxValue;
        bool wasDisplayed = _isDisplay;
        _isDisplay = true;
        if (UseAppearAnim)
        {
            OpenPanel(wasDisplayed);
            yield return WaitAppear();
        }
        else if (!wasDisplayed)
            talkPanel.localScale = Vector3.one;

        yield return TextTypewriter.Instance.TypeText(
            descTxt,
            dialogue,
            0.06f,
            () => CurrentSpeedMultiplier,
            () => _skipTypingRequested);
        _isTyping = false;
        _skipTypingRequested = false;
    }

    public IEnumerator WaitForNextLine(float normalDelay)
    {
        float elapsed = 0f;
        float delay = Mathf.Max(0f, normalDelay);
        while (elapsed < delay && !_advanceRequested && _isDisplay)
        {
            elapsed += Time.deltaTime * CurrentSpeedMultiplier;
            yield return null;
        }

        _advanceRequested = false;
    }

    public void CloseTalk()
    {
        CloseSelection();
        _isDialogue = false;
        _isTyping = false;
        _closeOnAdvance = false;
        _skipTypingRequested = false;
        _advanceRequested = false;
        talkPanel.DOKill();
        talkPanel.localScale = new Vector3(0, 0, 0);
        _isDisplay = false;
    }

    public void TalkStart(string title = null , string desc = null)
    {
        talkPanel.DOKill();
        titleTxt.text = title != null ? ToDisplayName(title) : "오브젝트 이름 등";
        descTxt.text = desc != null ? desc : "그에따른 설명";
        descTxt.maxVisibleCharacters = int.MaxValue;

        if (_isDisplay)
        {
            talkPanel.DOScale(0, duration).SetEase(Ease.OutQuart);
        }
        else
        {
            OpenPanel(false);
        }

        _isDisplay = !_isDisplay;
    }
}

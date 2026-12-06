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
    public const string PlayerName = "필리아";

    private const string LegacyPlayerName = "주인공";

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

    public static bool AnyDisplaying { get; private set; }

    [Header("선택지")]
    [Tooltip("선택지 버튼들을 담은 오브젝트 (TalkCanvas 안). 비워두면 첫 버튼의 부모를 켜고 끈다")]
    [SerializeField] private GameObject selectionPanel;
    [Tooltip("선택지 버튼들. 글자는 버튼 자식의 TMP_Text 에 들어간다. 선택지가 버튼보다 많으면 마지막 버튼을 복제한다")]
    [SerializeField] private List<Button> selectionButtons = new List<Button>();
    [Tooltip("선택지가 떠 있는 동안 게임을 멈춘다 (플레이어 이동 막기)")]
    [SerializeField] private bool pauseWhileSelecting = true;

    [Header("일시정지")]
    [Tooltip("대사창이 떠 있는 동안 Time.timeScale 을 0 으로 해서 적·연출 등 게임 전체를 멈춘다")]
    [SerializeField] private bool pauseWhileTalking = true;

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

    public static bool AnySelecting { get; private set; }

    private Action<int> _onSelected;

    private bool _pausedByTalk;
    private float _timeScaleBeforePause = 1f;

    private bool ShouldPause => (pauseWhileTalking && _isDisplay) || (pauseWhileSelecting && IsSelecting);

    /// <summary>
    /// 대사와 상관없이 게임을 멈추는 창(인벤토리·설정·확대보기·문고리)이 열려 있는지.
    /// 이런 창이 열려 있으면 대사가 끝나도 시간을 되돌리지 않고, 대사 진행도 같이 멈춘다.
    /// </summary>
    public static bool IsOtherPauseOpen()
    {
        return (InventoryManager.instance != null && InventoryManager.instance.IsMenuOpen) ||
               ViewObject.IsOpen || DoorKnob.IsOpen || SettingOnoff.AnyOn || SaveMenuUI_JCY.IsOpen;
    }

    /// <summary>
    /// 대사 진행(글자 출력, 다음 줄 대기, 등장 애니메이션)에 쓰는 시간.
    /// 대사 중에는 Time.timeScale 이 0 이라 실제 시간을 쓰고, 다른 창이 게임을 멈춘 동안은 0.
    /// </summary>
    public static float TalkDeltaTime =>
        !_confirmOverOtherWindows && IsOtherPauseOpen() ? 0f : Time.unscaledDeltaTime;

    [Header("정렬 (설정창 700 < 세이브창 800 < 대사창 900)")]
    [Tooltip("TalkCanvas 의 Sorting Order. 시작할 때 이 값으로 맞춘다 (설정창·세이브창보다 위)")]
    [SerializeField] private int talkCanvasSortingOrder = 900;

    // 확인창은 인벤토리 등이 열린 채로 뜨므로, 그동안은 대사 진행을 멈추지 않는다
    private static bool _confirmOverOtherWindows;

    /// <summary>
    /// 대사창이나 선택지가 떠 있으면 Time.timeScale 을 0 으로 묶어 두고, 둘 다 닫히면 원래 값으로 되돌린다.
    /// 대사 중에 인벤토리 등이 닫히며 timeScale 을 1 로 바꿔도 다시 0 으로 만든다.
    /// </summary>
    private void RefreshPause()
    {
        if (ShouldPause)
        {
            if (!_pausedByTalk)
            {
                _timeScaleBeforePause = Time.timeScale > 0f ? Time.timeScale : 1f;
                _pausedByTalk = true;
            }

            if (Time.timeScale != 0f)
                Time.timeScale = 0f;
            return;
        }

        if (!_pausedByTalk)
            return;

        _pausedByTalk = false;
        // 인벤토리·설정창 등이 아직 열려 있으면 그 창이 닫힐 때 시간을 되돌린다
        if (!IsOtherPauseOpen())
            Time.timeScale = _timeScaleBeforePause;
    }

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
            talkPanel.DOScale(1, duration).SetEase(Ease.OutQuart).SetUpdate(true);   // timeScale 0 이어도 재생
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
        CloseSelection();
        AnyDisplaying = false;
        _confirmOverOtherWindows = false;
        // 대사 중에 씬이 바뀌어도 멈춰 둔 게임 시간이 남지 않게 되돌린다
        if (_pausedByTalk)
        {
            _pausedByTalk = false;
            Time.timeScale = _timeScaleBeforePause;
        }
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
        AnyDisplaying = _isDisplay;
        LockPlayerMovement();
        RefreshPause();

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

        Canvas talkCanvas = GetTalkCanvas();
        if (talkCanvas != null)
            talkCanvas.sortingOrder = talkCanvasSortingOrder;
    }

    private Canvas GetTalkCanvas()
    {
        Canvas canvas = talkPanel != null ? talkPanel.GetComponentInParent<Canvas>(true) : null;
        return canvas != null ? canvas.rootCanvas : null;
    }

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

        RefreshPause();

        return true;
    }

    public void CloseSelection()
    {
        if (!IsSelecting)
            return;

        IsSelecting = false;
        _onSelected = null;
        SetSelectionVisible(false);

        RefreshPause();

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

        if (!visible && selectionButtons != null)
        {
            foreach (Button button in selectionButtons)
            {
                if (button != null)
                    button.gameObject.SetActive(false);
            }
        }
    }

    public void ShowObjectInfo(string title, string description, Action<int> onSelected, params string[] choices)
    {
        StartCoroutine(ShowObjectInfoWithSelectionRoutine(title, description, onSelected, choices));
    }

    private IEnumerator ShowObjectInfoWithSelectionRoutine(string title, string description,
        Action<int> onSelected, string[] choices)
    {
        _isDialogue = false;
        _isTyping = true;
        _closeOnAdvance = false;  
        _skipTypingRequested = false;
        _advanceRequested = false;

        titleTxt.text = ToDisplayName(title);
        descTxt.text = string.Empty;
        descTxt.maxVisibleCharacters = int.MaxValue;

        bool wasDisplayed = _isDisplay;
        _isDisplay = true;
        RefreshPause();
        OpenPanel(wasDisplayed);
        yield return WaitAppear();

        yield return TextTypewriter.Instance.TypeText(
            descTxt,
            description,
            0.06f,
            () => CurrentSpeedMultiplier,
            () => _skipTypingRequested,
            () => TalkDeltaTime);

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

    /// <summary>
    /// 인벤토리·퍼즐 창 등이 열려 있어도 그 위에 선택지 독백을 띄운다 (예: "모든 탭을 닫으시겠습니까?").
    /// 다른 대사나 선택지가 떠 있으면 띄우지 않고 false.
    /// onSelected 는 대사창이 닫힌 뒤 고른 번호로 불린다.
    /// </summary>
    public bool ShowConfirm(string title, string question, Action<int> onSelected, params string[] choices)
    {
        if (_isDisplay || IsSelecting || _confirmOverOtherWindows || choices == null || choices.Length == 0)
            return false;

        StartCoroutine(ShowConfirmRoutine(title, question, onSelected, choices));
        return true;
    }

    private IEnumerator ShowConfirmRoutine(string title, string question, Action<int> onSelected, string[] choices)
    {
        Canvas canvas = GetTalkCanvas();
        int previousOrder = canvas != null ? canvas.sortingOrder : 0;

        int chosen = -1;
        _confirmOverOtherWindows = true;
        if (canvas != null)
            canvas.sortingOrder = Mathf.Max(previousOrder, talkCanvasSortingOrder);

        try
        {
            yield return ShowObjectInfoWithSelectionRoutine(title, question, i => chosen = i, choices);
        }
        finally
        {
            _confirmOverOtherWindows = false;
            if (canvas != null)
                canvas.sortingOrder = previousOrder;
        }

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
        RefreshPause();
        OpenPanel(wasDisplayed);
        yield return WaitAppear();

        yield return TextTypewriter.Instance.TypeText(
            descTxt,
            description,
            0.06f,
            () => CurrentSpeedMultiplier,
            () => _skipTypingRequested,
            () => TalkDeltaTime);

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

        if (dialogue.soundBeforeLine != SoundId.None && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(dialogue.soundBeforeLine);
            if (dialogue.delayAfterSound > 0f)
                yield return new WaitForSecondsRealtime(dialogue.delayAfterSound);
        }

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
                    yield break;   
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
        RefreshPause();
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
            () => _skipTypingRequested,
            () => TalkDeltaTime);
        _isTyping = false;
        _skipTypingRequested = false;
    }

    public IEnumerator WaitForNextLine(float normalDelay)
    {
        float elapsed = 0f;
        float delay = Mathf.Max(0f, normalDelay);
        while (elapsed < delay && !_advanceRequested && _isDisplay)
        {
            elapsed += TalkDeltaTime * CurrentSpeedMultiplier;   // 대사 중엔 timeScale 0 이라 실제 시간 사용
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
        AnyDisplaying = false;
        RefreshPause();
    }

    public void TalkStart(string title = null , string desc = null)
    {
        talkPanel.DOKill();
        titleTxt.text = title != null ? ToDisplayName(title) : "오브젝트 이름 등";
        descTxt.text = desc != null ? desc : "그에따른 설명";
        descTxt.maxVisibleCharacters = int.MaxValue;

        if (_isDisplay)
        {
            talkPanel.DOScale(0, duration).SetEase(Ease.OutQuart).SetUpdate(true);
        }
        else
        {
            OpenPanel(false);
        }

        _isDisplay = !_isDisplay;
    }
}

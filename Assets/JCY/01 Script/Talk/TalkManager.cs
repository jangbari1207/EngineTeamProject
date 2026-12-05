using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class TalkManager : MonoSingleton<TalkManager>
{
    [SerializeField] private RectTransform talkPanel;
    [SerializeField] private float duration;
    [SerializeField] private TextMeshProUGUI titleTxt;
    [SerializeField] private TextMeshProUGUI descTxt;
    [SerializeField] private Button speedButton;
    [SerializeField] private TMP_Text speedButtonLabel;
    [Tooltip("패널 등장 애니메이션. 비워두면 talkPanel 에서 찾음. 없으면 기존 스케일 연출 사용")]
    [SerializeField] private TalkPanelAppearAnim_JCY appearAnim;
    public bool _isDisplay;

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
        base.OnDestroy();
    }

    private void Update()
    {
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

        titleTxt.text = title ?? string.Empty;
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

        yield return ShowTalkRoutine(dialogue.speakerName, dialogue.dialogueText, isLastLine);
    }

    public IEnumerator ShowTalkRoutine(string speakerName, string dialogue, bool isLastLine = true)
    {
        _isDialogue = true;
        _isTyping = true;
        _closeOnAdvance = isLastLine;
        _skipTypingRequested = false;
        _advanceRequested = false;
        talkPanel.DOKill();
        titleTxt.text = speakerName ?? string.Empty;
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
        titleTxt.text = title != null ? title : "오브젝트 이름 등";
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

using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class LetterUI_JCY : MonoBehaviour
{
    public static LetterUI_JCY instance;
    public static bool IsOpen { get; private set; }
    public static LetterItemSO_JCY CurrentLetter { get; private set; }
    public static event Action<LetterItemSO_JCY> Opened;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsOpen = false;
        CurrentLetter = null;
        Opened = null;
    }

    private static int closedFrame = -1;
    public static bool BlocksInput => IsOpen || Time.frameCount == closedFrame;

    private const string NextPageLabel = "다음 장 >";
    private const string PrevPageLabel = "< 앞 장";
    private const string CloseHint = "클릭하거나 Tab 키를 누르면 닫힙니다";
    private const string NextHint = "클릭하면 다음 장으로 넘어갑니다 · Tab 키를 누르면 닫힙니다";

    [SerializeField] private GameObject panel;
    [SerializeField] private Image paperImage;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text bodyText;
    [Tooltip("화면 전체를 덮는 배경 버튼 (누르면 닫힘)")]
    [SerializeField] private Button closeButton;
    [Tooltip("편지 아이템에 편지지가 따로 없을 때 쓰는 기본 편지지")]
    [SerializeField] private Sprite defaultPaper;

    [Header("여러 장 (비워 두면 실행할 때 편지지 위에 자동으로 만든다)")]
    [Tooltip("장 넘기기 버튼. 첫 장~마지막 앞 장에서는 '다음 장', 마지막 장에서는 '앞 장'")]
    [SerializeField] private Button pageButton;
    [SerializeField] private TMP_Text pageButtonText;
    [Tooltip("화면 아래 안내 문구. 비우면 Panel 아래 'Hint' 를 찾는다")]
    [SerializeField] private TMP_Text hintText;

    private int openedFrame = -1;
    private int pageIndex;

    private void Awake()
    {
        instance = this;
        IsOpen = false;
        CurrentLetter = null;
        if (panel != null) panel.SetActive(false);

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(OnBackgroundClick);
            closeButton.onClick.RemoveListener(Close);
            closeButton.onClick.AddListener(OnBackgroundClick);
        }

        if (hintText == null && panel != null)
        {
            Transform hint = panel.transform.Find("Hint");
            if (hint != null) hintText = hint.GetComponent<TMP_Text>();
        }

        if (pageButton != null)
        {
            if (pageButtonText == null) pageButtonText = pageButton.GetComponentInChildren<TMP_Text>(true);
            pageButton.onClick.RemoveListener(OnPageButtonClick);
            pageButton.onClick.AddListener(OnPageButtonClick);
            pageButton.gameObject.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
            IsOpen = false;
            CurrentLetter = null;
        }
    }

    public static bool Open(LetterItemSO_JCY letter)
    {
        if (letter == null) return false;

        LetterUI_JCY ui = instance != null
            ? instance
            : FindFirstObjectByType<LetterUI_JCY>(FindObjectsInactive.Include);

        if (ui == null)
        {
            Debug.LogWarning("[LetterUI_JCY] 씬에 편지 화면이 없습니다. Tools > JCY > 편지 화면 만들기 로 추가해 주세요.");
            return false;
        }

        ui.Show(letter);
        return true;
    }

    private void Show(LetterItemSO_JCY letter)
    {
        if (paperImage != null)
        {
            Sprite paper = letter.paperSprite != null ? letter.paperSprite : defaultPaper;
            if (paper != null) paperImage.sprite = paper;
        }

        if (titleText != null)
        {
            bool hasTitle = !string.IsNullOrWhiteSpace(letter.letterTitle);
            titleText.text = hasTitle ? letter.letterTitle : "";
            titleText.gameObject.SetActive(hasTitle);
        }

        if (!gameObject.activeSelf) gameObject.SetActive(true);
        if (panel != null) panel.SetActive(true);
        IsOpen = true;
        CurrentLetter = letter;
        openedFrame = Time.frameCount;

        if (letter.PageCount > 1) EnsurePageButton();
        ShowPage(0);

        Opened?.Invoke(letter);
    }

    private void ShowPage(int index)
    {
        LetterItemSO_JCY letter = CurrentLetter;
        if (letter == null) return;

        int count = letter.PageCount;
        pageIndex = Mathf.Clamp(index, 0, count - 1);

        if (bodyText != null)
            bodyText.text = letter.GetPage(pageIndex);

        bool multiPage = count > 1;
        bool hasNext = pageIndex < count - 1;

        if (pageButton != null)
        {
            pageButton.gameObject.SetActive(multiPage);
            if (pageButtonText != null)
                pageButtonText.text = hasNext ? NextPageLabel : PrevPageLabel;
        }

        if (hintText != null)
            hintText.text = hasNext ? NextHint : CloseHint;
    }

    private bool HasNextPage => CurrentLetter != null && pageIndex < CurrentLetter.PageCount - 1;

    private void NextPage()
    {
        if (HasNextPage) ShowPage(pageIndex + 1);
    }

    private void PrevPage()
    {
        if (pageIndex > 0) ShowPage(pageIndex - 1);
    }

    private void OnPageButtonClick()
    {
        if (!IsOpen) return;
        if (HasNextPage) NextPage();
        else PrevPage();
    }

    private void OnBackgroundClick()
    {
        if (!IsOpen) return;
        if (HasNextPage) NextPage();
        else Close();
    }

    public void Close()
    {
        if (!IsOpen) return;
        if (panel != null) panel.SetActive(false);
        IsOpen = false;
        CurrentLetter = null;
        pageIndex = 0;
        closedFrame = Time.frameCount;
    }

    private void Update()
    {
        if (!IsOpen || Time.frameCount == openedFrame) return;

        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (kb.tabKey.wasPressedThisFrame)
        {
            Close();
            return;
        }

        if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame ||
            kb.numpadEnterKey.wasPressedThisFrame)
        {
            OnBackgroundClick();
            return;
        }

        if (kb.rightArrowKey.wasPressedThisFrame) NextPage();
        else if (kb.leftArrowKey.wasPressedThisFrame) PrevPage();
    }

    private void EnsurePageButton()
    {
        if (pageButton != null) return;

        Transform parent = paperImage != null ? paperImage.transform : (panel != null ? panel.transform : transform);
        TMP_FontAsset font = bodyText != null ? bodyText.font : null;
        Color ink = bodyText != null ? bodyText.color : new Color32(0x3a, 0x2a, 0x20, 0xff);

        pageButton = CreatePageButton(parent, font, ink, out pageButtonText);
        pageButton.onClick.AddListener(OnPageButtonClick);
    }

    public static Button CreatePageButton(Transform paper, TMP_FontAsset font, Color ink, out TMP_Text label)
    {
        GameObject go = new GameObject("PageButton", typeof(RectTransform));
        go.layer = paper.gameObject.layer;
        go.transform.SetParent(paper, false);

        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0.50f, 0.035f);
        rt.anchorMax = new Vector2(0.86f, 0.10f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);

        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.color = ink;
        text.alignment = TextAlignmentOptions.Right;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.enableAutoSizing = true;
        text.fontSizeMin = 14;
        text.fontSizeMax = 30;
        text.fontStyle = FontStyles.Bold | FontStyles.Underline;
        text.raycastTarget = true;
        text.text = NextPageLabel;

        Button button = go.AddComponent<Button>();
        button.targetGraphic = text;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.7f);
        colors.pressedColor = new Color(1f, 1f, 1f, 0.5f);
        colors.selectedColor = Color.white;
        button.colors = colors;
        Navigation nav = button.navigation;
        nav.mode = Navigation.Mode.None;
        button.navigation = nav;

        go.SetActive(false);
        label = text;
        return button;
    }
}

using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 편지 읽기 화면. 인벤토리에서 편지를 누르면 LetterUI_JCY.Open(편지) 으로 열린다.
/// 이 스크립트는 항상 켜져 있는 오브젝트에 두고, 실제 화면은 panel 로 켜고 끈다.
/// 씬에 만들기 : Tools > JCY > 편지 화면 만들기
/// 닫기 : 화면 아무 곳이나 클릭 / Tab / Space / Enter
/// (Esc 는 설정창(SettingOnoff)이 쓰고 있어서 닫기 키로 쓰지 않는다)
/// 여러 장인 편지(nextPages 가 있는 편지) : 편지지 오른쪽 아래 버튼으로 장을 넘긴다.
///   마지막 장이 아니면 클릭 / Space / Enter 도 다음 장으로 넘어가고, 마지막 장에서 닫힌다.
///   ← → 키로도 넘길 수 있고, Tab 은 언제나 바로 닫는다.
/// </summary>
public class LetterUI_JCY : MonoBehaviour
{
    public static LetterUI_JCY instance;
    public static bool IsOpen { get; private set; }
    /// <summary>지금 열려 있는 편지 (닫혀 있으면 null)</summary>
    public static LetterItemSO_JCY CurrentLetter { get; private set; }
    /// <summary>편지를 열 때마다 불린다 (예: 집사의 노트를 읽으면 눈 변형 해금)</summary>
    public static event Action<LetterItemSO_JCY> Opened;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsOpen = false;
        CurrentLetter = null;
        Opened = null;
    }

    // 편지를 Tab 으로 닫은 그 프레임에 인벤토리까지 같이 닫히지 않게 막는다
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

    /// <summary>편지 화면을 연다. 씬에 편지 화면이 없으면 false.</summary>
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

    // 버튼 하나로 넘긴다 : 다음 장이 있으면 다음 장, 마지막 장이면 앞 장
    private void OnPageButtonClick()
    {
        if (!IsOpen) return;
        if (HasNextPage) NextPage();
        else PrevPage();
    }

    // 배경(편지지 포함)을 누르면 : 다음 장이 남아 있으면 넘기고, 마지막 장이면 닫는다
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

    // 씬에 장 넘기기 버튼이 없으면 편지지 오른쪽 아래(접힌 귀퉁이 옆)에 만든다
    private void EnsurePageButton()
    {
        if (pageButton != null) return;

        Transform parent = paperImage != null ? paperImage.transform : (panel != null ? panel.transform : transform);
        TMP_FontAsset font = bodyText != null ? bodyText.font : null;
        Color ink = bodyText != null ? bodyText.color : new Color32(0x3a, 0x2a, 0x20, 0xff);

        pageButton = CreatePageButton(parent, font, ink, out pageButtonText);
        pageButton.onClick.AddListener(OnPageButtonClick);
    }

    /// <summary>
    /// 장 넘기기 버튼을 만든다 (편지지 오른쪽 아래). 에디터의 '편지 화면 만들기' 도 이걸 쓴다.
    /// 글자 자체가 눌리는 버튼이라 배경 그림은 없다.
    /// </summary>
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
        text.raycastTarget = true;   // 글자 영역을 눌러야 버튼이 눌린다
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

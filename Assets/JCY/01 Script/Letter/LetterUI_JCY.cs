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
/// </summary>
public class LetterUI_JCY : MonoBehaviour
{
    public static LetterUI_JCY instance;
    public static bool IsOpen { get; private set; }

    // 편지를 Tab 으로 닫은 그 프레임에 인벤토리까지 같이 닫히지 않게 막는다
    private static int closedFrame = -1;
    public static bool BlocksInput => IsOpen || Time.frameCount == closedFrame;

    [SerializeField] private GameObject panel;
    [SerializeField] private Image paperImage;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text bodyText;
    [Tooltip("화면 전체를 덮는 배경 버튼 (누르면 닫힘)")]
    [SerializeField] private Button closeButton;
    [Tooltip("편지 아이템에 편지지가 따로 없을 때 쓰는 기본 편지지")]
    [SerializeField] private Sprite defaultPaper;

    private int openedFrame = -1;

    private void Awake()
    {
        instance = this;
        IsOpen = false;
        if (panel != null) panel.SetActive(false);

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(Close);
            closeButton.onClick.AddListener(Close);
        }
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
            IsOpen = false;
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

        if (bodyText != null)
            bodyText.text = letter.letterBody;

        if (!gameObject.activeSelf) gameObject.SetActive(true);
        if (panel != null) panel.SetActive(true);
        IsOpen = true;
        openedFrame = Time.frameCount;
    }

    public void Close()
    {
        if (!IsOpen) return;
        if (panel != null) panel.SetActive(false);
        IsOpen = false;
        closedFrame = Time.frameCount;
    }

    private void Update()
    {
        if (!IsOpen || Time.frameCount == openedFrame) return;

        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (kb.tabKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame ||
            kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
            Close();
    }
}

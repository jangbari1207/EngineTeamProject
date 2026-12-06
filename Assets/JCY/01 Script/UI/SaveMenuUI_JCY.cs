using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// 쯔꾸르풍 세이브창. 파일 3개 (AutoSave / Save 1 / Save 2).
/// - 슬롯을 좌클릭하면 오른쪽에 [이동하기] [덮어쓰기] 버튼이 뜬다.
/// - 이동하기 : 그 세이브를 불러와 씬을 다시 로드한다.
/// - 덮어쓰기 : 지금 상태를 그 파일에 저장한다. AutoSave 는 덮어쓸 수 없다
///   (AutoSave 는 SaveManager_JCY 가 게임 시작 / 씬 로드 / 종료 때만 저장).
/// - Esc 나 우클릭 : 버튼이 떠 있으면 버튼만 닫고, 아니면 세이브창을 닫는다.
/// - 시작 창 : 게임을 켰을 때 세이브 파일이 있으면 SaveManager_JCY 가 띄운다.
///   파일을 골라 [이동하기] 로 이어하거나, 위쪽 [처음부터] 로 새로 시작한다 (고르기 전에는 닫히지 않음).
/// - 타이틀 창 : 타이틀의 [Continue] 버튼(TitleContinueButton_JCY)이 띄운다. 불러오기만 되고 Esc 로 닫힌다.
/// - 각 파일 오른쪽 위에 저장한 위치를 1층 / 2층 / 3층 으로만 보여 준다 (Floor Labels).
///
/// 씬에 따로 놓지 않아도 게임이 시작되면 자동으로 하나 만들어진다 (씬을 넘어가도 유지).
/// 여는 방법 : 열기 키(기본 F2) 또는 버튼에 SaveMenuOpenButton_JCY 를 붙이거나 SaveMenuUI_JCY.OpenMenu() 호출.
/// 그림은 Resources/SaveUI 폴더의 스프라이트를 쓴다 (원본 .aseprite 는 02 Sprite/UI_Save).
/// </summary>
public class SaveMenuUI_JCY : MonoBehaviour
{
    private static SaveMenuUI_JCY _instance;
    private static int _closedFrame = -1;

    /// <summary>세이브창이 열려 있는지</summary>
    public static bool IsOpen { get; private set; }

    /// <summary>이번 프레임의 Esc 를 세이브창이 썼는지 (설정창이 같이 열리고 닫히지 않게)</summary>
    public static bool BlocksEscape => IsOpen || _closedFrame == Time.frameCount;

    [Header("열기")]
    [SerializeField] private bool useOpenKey = true;
    [SerializeField] private Key openKey = Key.F2;

    [Header("파일 (AutoSave 번호는 SaveManager_JCY 의 Auto Save Slot)")]
    [SerializeField] private string autoSaveName = "AutoSave";
    [Tooltip("직접 저장하는 파일 번호. 이름은 'Save 1', 'Save 2' 처럼 순서대로 붙는다")]
    [SerializeField] private int[] manualSlots = { 1, 2 };
    [SerializeField] private string manualSaveNameFormat = "Save {0}";

    [Header("문구")]
    [SerializeField] private string headerText = "어느 파일을 선택하시겠습니까?";
    [SerializeField] private string closeHintText = "Esc · 우클릭 : 닫기";
    [SerializeField] private string loadText = "이동하기";
    [SerializeField] private string overwriteText = "덮어쓰기";
    [SerializeField] private string emptyText = "비어 있음";
    [SerializeField] private string savedMessage = "{0} 에 저장했습니다.";
    [SerializeField] private string saveFailedMessage = "저장하지 못했습니다.";
    [SerializeField] private string cannotSaveMessage = "여기서는 저장할 수 없습니다.";
    [SerializeField] private string loadFailedMessage = "불러오지 못했습니다.";
    [SerializeField] private string autoSaveLockedMessage = "AutoSave 는 덮어쓸 수 없습니다.";

    [Header("시작 창 문구 (게임을 켰을 때 세이브가 있으면)")]
    [SerializeField] private string startHeaderText = "이어서 할 파일을 고르세요";
    [SerializeField] private string newGameText = "처음부터";
    [SerializeField, Min(0.5f)] private float messageSeconds = 2f;

    [Header("위치 표시 (씬 이름 → 층)")]
    [Tooltip("위에서부터 차례로 비교한다. 맞는 게 없으면 위치를 비워 둔다")]
    [SerializeField] private FloorLabel[] floorLabels =
    {
        new FloorLabel { sceneNameContains = "First", label = "1층" },
        new FloorLabel { sceneNameContains = "Second", label = "2층" },
        new FloorLabel { sceneNameContains = "Third", label = "3층" },
    };

    [Header("모양")]
    [Tooltip("비우면 게임에서 쓰는 한글 폰트(NanumSquareRound → HCRDotum 순)를 찾아 쓴다")]
    [SerializeField] private TMP_FontAsset font;
    [Tooltip("세이브창 캔버스의 Sorting Order (설정창 700 < 세이브창 800 < 대사창 900)")]
    [SerializeField] private int sortingOrder = 800;
    [Tooltip("스프라이트 1픽셀을 화면(1920x1080 기준) 몇 칸으로 그릴지")]
    [SerializeField, Min(1f)] private float pixelScale = 4f;

    private const string SpriteFolder = "SaveUI/";

    private static readonly Color TextColor = new Color32(0xEC, 0xF1, 0xFA, 0xFF);
    private static readonly Color FaintColor = new Color32(0x8C, 0x9B, 0xBC, 0xFF);
    private static readonly Color SelectedTextColor = new Color32(0x3A, 0x26, 0x12, 0xFF);
    private static readonly Color SelectedFaintColor = new Color32(0x6E, 0x52, 0x36, 0xFF);
    private static readonly Color DisabledTextColor = new Color32(0x6A, 0x6F, 0x7E, 0xFF);
    private static readonly Color MessageColor = new Color32(0xF0, 0xE0, 0xC8, 0xFF);

    private class SlotView
    {
        public int slot;
        public string displayName;
        public bool isAuto;
        public bool hasSave;
        public RectTransform rect;
        public Button button;
        public Image image;
        public Image cursor;
        public TMP_Text nameText;
        public TMP_Text dateText;
        public TMP_Text timeText;
        public TMP_Text floorText;
    }

    [Serializable]
    private struct FloorLabel
    {
        [Tooltip("저장된 씬 이름에 이 글자가 들어 있으면 (대소문자 무시)")]
        public string sceneNameContains;
        [Tooltip("세이브창에 보일 위치")]
        public string label;
    }

    private GameObject root;
    private Canvas canvas;
    private TMP_Text header;
    private RectTransform commandPopup;
    private Button loadButton;
    private Button overwriteButton;
    private TMP_Text loadLabel;
    private TMP_Text overwriteLabel;
    private readonly List<SlotView> slots = new List<SlotView>();
    private SlotView selected;
    private TMP_Text hintText;
    private Button newGameButton;
    // 시작 모드: 게임을 켰을 때 뜨는 창. 불러오기만 되고, [처음부터] 를 고르기 전에는 닫히지 않는다
    private bool startMode;
    // 타이틀 모드: 타이틀의 [Continue] 로 연 창. 불러오기만 되고, Esc·우클릭으로 닫을 수 있다
    private bool titleMode;
    private bool LoadOnly => startMode || titleMode;
    private float messageUntil;
    private float timeScaleBeforeOpen = 1f;

    private Sprite windowSprite, slotSprite, slotHoverSprite, slotSelectedSprite;
    private Sprite buttonSprite, buttonHoverSprite, buttonPressedSprite, buttonDisabledSprite;
    private Sprite cursorSprite;

    // ───────── 자동 생성 ─────────

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsOpen = false;
        _closedFrame = -1;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateIfMissing()
    {
        GetOrCreate();
    }

    private static SaveMenuUI_JCY GetOrCreate()
    {
        if (_instance != null)
            return _instance;

        SaveMenuUI_JCY found = FindFirstObjectByType<SaveMenuUI_JCY>();
        if (found != null)
            return found;

        return new GameObject("SaveMenuUI_JCY").AddComponent<SaveMenuUI_JCY>();
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        if (transform.parent != null)
            transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        if (_instance != this)
            return;

        _instance = null;
        if (IsOpen)
        {
            IsOpen = false;
            Time.timeScale = 1f;
        }
    }

    /// <summary>어디서든 세이브창 열기 (버튼 OnClick 등)</summary>
    public static void OpenMenu()
    {
        GetOrCreate().Open();
    }

    /// <summary>게임 시작 때 이어하기 / 처음부터 를 고르는 창 (SaveManager_JCY 가 부른다)</summary>
    public static void OpenStartMenu()
    {
        GetOrCreate().Open(true);
    }

    /// <summary>
    /// 타이틀의 [Continue] 버튼: 이어서 할 파일을 고르는 창 (불러오기만, Esc 로 닫기).
    /// 파일을 고르면 저장된 층으로 이동해서 위치·아이템·문 상태 등을 복원한다.
    /// </summary>
    public static void OpenTitleLoadMenu()
    {
        GetOrCreate().Open(false, true);
    }

    /// <summary>열려 있으면 닫기 (시작 창은 고르기 전에는 닫지 않는다)</summary>
    public static void CloseMenu()
    {
        if (_instance != null && !_instance.startMode)
            _instance.Close();
    }

    // ───────── 입력 ─────────

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (!IsOpen)
        {
            if (useOpenKey && keyboard != null && keyboard[openKey].wasPressedThisFrame && CanOpenByKey())
                Open();
            return;
        }

        bool back = (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
                    (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame);
        if (back)
            Back();

        if (messageUntil > 0f && Time.unscaledTime >= messageUntil)
        {
            messageUntil = 0f;
            SetHeader(CurrentHeaderText, TextColor);
        }
    }

    private static bool CanOpenByKey()
    {
        // 대사·선택지 중이거나 다른 창이 열려 있으면 키로는 열지 않는다
        if (TalkManager.AnyDisplaying || TalkManager.AnySelecting)
            return false;
        if (CloseAllPanels_JCY.IsAnyPanelOpen())
            return false;

        EventSystem eventSystem = EventSystem.current;
        GameObject selectedObject = eventSystem != null ? eventSystem.currentSelectedGameObject : null;
        TMP_InputField input = selectedObject != null ? selectedObject.GetComponent<TMP_InputField>() : null;
        return input == null || !input.isFocused;
    }

    private void Back()
    {
        if (selected != null)
            Deselect();
        else if (!startMode)
            Close();
    }

    private string CurrentHeaderText => LoadOnly ? startHeaderText : headerText;

    // ───────── 열기 / 닫기 ─────────

    public void Open()
    {
        Open(false);
    }

    private void Open(bool asStartMenu, bool asTitleMenu = false)
    {
        if (IsOpen)
        {
            // 일반 세이브창이 열려 있는데 시작 창 / 타이틀 창을 띄우라고 하면 모드만 바꾼다
            if ((asStartMenu && !startMode) || (asTitleMenu && !titleMode))
            {
                startMode = asStartMenu;
                titleMode = asTitleMenu && !asStartMenu;
                Deselect();
                ApplyMode();
            }
            return;
        }

        if (SaveManager_JCY.Instance == null)
            return;

        EnsureBuilt();
        EnsureEventSystem();
        canvas.sortingOrder = sortingOrder;

        timeScaleBeforeOpen = Time.timeScale;
        Time.timeScale = 0f;
        IsOpen = true;
        startMode = asStartMenu;
        titleMode = asTitleMenu && !asStartMenu;

        root.SetActive(true);
        Deselect();
        messageUntil = 0f;
        ApplyMode();
        RefreshSlots();
    }

    private void ApplyMode()
    {
        SetHeader(CurrentHeaderText, TextColor);
        hintText.gameObject.SetActive(!startMode);
        newGameButton.gameObject.SetActive(startMode);
        ResetButtonLabel(newGameButton);
        UpdateCommandButtons();
    }

    public void Close()
    {
        if (!IsOpen)
            return;

        IsOpen = false;
        startMode = false;
        titleMode = false;
        _closedFrame = Time.frameCount;
        Deselect();
        root.SetActive(false);

        // 설정창처럼 게임을 멈추는 다른 창 위에서 열었으면 그대로 멈춰 둔다
        Time.timeScale = TalkManager.IsOtherPauseOpen() ? 0f : (timeScaleBeforeOpen > 0f ? timeScaleBeforeOpen : 1f);

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    // ───────── 슬롯 ─────────

    private void RefreshSlots()
    {
        SaveManager_JCY manager = SaveManager_JCY.Instance;
        foreach (SlotView view in slots)
        {
            view.hasSave = manager != null && manager.HasSave(view.slot);
            view.nameText.text = view.displayName;

            if (view.hasSave && manager.TryGetSaveInfo(view.slot, out SaveData_JCY info))
            {
                view.dateText.text = FormatDate(info.savedAt);
                view.timeText.text = FormatPlayTime(info.playTime);
                view.floorText.text = GetFloorLabel(info.sceneName);
            }
            else
            {
                view.hasSave = false;
                view.dateText.text = emptyText;
                view.timeText.text = "";
                view.floorText.text = "";
            }

            ApplySlotLook(view, view == selected);
        }
    }

    private void OnSlotClicked(SlotView view)
    {
        if (selected == view)
        {
            Deselect();
            return;
        }

        // 비어 있는 AutoSave 는 할 수 있는 게 없고, 시작·타이틀 창에서는 불러오기만 되므로 빈 파일은 못 고른다
        if (!view.hasSave && (view.isAuto || LoadOnly))
            return;

        SlotView previous = selected;
        selected = view;
        if (previous != null)
            ApplySlotLook(previous, false);
        ApplySlotLook(view, true);

        commandPopup.SetParent(view.rect, false);
        commandPopup.gameObject.SetActive(true);
        commandPopup.SetAsLastSibling();
        UpdateCommandButtons();

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    private void Deselect()
    {
        SlotView previous = selected;
        selected = null;
        if (previous != null)
            ApplySlotLook(previous, false);

        if (commandPopup != null)
        {
            commandPopup.gameObject.SetActive(false);
            commandPopup.SetParent(root.transform, false);
        }
    }

    private void ApplySlotLook(SlotView view, bool isSelected)
    {
        // 선택된 슬롯은 마우스를 올려도 베이지색 그대로 (스프라이트 바꾸기 끄기)
        view.image.overrideSprite = null;
        view.image.sprite = isSelected ? slotSelectedSprite : slotSprite;
        view.button.transition = isSelected ? Selectable.Transition.None : Selectable.Transition.SpriteSwap;

        view.cursor.gameObject.SetActive(isSelected);
        view.nameText.color = isSelected ? SelectedTextColor : TextColor;
        view.dateText.color = isSelected ? SelectedFaintColor : FaintColor;
        view.timeText.color = isSelected ? SelectedTextColor : TextColor;
        view.floorText.color = isSelected ? SelectedTextColor : TextColor;
    }

    private void UpdateCommandButtons()
    {
        // 시작·타이틀 창에서는 [덮어쓰기] 를 숨기고 [이동하기] 하나만 (창 높이도 버튼 하나만큼)
        overwriteButton.gameObject.SetActive(!LoadOnly);
        commandPopup.sizeDelta = new Vector2(commandPopup.sizeDelta.x, LoadOnly ? 104f : 176f);

        if (selected == null)
            return;

        SetButtonEnabled(loadButton, loadLabel, selected.hasSave);
        SetButtonEnabled(overwriteButton, overwriteLabel, !selected.isAuto);
    }

    private static void ResetButtonLabel(Button button)
    {
        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
            label.color = button.interactable ? TextColor : DisabledTextColor;
    }

    private static void SetButtonEnabled(Button button, TMP_Text label, bool enabled)
    {
        button.interactable = enabled;
        label.color = enabled ? TextColor : DisabledTextColor;
    }

    // ───────── 이동하기 / 덮어쓰기 ─────────

    private void OnLoadClicked()
    {
        if (selected == null || !selected.hasSave)
            return;

        SaveManager_JCY manager = SaveManager_JCY.Instance;
        if (manager == null)
            return;

        int slot = selected.slot;
        bool wasStartMode = startMode;
        bool wasTitleMode = titleMode;
        Close();

        // 시작 창: 방금 켠 씬이라 다시 로드하지 않고 바로 복원 (다른 씬이면 그 씬으로 이동)
        // 타이틀 창: 저장된 층으로 이동해서 위치·아이템·문 상태 등을 복원
        // 게임 중: 그 세이브를 토대로 씬을 처음부터 다시 로드한 뒤 복원
        bool ok;
        try
        {
            if (wasStartMode)
                ok = manager.ContinueFromStart(slot);
            else if (wasTitleMode)
                ok = manager.ContinueFromTitle(slot);
            else
                ok = manager.Load(slot, true);
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveMenuUI_JCY] 불러오기 중 오류 (slot {slot}) : {e}");
            ok = false;
        }

        if (!ok)
        {
            Open(wasStartMode, wasTitleMode);
            ShowMessage(loadFailedMessage);
        }
    }

    private void OnNewGameClicked()
    {
        if (!startMode)
            return;

        SaveManager_JCY manager = SaveManager_JCY.Instance;
        Close();
        if (manager != null)
            manager.StartNewGame();
    }

    private void OnOverwriteClicked()
    {
        if (selected == null)
            return;

        if (selected.isAuto)
        {
            ShowMessage(autoSaveLockedMessage);
            return;
        }

        SaveManager_JCY manager = SaveManager_JCY.Instance;
        if (manager == null)
            return;

        // 타이틀·사망 화면처럼 플레이어가 없는 곳에서는 저장하지 않는다 (AutoSave 와 같은 기준)
        if (GameObject.FindGameObjectWithTag("Player") == null)
        {
            ShowMessage(cannotSaveMessage);
            return;
        }

        bool ok = manager.Save(selected.slot);
        RefreshSlots();
        UpdateCommandButtons();
        ShowMessage(ok ? string.Format(savedMessage, selected.displayName) : saveFailedMessage);
    }

    private void ShowMessage(string message)
    {
        SetHeader(message, MessageColor);
        messageUntil = Time.unscaledTime + messageSeconds;
    }

    private void SetHeader(string text, Color color)
    {
        if (header == null)
            return;
        header.text = text;
        header.color = color;
    }

    private static string FormatPlayTime(float seconds)
    {
        int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
        return $"{total / 3600:00}:{total / 60 % 60:00}:{total % 60:00}";
    }

    /// <summary>저장된 씬 이름을 1층 / 2층 / 3층 처럼 층으로만 바꾼다</summary>
    private string GetFloorLabel(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName) || floorLabels == null)
            return "";

        foreach (FloorLabel floor in floorLabels)
        {
            if (!string.IsNullOrEmpty(floor.sceneNameContains) &&
                sceneName.IndexOf(floor.sceneNameContains, StringComparison.OrdinalIgnoreCase) >= 0)
                return floor.label;
        }
        return "";
    }

    private static string FormatDate(string savedAt)
    {
        // SaveManager_JCY 가 "yyyy-MM-dd HH:mm:ss" 로 저장한다
        if (DateTime.TryParseExact(savedAt, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime time))
            return time.ToString("yyyy.MM.dd  HH:mm", CultureInfo.InvariantCulture);
        return savedAt ?? "";
    }

    // ───────── 화면 만들기 ─────────

    private void EnsureBuilt()
    {
        if (root != null)
            return;

        LoadSprites();
        TMP_FontAsset useFont = FindFont();

        // 캔버스
        root = new GameObject("SaveMenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // 반투명 검정 바닥 (뒤쪽 클릭 막기, 누르면 버튼만 닫기)
        Image dim = CreateImage("Dim", root.transform, null, false);
        Stretch(dim.rectTransform);
        dim.color = new Color(0f, 0f, 0f, 0.6f);
        Button dimButton = dim.gameObject.AddComponent<Button>();
        dimButton.transition = Selectable.Transition.None;
        dimButton.navigation = new Navigation { mode = Navigation.Mode.None };
        dimButton.onClick.AddListener(Deselect);

        RectTransform panel = CreateRect("Panel", root.transform);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(1280f, 816f);

        // 위쪽 안내 창
        Image headerWindow = CreateImage("Header", panel, windowSprite, true);
        RectTransform headerRect = headerWindow.rectTransform;
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.anchoredPosition = Vector2.zero;
        headerRect.sizeDelta = new Vector2(0f, 112f);

        header = CreateText("Text", headerRect, headerText, useFont, 44f, TextAlignmentOptions.MidlineLeft);
        Stretch(header.rectTransform, 44f, 44f, 0f, 0f);

        hintText = CreateText("Hint", headerRect, closeHintText, useFont, 28f, TextAlignmentOptions.MidlineRight);
        Stretch(hintText.rectTransform, 44f, 44f, 0f, 0f);
        hintText.color = FaintColor;

        // 시작 창에서만 보이는 [처음부터] 버튼 (안내 창 오른쪽)
        newGameButton = CreateCommandButton("NewGame", headerRect, newGameText, 0f, useFont, out _);
        RectTransform newGameRect = (RectTransform)newGameButton.transform;
        newGameRect.anchorMin = newGameRect.anchorMax = new Vector2(1f, 0.5f);
        newGameRect.pivot = new Vector2(1f, 0.5f);
        newGameRect.anchoredPosition = new Vector2(-24f, 0f);
        newGameButton.onClick.AddListener(OnNewGameClicked);
        newGameButton.gameObject.SetActive(false);

        // 파일 목록 창
        Image listWindow = CreateImage("List", panel, windowSprite, true);
        RectTransform listRect = listWindow.rectTransform;
        listRect.anchorMin = new Vector2(0f, 0f);
        listRect.anchorMax = new Vector2(1f, 0f);
        listRect.pivot = new Vector2(0.5f, 0f);
        listRect.anchoredPosition = Vector2.zero;
        listRect.sizeDelta = new Vector2(0f, 688f);

        BuildSlots(listRect, useFont);
        BuildCommandPopup(useFont);

        root.SetActive(false);
    }

    private void BuildSlots(RectTransform list, TMP_FontAsset useFont)
    {
        const float padding = 24f;
        const float slotHeight = 208f;
        const float gap = 8f;

        SaveManager_JCY manager = SaveManager_JCY.Instance;
        int autoSlot = manager != null ? manager.AutoSaveSlot : 0;

        List<(int slot, string name, bool isAuto)> entries = new List<(int, string, bool)>
        {
            (autoSlot, autoSaveName, true)
        };
        for (int i = 0; i < manualSlots.Length; i++)
        {
            if (manualSlots[i] == autoSlot)
            {
                Debug.LogWarning($"[SaveMenuUI_JCY] Save {i + 1} 의 번호({manualSlots[i]})가 AutoSave 번호와 같아서 뺐습니다.");
                continue;
            }
            entries.Add((manualSlots[i], string.Format(manualSaveNameFormat, i + 1), false));
        }

        for (int i = 0; i < entries.Count; i++)
        {
            SlotView view = new SlotView
            {
                slot = entries[i].slot,
                displayName = entries[i].name,
                isAuto = entries[i].isAuto
            };

            view.image = CreateImage("Slot_" + view.displayName, list, slotSprite, true);
            view.rect = view.image.rectTransform;
            view.rect.anchorMin = new Vector2(0f, 1f);
            view.rect.anchorMax = new Vector2(1f, 1f);
            view.rect.pivot = new Vector2(0.5f, 1f);
            view.rect.anchoredPosition = new Vector2(0f, -padding - i * (slotHeight + gap));
            view.rect.sizeDelta = new Vector2(-padding * 2f, slotHeight);

            view.button = view.image.gameObject.AddComponent<Button>();
            view.button.targetGraphic = view.image;
            view.button.transition = Selectable.Transition.SpriteSwap;
            view.button.spriteState = new SpriteState
            {
                highlightedSprite = slotHoverSprite,
                pressedSprite = slotHoverSprite,
                selectedSprite = null,
                disabledSprite = null
            };
            view.button.navigation = new Navigation { mode = Navigation.Mode.None };
            SlotView captured = view;
            view.button.onClick.AddListener(() => OnSlotClicked(captured));

            view.cursor = CreateImage("Cursor", view.rect, cursorSprite, false);
            RectTransform cursorRect = view.cursor.rectTransform;
            cursorRect.anchorMin = cursorRect.anchorMax = new Vector2(0f, 1f);
            cursorRect.pivot = new Vector2(0f, 1f);
            cursorRect.anchoredPosition = new Vector2(20f, -34f);
            cursorRect.sizeDelta = new Vector2(8f, 8f) * pixelScale;
            view.cursor.raycastTarget = false;

            view.nameText = CreateText("Name", view.rect, view.displayName, useFont, 44f, TextAlignmentOptions.TopLeft);
            PlaceTopLeft(view.nameText.rectTransform, new Vector2(64f, -22f), new Vector2(380f, 60f));

            view.dateText = CreateText("Date", view.rect, "", useFont, 32f, TextAlignmentOptions.TopLeft);
            PlaceTopLeft(view.dateText.rectTransform, new Vector2(64f, -88f), new Vector2(380f, 48f));

            view.timeText = CreateText("PlayTime", view.rect, "", useFont, 44f, TextAlignmentOptions.BottomRight);
            RectTransform timeRect = view.timeText.rectTransform;
            timeRect.anchorMin = timeRect.anchorMax = new Vector2(1f, 0f);
            timeRect.pivot = new Vector2(1f, 0f);
            timeRect.anchoredPosition = new Vector2(-32f, 22f);
            timeRect.sizeDelta = new Vector2(360f, 60f);

            // 저장한 위치 (1층 / 2층 / 3층) : 오른쪽 위
            view.floorText = CreateText("Floor", view.rect, "", useFont, 44f, TextAlignmentOptions.TopRight);
            RectTransform floorRect = view.floorText.rectTransform;
            floorRect.anchorMin = floorRect.anchorMax = new Vector2(1f, 1f);
            floorRect.pivot = new Vector2(1f, 1f);
            floorRect.anchoredPosition = new Vector2(-32f, -22f);
            floorRect.sizeDelta = new Vector2(360f, 60f);

            slots.Add(view);
        }
    }

    private void BuildCommandPopup(TMP_FontAsset useFont)
    {
        Image popup = CreateImage("CommandPopup", root.transform, windowSprite, true);
        commandPopup = popup.rectTransform;
        // 슬롯 오른쪽, 플레이 시간 왼쪽에 붙는다 (선택할 때 그 슬롯 자식으로 옮김)
        commandPopup.anchorMin = commandPopup.anchorMax = new Vector2(1f, 0.5f);
        commandPopup.pivot = new Vector2(1f, 0.5f);
        commandPopup.anchoredPosition = new Vector2(-420f, 0f);
        commandPopup.sizeDelta = new Vector2(336f, 176f);

        loadButton = CreateCommandButton("Load", commandPopup, loadText, -20f, useFont, out loadLabel);
        loadButton.onClick.AddListener(OnLoadClicked);

        overwriteButton = CreateCommandButton("Overwrite", commandPopup, overwriteText, -92f, useFont, out overwriteLabel);
        overwriteButton.onClick.AddListener(OnOverwriteClicked);

        // 버튼 사이 빈 곳을 눌러도 아래 슬롯 클릭(선택 해제)으로 넘어가지 않게 여기서 받는다
        popup.gameObject.AddComponent<EventTrigger>();

        commandPopup.gameObject.SetActive(false);
    }

    private Button CreateCommandButton(string objectName, RectTransform parent, string label, float y, TMP_FontAsset useFont, out TMP_Text text)
    {
        Image image = CreateImage(objectName, parent, buttonSprite, true);
        RectTransform rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, y);
        rect.sizeDelta = new Vector2(288f, 64f);

        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.SpriteSwap;
        button.spriteState = new SpriteState
        {
            highlightedSprite = buttonHoverSprite,
            pressedSprite = buttonPressedSprite,
            selectedSprite = null,
            disabledSprite = buttonDisabledSprite
        };
        button.navigation = new Navigation { mode = Navigation.Mode.None };

        TMP_Text labelText = CreateText("Label", rect, label, useFont, 36f, TextAlignmentOptions.Center);
        Stretch(labelText.rectTransform);
        text = labelText;

        // 마우스를 올리면 베이지색 버튼이 되므로 글자를 어둡게
        EventTrigger trigger = image.gameObject.AddComponent<EventTrigger>();
        AddTrigger(trigger, EventTriggerType.PointerEnter, () =>
        {
            if (button.interactable)
                labelText.color = SelectedTextColor;
        });
        AddTrigger(trigger, EventTriggerType.PointerExit, () =>
        {
            labelText.color = button.interactable ? TextColor : DisabledTextColor;
        });
        button.onClick.AddListener(() => labelText.color = button.interactable ? TextColor : DisabledTextColor);

        return button;
    }

    private static void AddTrigger(EventTrigger trigger, EventTriggerType type, Action action)
    {
        EventTrigger.Entry entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(_ => action());
        trigger.triggers.Add(entry);
    }

    private void LoadSprites()
    {
        windowSprite = LoadSprite("SaveUI_Window");
        slotSprite = LoadSprite("SaveUI_Slot");
        slotHoverSprite = LoadSprite("SaveUI_Slot_Hover");
        slotSelectedSprite = LoadSprite("SaveUI_Slot_Selected");
        buttonSprite = LoadSprite("SaveUI_Button");
        buttonHoverSprite = LoadSprite("SaveUI_Button_Hover");
        buttonPressedSprite = LoadSprite("SaveUI_Button_Pressed");
        buttonDisabledSprite = LoadSprite("SaveUI_Button_Disabled");
        cursorSprite = LoadSprite("SaveUI_Cursor");
    }

    private static Sprite LoadSprite(string spriteName)
    {
        Sprite sprite = Resources.Load<Sprite>(SpriteFolder + spriteName);
        if (sprite == null)
            Debug.LogWarning($"[SaveMenuUI_JCY] Resources/{SpriteFolder}{spriteName} 스프라이트를 찾지 못했습니다 (Texture Type 이 Sprite 인지 확인).");
        return sprite;
    }

    private TMP_FontAsset FindFont()
    {
        if (font != null)
            return font;

        TMP_FontAsset fallback = null;
        foreach (TMP_FontAsset asset in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
        {
            if (asset.name.Contains("NanumSquareRound"))
                return asset;
            if (fallback == null && asset.name.Contains("HCRDotum"))
                fallback = asset;
        }
        if (fallback != null)
            return fallback;

        foreach (TMP_Text text in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (text.font != null)
                return text.font;
        }
        return TMP_Settings.defaultFontAsset;
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null || FindFirstObjectByType<EventSystem>() != null)
            return;

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    // ───────── UI 도우미 ─────────

    private static RectTransform CreateRect(string objectName, Transform parent)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private Image CreateImage(string objectName, Transform parent, Sprite sprite, bool sliced)
    {
        RectTransform rect = CreateRect(objectName, parent);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        if (sliced && sprite != null)
        {
            image.type = Image.Type.Sliced;
            // 테두리 픽셀을 pixelScale 배로 크게 (점 필터라 또렷하게 보인다)
            image.pixelsPerUnitMultiplier = 1f / pixelScale;
        }
        else if (sprite == null)
        {
            image.color = sliced ? new Color32(0x14, 0x1C, 0x34, 0xF0) : Color.white;
        }
        return image;
    }

    private static TMP_Text CreateText(string objectName, Transform parent, string content, TMP_FontAsset useFont, float size, TextAlignmentOptions alignment)
    {
        RectTransform rect = CreateRect(objectName, parent);
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (useFont != null)
            text.font = useFont;
        text.text = content;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = TextColor;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;
        return text;
    }

    private static void Stretch(RectTransform rect, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private static void PlaceTopLeft(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}

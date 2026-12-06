using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// R 키를 누르면 TalkCanvas 독백으로 "모든 탭을 닫으시겠습니까?" 를 띄우고,
/// [예] 를 고르면 열려 있는 창(인벤토리, 그림 확대, 문고리, 비밀번호, 앰플, 아이템 사용, 편지, 설정)을 모두 닫는다.
///
/// 씬에 따로 놓지 않아도 게임이 시작되면 자동으로 하나 만들어진다 (씬을 넘어가도 유지).
/// 문구나 키를 바꾸고 싶으면 이 컴포넌트를 씬 오브젝트에 직접 붙이고 Inspector 에서 고친다.
/// </summary>
public class CloseAllPanels_JCY : MonoBehaviour
{
    private static CloseAllPanels_JCY _instance;

    [Header("키")]
    [SerializeField] private Key openKey = Key.R;

    [Header("독백")]
    [Tooltip("대사창 제목. 비워두면 주인공 이름")]
    [SerializeField] private string title = "";
    [SerializeField] private string question = "모든 탭을 닫으시겠습니까?";
    [SerializeField] private string yesText = "예";
    [SerializeField] private string noText = "아니오";

    [Header("조건")]
    [Tooltip("켜면 열려 있는 창이 하나도 없을 때는 R 을 눌러도 묻지 않는다")]
    [SerializeField] private bool onlyWhenSomethingOpen = true;

    private const int YesIndex = 0;
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    // ───────── 자동 생성 ─────────

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateIfMissing()
    {
        if (_instance != null || FindFirstObjectByType<CloseAllPanels_JCY>() != null)
            return;

        new GameObject("CloseAllPanels_JCY").AddComponent<CloseAllPanels_JCY>();
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(this);
            return;
        }

        _instance = this;
        if (transform.parent == null)
            DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        if (_instance == this)
            _instance = null;
    }

    // ───────── 입력 ─────────

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard[openKey].wasPressedThisFrame)
            return;

        // 글자 입력칸에 쓰는 중이면 R 은 글자로 쓴다
        if (IsTypingInInputField())
            return;

        // 다른 대사·선택지가 떠 있으면 덮어쓰지 않는다 (기록지 책장 선택지 등)
        if (TalkManager.AnyDisplaying || TalkManager.AnySelecting)
            return;

        if (onlyWhenSomethingOpen && !IsAnyPanelOpen())
            return;

        // TalkManager.Instance 는 씬에 없으면 빈 TalkManager 를 새로 만들어 버리므로 찾기만 한다
        TalkManager talkManager = FindFirstObjectByType<TalkManager>();
        if (talkManager == null || talkManager._isDisplay || talkManager.IsSelecting)
            return;

        string speaker = string.IsNullOrWhiteSpace(title) ? TalkManager.PlayerName : title;
        talkManager.ShowConfirm(speaker, question, OnChoice, yesText, noText);
    }

    private void OnChoice(int index)
    {
        if (index == YesIndex)
            CloseAll();
    }

    private static bool IsTypingInInputField()
    {
        EventSystem eventSystem = EventSystem.current;
        GameObject selected = eventSystem != null ? eventSystem.currentSelectedGameObject : null;
        if (selected == null)
            return false;

        TMP_InputField input = selected.GetComponent<TMP_InputField>();
        return input != null && input.isFocused;
    }

    // ───────── 열려 있는 창 확인 ─────────

    public static bool IsAnyPanelOpen()
    {
        if (InventoryManager.instance != null && InventoryManager.instance.IsMenuOpen)
            return true;

        if (ViewObject.IsOpen || DoorKnob.IsOpen || ItemUseUI.IsOpen || Ample.IsOpen ||
            LetterUI_JCY.IsOpen || SettingOnoff.AnyOn || SaveMenuUI_JCY.IsOpen)
            return true;

        foreach (PasswordDoorUI ui in FindObjectsByType<PasswordDoorUI>(FindObjectsSortMode.None))
        {
            if (ui.IsOpen)
                return true;
        }

        return false;
    }

    // ───────── 모두 닫기 ─────────

    /// <summary>열려 있는 창을 모두 닫는다. 버튼 OnClick 에 연결해서 써도 된다</summary>
    public static void CloseAll()
    {
        // 인벤토리를 먼저 닫는다: 아이템 고르기 중이었다면 취소 콜백이 앰플 선택창을 다시 켜므로 그 뒤에 앰플을 닫아야 한다
        CloseInventory();
        CloseItemUse();
        CloseAmple();
        CloseViewObjects();
        CloseDoorKnobs();
        ClosePasswordDoors();
        CloseLetter();
        SaveMenuUI_JCY.CloseMenu();
        CloseSettings();
    }

    private static void CloseInventory()
    {
        InventoryManager inventory = InventoryManager.instance;
        if (inventory == null || !inventory.IsMenuOpen)
            return;

        if (inventory.IsRequesting)
        {
            inventory.CancelItemRequest();
            return;
        }

        // InventoryManager(JHY)에는 닫기 함수가 없어서 Tab 으로 닫을 때와 같은 일을 여기서 한다
        FieldInfo menuField = typeof(InventoryManager).GetField("menuActivated", Private);
        if (menuField != null)
            menuField.SetValue(inventory, false);
        else
            Debug.LogWarning("[CloseAllPanels] InventoryManager 의 menuActivated 칸을 찾지 못했습니다.");

        if (inventory.InventoryMenu != null)
            inventory.InventoryMenu.SetActive(false);
        inventory.DeselectAllSlots();
        inventory.UpdateUseButton();
        Time.timeScale = 1f;
    }

    private static void CloseItemUse()
    {
        if (ItemUseUI.IsOpen && ItemUseUI.instance != null)
            ItemUseUI.instance.Cancel();
    }

    private static void CloseAmple()
    {
        if (!Ample.IsOpen)
            return;

        foreach (Ample ample in FindObjectsByType<Ample>(FindObjectsSortMode.None))
            ample.ClosePanel();
    }

    private static void CloseViewObjects()
    {
        if (!ViewObject.IsOpen)
            return;

        // ViewObject(JHY)의 닫기(SetView)는 private 이라 그대로 불러 쓴다
        FieldInfo viewingField = typeof(ViewObject).GetField("isViewing", Private);
        MethodInfo setView = typeof(ViewObject).GetMethod("SetView", Private);
        if (viewingField == null || setView == null)
        {
            Debug.LogWarning("[CloseAllPanels] ViewObject 의 isViewing / SetView 를 찾지 못했습니다.");
            return;
        }

        foreach (ViewObject view in FindObjectsByType<ViewObject>(FindObjectsSortMode.None))
        {
            if ((bool)viewingField.GetValue(view))
                setView.Invoke(view, new object[] { false });
        }
    }

    private static void CloseDoorKnobs()
    {
        // 켜져 있는 문고리 패널은 X 버튼과 같은 닫기로 (DoorKnob.Quit + 패널 끄기)
        foreach (DoorKnobTurn_JCY turn in FindObjectsByType<DoorKnobTurn_JCY>(FindObjectsSortMode.None))
            turn.Close();

        if (!DoorKnob.IsOpen)
            return;

        foreach (DoorKnob knob in FindObjectsByType<DoorKnob>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            knob.Quit();
    }

    private static void ClosePasswordDoors()
    {
        foreach (PasswordDoorUI ui in FindObjectsByType<PasswordDoorUI>(FindObjectsSortMode.None))
        {
            if (ui.IsOpen)
                ui.Close();
        }
    }

    private static void CloseLetter()
    {
        if (LetterUI_JCY.IsOpen && LetterUI_JCY.instance != null)
            LetterUI_JCY.instance.Close();
    }

    private static void CloseSettings()
    {
        if (!SettingOnoff.AnyOn)
            return;

        foreach (SettingOnoff setting in FindObjectsByType<SettingOnoff>(FindObjectsSortMode.None))
        {
            if (setting.on)
                setting.Set();
        }
    }
}

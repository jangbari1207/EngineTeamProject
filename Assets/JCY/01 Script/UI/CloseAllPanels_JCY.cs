using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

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

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard[openKey].wasPressedThisFrame)
            return;

        if (IsTypingInInputField())
            return;

        if (TalkManager.AnyDisplaying || TalkManager.AnySelecting)
            return;

        if (onlyWhenSomethingOpen && !IsAnyPanelOpen())
            return;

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

    public static void CloseAll()
    {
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

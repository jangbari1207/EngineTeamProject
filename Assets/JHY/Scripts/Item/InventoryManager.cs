using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager instance;
    public GameObject InventoryMenu;
    public ItemSlot[] itemSlot;
    private bool menuActivated;
    private int currentFilter = -1;

    [Header("오브젝트에 아이템 사용 (선택)")]
    [SerializeField] private Button useButton;              // 비워 두면 InventoryMenu 오른쪽 아래에 자동 생성
    [SerializeField] private TMP_Text requestMessageText;   // 안내 문구를 띄울 텍스트 (선택)
    [SerializeField] private string selectItemMessage = "사용할 아이템을 고르세요.";
    [SerializeField] private string wrongItemMessage = "여기에는 쓸 수 없는 것 같다.";

    // 오브젝트가 아이템을 요청 중일 때만 값이 있다
    private ItemSO requestedItem;
    private Action onRequestSuccess;
    private Action onRequestCancel;

    public bool IsRequesting => requestedItem != null;

    private void Awake()
    {
        instance = this;
        menuActivated = false;
        if (InventoryMenu != null) InventoryMenu.SetActive(false);

        SetupUseButton();
        SetRequestMessage("");

        if (itemSlot == null) return;
        for (int i = 0; i < itemSlot.Length; i++)
        {
            if (itemSlot[i] != null) itemSlot[i].ResetSlot();
        }
    }
    private void Update()
    {
        if (Keyboard.current == null) return;

        // 아이템 요청 중에는 Tab / Esc 로 취소
        if (IsRequesting)
        {
            if (Keyboard.current.tabKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame)
                CancelItemRequest();
            return;
        }

        if (ViewObject.IsOpen || DoorKnob.IsOpen || ItemUseUI.IsOpen || Ample.IsOpen) return;
        if (Keyboard.current.tabKey.wasPressedThisFrame)
        {
            menuActivated = !menuActivated;
            Time.timeScale = menuActivated ? 0 : 1;
            if (InventoryMenu != null) InventoryMenu.SetActive(menuActivated);
            if (!menuActivated) DeselectAllSlots();
            UpdateUseButton();
        }
    }

    // ───────── 오브젝트 → 인벤토리 아이템 요청 ─────────

    // 인벤토리를 열고 플레이어가 required 아이템을 골라 [사용]을 누르면 onSuccess 를 호출한다.
    public void BeginItemRequest(ItemSO required, Action onSuccess, Action onCancel = null)
    {
        if (required == null) return;

        requestedItem = required;
        onRequestSuccess = onSuccess;
        onRequestCancel = onCancel;

        menuActivated = true;
        Time.timeScale = 0;
        if (InventoryMenu != null) InventoryMenu.SetActive(true);

        currentFilter = -1;
        DeselectAllSlots();
        if (itemSlot != null && itemSlot.Length > 0 && itemSlot[0] != null) itemSlot[0].ClearDescription();
        RefreshFilter();

        SetRequestMessage(selectItemMessage);
        UpdateUseButton();
    }

    // [사용] 버튼
    public void OnUseButtonClicked()
    {
        if (!IsRequesting) return;

        ItemSlot slot = GetSelectedSlot();
        if (slot == null || slot.itemData == null || slot.quantity <= 0) return;

        if (slot.itemData != requestedItem)
        {
            SetRequestMessage(wrongItemMessage);
            Debug.Log(wrongItemMessage);
            return;
        }

        Action success = onRequestSuccess;
        EndItemRequest();
        success?.Invoke();
    }

    public void CancelItemRequest()
    {
        if (!IsRequesting) return;
        Action cancel = onRequestCancel;
        EndItemRequest();
        cancel?.Invoke();
    }

    private void EndItemRequest()
    {
        requestedItem = null;
        onRequestSuccess = null;
        onRequestCancel = null;

        menuActivated = false;
        if (InventoryMenu != null) InventoryMenu.SetActive(false);
        Time.timeScale = 1;

        DeselectAllSlots();
        SetRequestMessage("");
        UpdateUseButton();
    }

    // 요청 중이고 아이템이 든 슬롯을 골랐을 때만 [사용] 버튼을 보여 준다
    public void UpdateUseButton()
    {
        if (useButton == null) return;
        ItemSlot slot = GetSelectedSlot();
        bool show = IsRequesting && slot != null && slot.itemData != null && slot.quantity > 0;
        useButton.gameObject.SetActive(show);
    }

    private ItemSlot GetSelectedSlot()
    {
        if (itemSlot == null) return null;
        for (int i = 0; i < itemSlot.Length; i++)
        {
            if (itemSlot[i] != null && itemSlot[i].thisItemSelected)
                return itemSlot[i];
        }
        return null;
    }

    private void SetRequestMessage(string message)
    {
        if (requestMessageText != null) requestMessageText.text = message;
    }

    private void SetupUseButton()
    {
        if (useButton == null && InventoryMenu != null)
            useButton = CreateUseButton(InventoryMenu.transform);

        if (useButton == null) return;
        useButton.onClick.RemoveListener(OnUseButtonClicked);
        useButton.onClick.AddListener(OnUseButtonClicked);
        useButton.gameObject.SetActive(false);
    }

    // 인스펙터에 버튼을 연결하지 않았을 때 쓰는 기본 버튼
    private Button CreateUseButton(Transform parent)
    {
        GameObject go = new GameObject("UseButton", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-20f, 20f);
        rt.sizeDelta = new Vector2(160f, 50f);

        go.GetComponent<Image>().color = new Color(0.15f, 0.15f, 0.15f, 0.9f);

        GameObject textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(go.transform, false);
        RectTransform trt = (RectTransform)textGo.transform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = trt.offsetMax = Vector2.zero;

        TextMeshProUGUI label = textGo.GetComponent<TextMeshProUGUI>();
        TMP_Text existing = parent.GetComponentInChildren<TMP_Text>(true);   // 한글 폰트를 그대로 쓰기 위해
        if (existing != null && existing != label) label.font = existing.font;
        label.text = "사용";
        label.fontSize = 28;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;

        go.transform.SetAsLastSibling();
        return go.GetComponent<Button>();
    }

    // ───────── 기존 기능 ─────────

    public int AddItem(ItemSO itemData, int quantity)
    {
        if (itemData == null || quantity <= 0 || itemSlot == null)
            return quantity;

        quantity = FillSlots(itemData, quantity);
        RefreshFilter();
        // 12칸을 초과한 수량은 호출한 아이템 오브젝트가 처리하도록 남은 수량으로 반환합니다.
        return quantity;
    }
    private int FillSlots(ItemSO itemData, int quantity)
    {
        for (int i = 0; i < itemSlot.Length && quantity > 0; i++)
        {
            if (!itemSlot[i].isFull && (itemSlot[i].itemData == itemData || itemSlot[i].quantity == 0))
            {
                quantity = itemSlot[i].AddItem(itemData, quantity);
            }
        }
        return quantity;
    }
    public bool HasItem(ItemSO item)
    {
        for (int i = 0; i < itemSlot.Length; i++)
        {
            if (itemSlot[i].itemData == item && itemSlot[i].quantity > 0)
                return true;
        }
        return false;
    }
    public void UseItem(ItemSO item)
    {
        for(int i = 0;i<itemSlot.Length;i++)
        {
            if (itemSlot[i].itemData == item && itemSlot[i].quantity > 0)
            {
                itemSlot[i].RemoveOne();
                return;
            }
        }
    }
    public void FilterSlots(int categoryIndex)
    {
        currentFilter = categoryIndex;
        DeselectAllSlots();
        itemSlot[0].ClearDescription();
        RefreshFilter();
        UpdateUseButton();
    }

    public void RefreshFilter()
    {
        for (int i = 0; i < itemSlot.Length; i++)
        {
            if (currentFilter == -1)
            {
                itemSlot[i].gameObject.SetActive(true);
            }
            else if (itemSlot[i].itemData != null && (int)itemSlot[i].itemData.category == currentFilter)
            {
                itemSlot[i].gameObject.SetActive(true);
            }
            else
            {
                itemSlot[i].gameObject.SetActive(false);
            }
        }
    }
    public void DeselectAllSlots()
    {
        if (itemSlot == null) return;
        for (int i = 0; i < itemSlot.Length; i++)
        {
            if (itemSlot[i] == null) continue;
            if (itemSlot[i].selectedShader != null) itemSlot[i].selectedShader.SetActive(false);
            itemSlot[i].thisItemSelected = false;
        }
    }
}

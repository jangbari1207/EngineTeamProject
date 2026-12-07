using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class InventoryManager : MonoBehaviour, ISaveable_JCY
{
    public static InventoryManager instance;
    public GameObject InventoryMenu;
    public ItemSlot[] itemSlot;
    private bool menuActivated;

    [Header("오브젝트에 아이템 사용 (선택)")]
    [SerializeField] private Button useButton;              
    [SerializeField] private TMP_Text requestMessageText;  
    [SerializeField] private string selectItemMessage = "사용할 아이템을 고르세요.";
    [SerializeField] private string wrongItemMessage = "여기에는 쓸 수 없는 것 같다.";

    private ItemSO requestedItem;
    private Action onRequestSuccess;
    private Action onRequestCancel;

    public bool IsRequesting => requestedItem != null;
    public bool IsMenuOpen => menuActivated;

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
            if (itemSlot[i] == null) continue;
            itemSlot[i].gameObject.SetActive(true);  
            itemSlot[i].ResetSlot();
        }
    }
    private void Update()
    {
        if (Keyboard.current == null) return;

        if (IsRequesting)
        {
            if (Keyboard.current.tabKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame)
                CancelItemRequest();
            return;
        }

        if (ViewObject.IsOpen || DoorKnob.IsOpen || ItemUseUI.IsOpen || Ample.IsOpen) return;
        if (LetterUI_JCY.BlocksInput) return;
        if (Keyboard.current.tabKey.wasPressedThisFrame)
        {
            menuActivated = !menuActivated;
            Time.timeScale = menuActivated ? 0 : 1;
            if (InventoryMenu != null) InventoryMenu.SetActive(menuActivated);
            if (menuActivated) RefreshSlotVisuals();
            else DeselectAllSlots();
            UpdateUseButton();
        }
    }

    public void BeginItemRequest(ItemSO required, Action onSuccess, Action onCancel = null)
    {
        if (required == null) return;

        requestedItem = required;
        onRequestSuccess = onSuccess;
        onRequestCancel = onCancel;

        menuActivated = true;
        Time.timeScale = 0;
        if (InventoryMenu != null) InventoryMenu.SetActive(true);

        DeselectAllSlots();
        RefreshSlotVisuals();

        SetRequestMessage(selectItemMessage);
        UpdateUseButton();
    }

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

    public void UpdateUseButton()
    {
        if (useButton == null) return;
        ItemSlot slot = GetSelectedSlot();
        bool canUseSelectedItem = slot != null && slot.itemData != null && slot.quantity > 0;
        useButton.gameObject.SetActive(IsRequesting);
        useButton.interactable = IsRequesting && canUseSelectedItem;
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
        if (useButton == null) return;
        useButton.onClick.RemoveListener(OnUseButtonClicked);
        useButton.onClick.AddListener(OnUseButtonClicked);
        useButton.gameObject.SetActive(false);
    }

    public int AddItem(ItemSO itemData, int quantity)
    {
        if (itemData == null || quantity <= 0 || itemSlot == null)
            return quantity;

        quantity = FillSlots(itemData, quantity);

        if (itemData is LetterItemSO_JCY)
            LetterSlotButton_JCY.SyncAll(itemSlot);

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
        if (item == null || itemSlot == null) return false;

        for (int i = 0; i < itemSlot.Length; i++)
        {
            if (itemSlot[i] != null && itemSlot[i].itemData == item && itemSlot[i].quantity > 0)
                return true;
        }
        return false;
    }
    public bool HasItem(string itemName)
    {
        if (string.IsNullOrWhiteSpace(itemName) || itemSlot == null) return false;

        for (int i = 0; i < itemSlot.Length; i++)
        {
            ItemSlot slot = itemSlot[i];
            if (slot != null && slot.itemData != null && slot.quantity > 0 &&
                string.Equals(slot.itemData.itemName, itemName, StringComparison.OrdinalIgnoreCase))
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
    public void RefreshSlotVisuals()
    {
        if (itemSlot == null) return;
        for (int i = 0; i < itemSlot.Length; i++)
            if (itemSlot[i] != null) itemSlot[i].RefreshVisual();

        LetterSlotButton_JCY.SyncAll(itemSlot);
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

    public string SaveId => "Inventory";
    public int RestoreOrder => SaveOrder_JCY.Inventory;

    public string CaptureState()
    {
        InventorySaveData_JCY data = new InventorySaveData_JCY
        {
            items = new List<ItemStackSaveData_JCY>(),
            droppedItems = new List<DroppedItemSaveData_JCY>()
        };

        if (itemSlot != null)
        {
            for (int i = 0; i < itemSlot.Length; i++)
            {
                ItemSlot slot = itemSlot[i];
                if (slot == null || slot.itemData == null || slot.quantity <= 0) continue;

                data.items.Add(new ItemStackSaveData_JCY
                {
                    slotIndex = i,
                    itemId = ItemDatabase_JCY.GetId(slot.itemData),
                    count = slot.quantity
                });
            }
        }

        Item[] worldItems = FindObjectsByType<Item>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Item item in worldItems)
        {
            if (!item.IsRuntimeSpawned || item.ItemData == null || item.Quantity <= 0) continue;

            data.droppedItems.Add(new DroppedItemSaveData_JCY
            {
                itemId = ItemDatabase_JCY.GetId(item.ItemData),
                count = item.Quantity,
                position = item.transform.position
            });
        }

        return JsonUtility.ToJson(data);
    }

    public void RestoreState(string json)
    {
        InventorySaveData_JCY data = JsonUtility.FromJson<InventorySaveData_JCY>(json);

        if (itemSlot != null)
        {
            for (int i = 0; i < itemSlot.Length; i++)
                if (itemSlot[i] != null) itemSlot[i].ResetSlot();
        }

        if (data.items != null)
        {
            foreach (ItemStackSaveData_JCY stack in data.items)
            {
                ItemSO item = ItemDatabase_JCY.Find(stack.itemId);
                if (item == null || stack.count <= 0) continue;

                int left = stack.count;
                if (itemSlot != null && stack.slotIndex >= 0 && stack.slotIndex < itemSlot.Length &&
                    itemSlot[stack.slotIndex] != null && itemSlot[stack.slotIndex].quantity == 0)
                    left = itemSlot[stack.slotIndex].AddItem(item, left);
                if (left > 0)
                    left = AddItem(item, left);
                if (left > 0)
                    Debug.LogWarning($"[InventoryManager] 불러오기: 인벤토리가 가득 차서 '{stack.itemId}' {left}개를 넣지 못함");
            }
        }

        if (data.droppedItems != null)
        {
            foreach (DroppedItemSaveData_JCY dropped in data.droppedItems)
            {
                ItemSO item = ItemDatabase_JCY.Find(dropped.itemId);
                if (item != null && dropped.count > 0)
                    Item.SpawnDropped(item, dropped.count, dropped.position);
            }
        }

        RefreshSlotVisuals();
        UpdateUseButton();
    }
}

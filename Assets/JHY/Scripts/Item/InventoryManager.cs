using UnityEngine;
using UnityEngine.InputSystem;

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager instance;
    public GameObject InventoryMenu;
    public ItemSlot[] itemSlot;
    private bool menuActivated;
    private int currentFilter = -1;
    private void Awake()
    {
        instance = this;
        menuActivated = false;
        if (InventoryMenu != null) InventoryMenu.SetActive(false);

        if (itemSlot == null) return;
        for (int i = 0; i < itemSlot.Length; i++)
        {
            if (itemSlot[i] != null) itemSlot[i].ResetSlot();
        }
    }
    private void Update()
    {
        if (Keyboard.current == null) return;
        if (ViewObject.IsOpen || DoorKnob.IsOpen || ItemUseUI.IsOpen) return;
        if (Keyboard.current.tabKey.wasPressedThisFrame)
        {
            menuActivated = !menuActivated;
            Time.timeScale = menuActivated ? 0 : 1;
            if (InventoryMenu != null) InventoryMenu.SetActive(menuActivated);
        }
    }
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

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
    }
    private void Update()
    {
        if (Keyboard.current == null) return;
        if (ViewObject.IsOpen || DoorKnob.IsOpen || ItemUseUI.IsOpen) return;
        if (Keyboard.current.tabKey.wasPressedThisFrame)
        {
            menuActivated = !menuActivated;
            Time.timeScale = menuActivated ? 0 : 1;
            InventoryMenu.SetActive(menuActivated);
        }
    }
    public int AddItem(ItemSO itemData, int quantity)
    {
        quantity = FillSlots(itemData, quantity);

        while (quantity > 0)    // 빈 슬롯이 없으면 슬롯을 새로 만들어서 계속 넣음
        {
            CreateSlot();
            quantity = FillSlots(itemData, quantity);
        }
        RefreshFilter();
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
    private void CreateSlot()
    {
        ItemSlot newSlot = Instantiate(itemSlot[0], itemSlot[0].transform.parent);  // 첫 번째 슬롯을 복제
        newSlot.ResetSlot();

        System.Array.Resize(ref itemSlot, itemSlot.Length + 1);
        itemSlot[itemSlot.Length - 1] = newSlot;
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
        for (int i = 0; i < itemSlot.Length; i++)
        {
            itemSlot[i].selectedShader.SetActive(false);
            itemSlot[i].thisItemSelected = false;
        }
    }
}

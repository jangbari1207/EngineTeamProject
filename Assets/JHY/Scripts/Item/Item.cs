using UnityEngine;
using UnityEngine.InputSystem;

public class Item : MonoBehaviour , IObject_JCY
{
    [SerializeField] private ItemSO itemData;
    [SerializeField] private int quantity = 1;

    public void Initialize(ItemSO data, int amount)
    {
        itemData = data;
        quantity = amount;
    }

    public void Interaction(PlayerInterecttion_JCY player, FadePanel_JCY fadePanelJcy = null)
    {
        quantity = InventoryManager.instance.AddItem(itemData, quantity);
        if (quantity <= 0)
            Destroy(gameObject);
    }
}

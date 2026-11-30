using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class ItemGiver : MonoBehaviour , IObject_JCY
{
    [SerializeField] private ItemSO itemData;      
    [SerializeField] private int quantity = 1;
    [SerializeField] private Sprite openedSprite;
    private SpriteRenderer SpriteRenderer;

    private void Awake()
    {
        if (openedSprite != null)
        {
            SpriteRenderer = GetComponent<SpriteRenderer>();
        }
    }

    public void Interaction(PlayerInterecttion_JCY player, FadePanel_JCY fadePanelJcy = null)
    {
        Debug.Log("ㅇㅇ");    
        quantity = InventoryManager.instance.AddItem(itemData, quantity);

        if (quantity <= 0 && openedSprite != null)
        {
            SpriteRenderer.sprite = openedSprite;
        }
    }
}

using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ItemSlot : MonoBehaviour,IPointerClickHandler
{
    [Header("Item Data")]
    public ItemSO itemData;
    public int quantity;
    public bool isFull;
    public Sprite empty;
    [Header("Item Slot")]
    [SerializeField] private Image itemImage;
    [SerializeField] private int maxNumberOfItems;
    [Header("Item Description")]
    public Image itemDescriptionImage;
    public TMP_Text ItemDescriptionNameText;
    public TMP_Text ItemDescriptionText;
    public GameObject selectedShader;
    public bool thisItemSelected;

    private void Awake()
    {
        if (itemData == null)
        {
            slotSet(null);
            ClearDescription();
        }
    }

    private void OnEnable()
    {
        RefreshVisual();
    }

    public void RefreshVisual()
    {
        bool hasItem = itemData != null && quantity > 0;
        if (itemImage != null)
        {
            itemImage.gameObject.SetActive(true);
            itemImage.sprite = hasItem ? itemData.sprite : empty;
            SetImageVisible(itemImage, hasItem && itemData.sprite != null);
        }

        if (hasItem)
        {
            if (ItemDescriptionNameText != null)
            {
                ItemDescriptionNameText.text = itemData.itemName;
                ItemDescriptionNameText.gameObject.SetActive(true);
                SetTextVisible(ItemDescriptionNameText, true);
            }

            if (ItemDescriptionText != null)
            {
                ItemDescriptionText.text = itemData.itemDescription;
                ItemDescriptionText.gameObject.SetActive(true);
                SetTextVisible(ItemDescriptionText, true);
            }
        }
        else
        {
            if (ItemDescriptionNameText != null)
            {
                ItemDescriptionNameText.gameObject.SetActive(false);
                SetTextVisible(ItemDescriptionNameText, false);
            }

            if (ItemDescriptionText != null)
            {
                ItemDescriptionText.gameObject.SetActive(false);
                SetTextVisible(ItemDescriptionText, false);
            }
        }
    }

    public int AddItem(ItemSO itemData, int quantity)
    {
        if (itemData == null || quantity <= 0 || isFull)
            return quantity;

        slotSet(itemData);
        this.quantity += quantity;

        if (this.quantity >= maxNumberOfItems)
        {
            int extraItems = this.quantity - maxNumberOfItems;
            this.quantity = maxNumberOfItems;
            isFull = true;
            return extraItems;
        }

        return 0;
    }

    public void slotSet(ItemSO data)
    {
        itemData = data;
        if (itemImage != null)
        {
            itemImage.gameObject.SetActive(true);
            itemImage.sprite = data != null ? data.sprite : empty;
            SetImageVisible(itemImage, data != null && data.sprite != null);
        }

        if (data == null)
        {
            ClearDescription();
            return;
        }

        if (ItemDescriptionNameText != null)
        {
            ItemDescriptionNameText.text = data.itemName;
            ItemDescriptionNameText.gameObject.SetActive(true);
            SetTextVisible(ItemDescriptionNameText, true);
        }
        if (ItemDescriptionText != null)
        {
            ItemDescriptionText.text = data.itemDescription;
            ItemDescriptionText.gameObject.SetActive(true);
            SetTextVisible(ItemDescriptionText, true);
        }
        if (itemDescriptionImage != null)
        {
            itemDescriptionImage.sprite = data.sprite;
            itemDescriptionImage.gameObject.SetActive(data.sprite != null);
            SetImageVisible(itemDescriptionImage, data.sprite != null);
        }
    }
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            OnLeftClick();
        else if (eventData.button == PointerEventData.InputButton.Right)
            OnRightClick();
    }
    private void OnRightClick()
    {
        if (itemData == null) return;
        if (InventoryManager.instance != null && InventoryManager.instance.IsRequesting) return;

        Item.SpawnDropped(itemData, 1, PlayerHealth.instance.transform.position);

        RemoveOne();
    }
    public void OnLeftClick()
    {
        bool requesting = InventoryManager.instance != null && InventoryManager.instance.IsRequesting;

        if (!requesting && thisItemSelected && itemData != null)
        {
            if (itemData.UseItem())
                RemoveOne();
            return;
        }

        InventoryManager.instance.DeselectAllSlots();
        if (selectedShader != null) selectedShader.SetActive(true);
        thisItemSelected = true;

        if (itemData == null)
            ClearDescription();
        else
            slotSet(itemData);

        InventoryManager.instance.UpdateUseButton();
    }
    public void RemoveOne()
    {
        quantity--;
        isFull = false;
        if (quantity <= 0)
            EmptySlot();
    }
    private void EmptySlot()
    {
        slotSet(null);
        quantity = 0;
        ClearDescription();
        InventoryManager.instance.UpdateUseButton();
    }
    public void ResetSlot()
    {
        slotSet(null);
        quantity = 0;
        isFull = false;
        thisItemSelected = false;
        if (selectedShader != null) selectedShader.SetActive(false);
        ClearDescription();
    }
    public void ClearDescription()
    {
        if (ItemDescriptionNameText != null) ItemDescriptionNameText.text = "";
        if (ItemDescriptionText != null) ItemDescriptionText.text = "";
        if (itemDescriptionImage != null)
        {
            if (itemDescriptionImage != itemImage)
            {
                itemDescriptionImage.sprite = empty;
                itemDescriptionImage.gameObject.SetActive(false);
                SetImageVisible(itemDescriptionImage, false);
            }
        }
        if (ItemDescriptionNameText != null) ItemDescriptionNameText.gameObject.SetActive(false);
        if (ItemDescriptionText != null) ItemDescriptionText.gameObject.SetActive(false);
        SetTextVisible(ItemDescriptionNameText, false);
        SetTextVisible(ItemDescriptionText, false);
    }

    private static void SetImageVisible(Image image, bool visible)
    {
        if (image == null) return;
        Color color = image.color;
        color.a = visible ? 1f : 0f;
        image.color = color;
    }

    private static void SetTextVisible(TMP_Text text, bool visible)
    {
        if (text == null) return;
        Color color = text.color;
        color.a = visible ? 1f : 0f;
        text.color = color;
    }
}

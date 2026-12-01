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
    [SerializeField] private TMP_Text quantityText;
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

    public int AddItem(ItemSO itemData, int quantity)
    {
        if (itemData == null || quantity <= 0 || isFull)
            return quantity;

        slotSet(itemData);
        this.quantity += quantity;
        if (quantityText != null) quantityText.enabled = true;

        if (this.quantity >= maxNumberOfItems)
        {
            int extraItems = this.quantity - maxNumberOfItems;
            this.quantity = maxNumberOfItems;
            if (quantityText != null) quantityText.text = this.quantity.ToString();
            isFull = true;
            return extraItems;
        }

        if (quantityText != null) quantityText.text = this.quantity.ToString();
        return 0;
    }

    // ItemSO를 슬롯에 연결하고 슬롯 아이콘을 표시합니다.
    public void slotSet(ItemSO data)
    {
        itemData = data;
        if (itemImage != null)
        {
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
        if (InventoryManager.instance != null && InventoryManager.instance.IsRequesting) return;   // 요청 중엔 버리기 금지

        GameObject itemToDrop = new GameObject(itemData.itemName);
        itemToDrop.AddComponent<Item>().Initialize(itemData, 1);

        SpriteRenderer sr = itemToDrop.AddComponent<SpriteRenderer>();
        sr.sprite = itemData.sprite;
        sr.sortingOrder = 5;
        sr.sortingLayerName = "Ground";

        itemToDrop.AddComponent<BoxCollider2D>().isTrigger = true;
        itemToDrop.transform.position = PlayerHealth.instance.transform.position;
        //itemToDrop.transform.localScale = new Vector3(0.1282434f, 0.1059094f, 0.5054f);

        RemoveOne();
    }
    public void OnLeftClick()
    {
        bool requesting = InventoryManager.instance != null && InventoryManager.instance.IsRequesting;

        // 오브젝트 요청 중에는 두 번 클릭해도 회복 아이템 등을 소모하지 않는다 ([사용] 버튼으로만 사용)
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
        else if (quantityText != null)
            quantityText.text = quantity.ToString();
    }
    private void EmptySlot()
    {
        slotSet(null);
        quantity = 0;
        if (quantityText != null) quantityText.enabled = false;
        ClearDescription();
        InventoryManager.instance.RefreshFilter();
        InventoryManager.instance.UpdateUseButton();
    }
    // 슬롯을 빈 상태로 초기화할 때 사용합니다.
    public void ResetSlot()
    {
        slotSet(null);
        quantity = 0;
        isFull = false;
        thisItemSelected = false;
        if (quantityText != null) quantityText.enabled = false;
        if (selectedShader != null) selectedShader.SetActive(false);
        ClearDescription();
    }
    public void ClearDescription()
    {
        if (ItemDescriptionNameText != null) ItemDescriptionNameText.text = "";
        if (ItemDescriptionText != null) ItemDescriptionText.text = "";
        if (itemDescriptionImage != null)
        {
            itemDescriptionImage.sprite = empty;
            itemDescriptionImage.gameObject.SetActive(false);
            SetImageVisible(itemDescriptionImage, false);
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

using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class ItemGiver : MonoBehaviour , IObject_JCY , ISaveable_JCY
{
    [SerializeField] private ItemSO itemData;
    [SerializeField] private int quantity = 1;
    [SerializeField] private Sprite openedSprite;
    private SpriteRenderer SpriteRenderer;

    [Header("세이브")]
    [Tooltip("오브젝트마다 다른 ID (비어 있으면 자동 생성)")]
    [SerializeField] private string saveId;

    public string SaveId => saveId;
    public int RestoreOrder => SaveOrder_JCY.WorldObject;

    public string CaptureState()
    {
        return JsonUtility.ToJson(new ItemGiverSaveData_JCY { quantity = quantity });
    }

    public void RestoreState(string json)
    {
        ItemGiverSaveData_JCY data = JsonUtility.FromJson<ItemGiverSaveData_JCY>(json);
        quantity = data.quantity;

        // 이미 다 가져간 상태면 열린 모습으로
        if (quantity <= 0 && openedSprite != null && SpriteRenderer != null)
            SpriteRenderer.sprite = openedSprite;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        SaveIdUtility_JCY.EnsureId(this, ref saveId);
    }
#endif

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

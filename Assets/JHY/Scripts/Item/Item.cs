using UnityEngine;
using UnityEngine.InputSystem;

public class Item : MonoBehaviour , IObject_JCY , ISaveable_JCY
{
    [SerializeField] private ItemSO itemData;
    [SerializeField] private int quantity = 1;

    [Header("세이브")]
    [Tooltip("아이템마다 다른 ID (비어 있으면 자동 생성)")]
    [SerializeField] private string saveId;

    private bool isRuntimeSpawned;

    public ItemSO ItemData => itemData;
    public int Quantity => quantity;
    public bool IsRuntimeSpawned => isRuntimeSpawned;

    public void Initialize(ItemSO data, int amount)
    {
        itemData = data;
        quantity = amount;
        isRuntimeSpawned = true;
    }

    public static Item SpawnDropped(ItemSO data, int amount, Vector3 position)
    {
        GameObject itemToDrop = new GameObject(data.itemName);
        Item item = itemToDrop.AddComponent<Item>();
        item.Initialize(data, amount);

        SpriteRenderer sr = itemToDrop.AddComponent<SpriteRenderer>();
        sr.sprite = data.sprite;
        sr.sortingOrder = 5;
        sr.sortingLayerName = "Ground";

        itemToDrop.AddComponent<BoxCollider2D>().isTrigger = true;
        itemToDrop.transform.position = position;
        return item;
    }

    public void Interaction(PlayerInterecttion_JCY player, FadePanel_JCY fadePanelJcy = null)
    {
        quantity = InventoryManager.instance.AddItem(itemData, quantity);
        if (quantity <= 0)
        {
            if (isRuntimeSpawned)
                Destroy(gameObject);
            else
                gameObject.SetActive(false);
        }
    }

    public string SaveId => isRuntimeSpawned ? null : saveId;
    public int RestoreOrder => SaveOrder_JCY.WorldObject;

    public string CaptureState()
    {
        return JsonUtility.ToJson(new ItemPickupSaveData_JCY
        {
            picked = quantity <= 0,
            quantity = quantity
        });
    }

    public void RestoreState(string json)
    {
        ItemPickupSaveData_JCY data = JsonUtility.FromJson<ItemPickupSaveData_JCY>(json);
        quantity = data.quantity;

        if (data.picked)
            gameObject.SetActive(false);
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        SaveIdUtility_JCY.EnsureId(this, ref saveId);
    }
#endif
}

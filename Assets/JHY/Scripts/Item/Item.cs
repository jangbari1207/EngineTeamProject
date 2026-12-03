using UnityEngine;
using UnityEngine.InputSystem;

public class Item : MonoBehaviour , IObject_JCY , ISaveable_JCY
{
    [SerializeField] private ItemSO itemData;
    [SerializeField] private int quantity = 1;

    [Header("세이브")]
    [Tooltip("아이템마다 다른 ID (비어 있으면 자동 생성)")]
    [SerializeField] private string saveId;

    // 인벤토리에서 버려서 생긴 아이템 → 개별 저장 대신 InventoryManager 가 '떨어진 아이템' 으로 저장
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

    /// <summary>인벤토리에서 버린 아이템을 바닥에 생성 (ItemSlot 우클릭 / 세이브 불러오기에서 사용)</summary>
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
            // 맵에 원래 있던 아이템은 Destroy 대신 숨김 → 세이브할 때 '주웠음' 을 기록할 수 있다
            if (isRuntimeSpawned)
                Destroy(gameObject);
            else
                gameObject.SetActive(false);
        }
    }

    // ───────── 세이브 ─────────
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

        // 주운 것만 숨긴다. 안 주운 아이템의 켜짐/꺼짐은 퀘스트(turnOnIds)가 정한 상태를 그대로 둔다.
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

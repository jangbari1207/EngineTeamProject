using System.Collections.Generic;
using UnityEngine;

public class ItemDatabase_JCY : ScriptableObject
{
    public const string ResourcesName = "ItemDatabase_JCY";
    public const string AssetPath = "Assets/JCY/Resources/" + ResourcesName + ".asset";

    [SerializeField] private List<ItemSO> items = new List<ItemSO>();

    private Dictionary<string, ItemSO> lookup;
    private static ItemDatabase_JCY cached;

    public static ItemDatabase_JCY Instance
    {
        get
        {
            if (cached == null)
                cached = Resources.Load<ItemDatabase_JCY>(ResourcesName);
            return cached;
        }
    }

    public static string GetId(ItemSO item) => item != null ? item.name : null;

    public static ItemSO Find(string id)
    {
        if (string.IsNullOrEmpty(id))
            return null;

        ItemDatabase_JCY db = Instance;
        if (db != null)
        {
            if (db.lookup == null)
                db.BuildLookup();
            if (db.lookup.TryGetValue(id, out ItemSO found))
                return found;
        }

        Debug.LogWarning($"[ItemDatabase_JCY] 아이템 '{id}' 을 찾을 수 없음 (Tools > Save JCY > 아이템 DB 갱신 확인)");
        return null;
    }

    private void BuildLookup()
    {
        lookup = new Dictionary<string, ItemSO>();
        foreach (ItemSO item in items)
        {
            if (item == null)
                continue;
            if (lookup.ContainsKey(item.name))
            {
                Debug.LogWarning($"[ItemDatabase_JCY] 같은 이름의 ItemSO 가 여러 개 있음: '{item.name}' (에셋 이름을 다르게 바꿔야 세이브가 정확함)", item);
                continue;
            }
            lookup.Add(item.name, item);
        }
    }

#if UNITY_EDITOR
    public bool SetItems(List<ItemSO> newItems)
    {
        bool same = items.Count == newItems.Count;
        for (int i = 0; same && i < items.Count; i++)
            same = items[i] == newItems[i];
        if (same)
            return false;

        items = new List<ItemSO>(newItems);
        lookup = null;
        return true;
    }
#endif
}

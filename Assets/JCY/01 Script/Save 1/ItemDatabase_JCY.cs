using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 세이브 파일에는 ItemSO 를 이름(에셋 이름)으로 저장하므로, 불러올 때 이름 → ItemSO 를 찾기 위한 목록.
/// 에셋 위치 : Assets/JCY/Resources/ItemDatabase_JCY.asset
/// 플레이 / 빌드 직전에 프로젝트의 모든 ItemSO 로 자동 갱신된다. (수동: Tools > Save JCY > 아이템 DB 갱신)
/// </summary>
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

    /// <summary>세이브에 쓰는 아이템 ID (에셋 이름)</summary>
    public static string GetId(ItemSO item) => item != null ? item.name : null;

    /// <summary>아이템 ID(에셋 이름) 로 ItemSO 찾기</summary>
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
    /// <summary>에디터 툴에서 목록 교체. 바뀐 게 있으면 true</summary>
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

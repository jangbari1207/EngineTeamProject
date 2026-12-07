using System.Collections.Generic;
using UnityEngine;

public class ItemChangeNotice_JCY : MonoBehaviour
{
    private const float HandledSeconds = 1f;
    private static readonly Dictionary<ItemSO, float> HandledGains = new Dictionary<ItemSO, float>();

    private static ItemChangeNotice_JCY _instance;

    private InventoryManager _watched;
    private Dictionary<ItemSO, int> _last = new Dictionary<ItemSO, int>();
    private Dictionary<ItemSO, int> _now = new Dictionary<ItemSO, int>();
    private readonly List<ItemSO> _used = new List<ItemSO>();
    private readonly List<ItemSO> _gained = new List<ItemSO>();

    public static void MarkGainHandled(ItemSO item)
    {
        if (item != null)
            HandledGains[item] = Time.unscaledTime + HandledSeconds;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (_instance != null)
            return;

        GameObject go = new GameObject("ItemChangeNotice_JCY");
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<ItemChangeNotice_JCY>();
    }

    private void OnEnable()
    {
        SaveManager_JCY.OnLoaded += HandleLoaded;
    }

    private void OnDisable()
    {
        SaveManager_JCY.OnLoaded -= HandleLoaded;
    }

    private void HandleLoaded(int slot)
    {
        _watched = null;
    }

    private void LateUpdate()
    {
        InventoryManager inventory = InventoryManager.instance;
        if (inventory == null || inventory.itemSlot == null)
        {
            _watched = null;
            return;
        }

        Count(inventory, _now);

        if (inventory != _watched)
        {
            _watched = inventory;
            Swap();
            return;
        }

        _used.Clear();
        _gained.Clear();

        foreach (KeyValuePair<ItemSO, int> pair in _last)
        {
            _now.TryGetValue(pair.Key, out int after);
            if (after < pair.Value)
                _used.Add(pair.Key);
        }

        foreach (KeyValuePair<ItemSO, int> pair in _now)
        {
            _last.TryGetValue(pair.Key, out int before);
            if (pair.Value > before)
                _gained.Add(pair.Key);
        }

        Swap();

        if (!inventory.IsMenuOpen)
        {
            foreach (ItemSO item in _used)
                ItemTalk_JCY.ShowUseItem(item);
        }

        foreach (ItemSO item in _gained)
        {
            if (TakeHandled(item))
                continue;

            ItemTalk_JCY.ShowGetItem(item);
            HandledGains.Remove(item);
        }
    }

    private static bool TakeHandled(ItemSO item)
    {
        if (!HandledGains.TryGetValue(item, out float until))
            return false;

        HandledGains.Remove(item);
        return Time.unscaledTime <= until;
    }

    private void Swap()
    {
        Dictionary<ItemSO, int> temp = _last;
        _last = _now;
        _now = temp;
    }

    private static void Count(InventoryManager inventory, Dictionary<ItemSO, int> result)
    {
        result.Clear();
        foreach (ItemSlot slot in inventory.itemSlot)
        {
            if (slot == null || slot.itemData == null || slot.quantity <= 0)
                continue;

            result.TryGetValue(slot.itemData, out int count);
            result[slot.itemData] = count + slot.quantity;
        }
    }
}

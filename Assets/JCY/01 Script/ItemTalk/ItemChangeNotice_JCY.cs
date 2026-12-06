using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 인벤토리의 아이템 개수가 바뀌면 독백으로 알려 준다.
///  - 늘면 "{아이템명}을/를 얻었다."  (앰플 열쇠, 상자 보상, 아이템 줍기 등 얻는 방법과 상관없이)
///  - 줄면 "{아이템명}을/를 소모했다."  (인벤토리 창을 연 채로 버린 것은 제외)
/// 게임이 시작되면 스스로 만들어지므로 씬에 따로 놓지 않는다.
/// </summary>
public class ItemChangeNotice_JCY : MonoBehaviour
{
    // 이미 다른 곳에서 "얻었다" 독백을 띄운 아이템 → 이 시간 안에는 또 띄우지 않는다
    private const float HandledSeconds = 1f;
    private static readonly Dictionary<ItemSO, float> HandledGains = new Dictionary<ItemSO, float>();

    private static ItemChangeNotice_JCY _instance;

    private InventoryManager _watched;
    private Dictionary<ItemSO, int> _last = new Dictionary<ItemSO, int>();
    private Dictionary<ItemSO, int> _now = new Dictionary<ItemSO, int>();
    private readonly List<ItemSO> _used = new List<ItemSO>();
    private readonly List<ItemSO> _gained = new List<ItemSO>();

    /// <summary>다른 곳(상호작용 독백 등)이 이 아이템의 "얻었다" 독백을 이미 띄웠다고 알린다</summary>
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

    // 불러오기로 인벤토리가 통째로 바뀐 것은 알리지 않고 지금 상태를 기준으로 삼는다
    private void HandleLoaded(int slot)
    {
        _watched = null;
    }

    // 다른 스크립트의 Update 가 끝난 뒤에 확인해야 "상호작용 독백이 이미 떴음" 표시를 볼 수 있다
    private void LateUpdate()
    {
        InventoryManager inventory = InventoryManager.instance;
        if (inventory == null || inventory.itemSlot == null)
        {
            _watched = null;
            return;
        }

        Count(inventory, _now);

        // 처음 보는 인벤토리(씬이 바뀌었거나 불러오기 직후)는 기준만 잡는다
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

        // 인벤토리 창을 연 채로 줄어든 것은 버리기 / 회복 아이템 사용이므로 "소모" 독백은 건너뛴다
        // (오브젝트에 쓰는 소모는 창이 닫힌 뒤에 일어난다)
        if (!inventory.IsMenuOpen)
        {
            foreach (ItemSO item in _used)
                ItemTalk_JCY.ShowUseItem(item);
        }

        // 소모 → 획득 순서로 (성냥을 쓰고 열쇠를 얻는 경우)
        foreach (ItemSO item in _gained)
        {
            if (TakeHandled(item))
                continue;

            ItemTalk_JCY.ShowGetItem(item);
            HandledGains.Remove(item);   // ShowGetItem 이 남긴 표시는 필요 없다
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

using System;
using UnityEngine;

public class EnemyUnlock : MonoBehaviour, ISaveable_JCY
{
    [Tooltip("체크하면 처음부터 해금 상태 (2층처럼 튜토리얼이 없는 씬)")]
    [SerializeField] private bool unlockedAtStart;
    [Tooltip("이 아이템을 얻으면 해금 (비워두면 사용 안 함)")]
    [SerializeField] private ItemSO unlockItem;

    private static EnemyUnlock _instance;
    private bool _unlocked;

    public static event Action Unlocked;

    public static bool CanAppear => _instance == null || _instance._unlocked;

    public static void Unlock()
    {
        if (_instance == null || _instance._unlocked) return;
        _instance._unlocked = true;
        Debug.Log("[EnemyUnlock] 적 등장 해금", _instance);
        Unlocked?.Invoke();
    }

    public void UnlockEnemies() => Unlock();

    private void Awake()
    {
        _instance = this;
        _unlocked = unlockedAtStart;
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }

    private void Update()
    {
        if (_unlocked || unlockItem == null || InventoryManager.instance == null) return;
        if (InventoryManager.instance.HasItem(unlockItem)) Unlock();
    }

    [Serializable]
    private class EnemyUnlockSaveData
    {
        public bool unlocked;
    }

    public string SaveId => "EnemyUnlock";
    public int RestoreOrder => SaveOrder_JCY.WorldObject;

    public string CaptureState()
        => JsonUtility.ToJson(new EnemyUnlockSaveData { unlocked = _unlocked });

    public void RestoreState(string json)
    {
        EnemyUnlockSaveData data = JsonUtility.FromJson<EnemyUnlockSaveData>(json);
        _unlocked = data.unlocked || unlockedAtStart;
    }
}

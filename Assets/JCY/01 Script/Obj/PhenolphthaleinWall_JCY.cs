using System;
using UnityEngine;

/// <summary>
/// 벽(상호작용 콜라이더)에 붙인다. E 로 상호작용하면 인벤토리가 열리고
/// 페놀프탈레인을 골라 "사용"하면, 연결한 EyeWaveRevealable 텍스트가 눈 변형 파동에 보이게 된다.
/// 이 오브젝트의 레이어는 PlayerInterecttion_JCY 의 _whatIsObj(Object) 에 포함돼야 한다.
/// </summary>
public class PhenolphthaleinWall_JCY : MonoBehaviour, IObject_JCY, ISaveable_JCY
{
    [Tooltip("벽에 사용할 아이템 (Phenolphthalein SO)")]
    [SerializeField] private ItemSO phenolphthaleinItem;

    [Tooltip("눈 변형으로 드러날 텍스트 오브젝트 (requiresPhenolphthalein 켜진 EyeWaveRevealable)")]
    [SerializeField] private EyeWaveRevealable[] revealTargets;

    [Tooltip("용액을 뿌리면 완료할 퀘스트 단계 (예: Q2_07_StrangeWall, 없으면 비워둔다)")]
    [SerializeField] private QuestStepData questStepOnApplied;

    [Tooltip("사용하면 인벤토리에서 1개 소모")]
    [SerializeField] private bool consumeItem = true;

    [Header("세이브")]
    [Tooltip("오브젝트마다 다른 ID (비어 있으면 자동 생성)")]
    [SerializeField] private string saveId;

    private bool applied;

    /// <summary>용액을 이미 뿌렸는지</summary>
    public bool IsApplied => applied;

    public void Interaction(PlayerInterecttion_JCY player, FadePanel_JCY fadePanelJcy = null)
    {
        if (applied || Time.timeScale == 0 || InventoryManager.instance == null ||
            InventoryManager.instance.IsRequesting || phenolphthaleinItem == null ||
            !InventoryManager.instance.HasItem(phenolphthaleinItem))
            return;

        InventoryManager.instance.BeginItemRequest(phenolphthaleinItem, OnPhenolphthaleinUsed);
    }

    private void OnPhenolphthaleinUsed()
    {
        if (applied || InventoryManager.instance == null || phenolphthaleinItem == null ||
            !InventoryManager.instance.HasItem(phenolphthaleinItem))
            return;

        ApplyToTargets();
        if (consumeItem)
            InventoryManager.instance.UseItem(phenolphthaleinItem);

        QuestStepUtil_JCY.Complete(questStepOnApplied);
    }

    // 아이템 소모 없이 "발라진 상태"만 적용 (불러오기에서도 사용)
    private void ApplyToTargets()
    {
        applied = true;
        if (revealTargets == null) return;

        foreach (EyeWaveRevealable target in revealTargets)
            if (target != null) target.ApplyPhenolphthalein();
    }

    // ───────── 세이브 ─────────
    public string SaveId => saveId;
    public int RestoreOrder => SaveOrder_JCY.WorldObject;

    public string CaptureState()
    {
        return JsonUtility.ToJson(new PhenolphthaleinWallSaveData_JCY { applied = applied });
    }

    public void RestoreState(string json)
    {
        PhenolphthaleinWallSaveData_JCY data = JsonUtility.FromJson<PhenolphthaleinWallSaveData_JCY>(json);
        if (data.applied)
            ApplyToTargets();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        SaveIdUtility_JCY.EnsureId(this, ref saveId);
    }
#endif
}

[Serializable]
public struct PhenolphthaleinWallSaveData_JCY
{
    public bool applied;
}

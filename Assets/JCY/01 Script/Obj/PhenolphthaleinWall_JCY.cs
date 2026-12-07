using System;
using UnityEngine;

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
    private EyeWaveRevealable[] appliedTargets = Array.Empty<EyeWaveRevealable>();

    public bool IsApplied => applied;

    public bool IsTextRevealed
    {
        get
        {
            if (!applied) return false;
            if (appliedTargets.Length == 0) return true;
            foreach (EyeWaveRevealable target in appliedTargets)
                if (target != null && target.HasBeenRevealed)
                    return true;
            return false;
        }
    }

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

    private void ApplyToTargets()
    {
        applied = true;

        var targets = new System.Collections.Generic.List<EyeWaveRevealable>();
        if (revealTargets != null)
        {
            foreach (EyeWaveRevealable target in revealTargets)
            {
                if (target == null) continue;
                target.ApplyPhenolphthalein();
                targets.Add(target);
            }
        }

        if (targets.Count == 0)
        {
            Debug.LogWarning("[PhenolphthaleinWall_JCY] Reveal Targets 가 비어 있어 씬에서 페놀프탈레인이 필요한 오브젝트를 자동으로 찾습니다.", this);
            foreach (EyeWaveRevealable target in FindObjectsByType<EyeWaveRevealable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!target.RequiresPhenolphthalein) continue;
                target.ApplyPhenolphthalein();
                targets.Add(target);
            }
        }

        appliedTargets = targets.ToArray();
    }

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

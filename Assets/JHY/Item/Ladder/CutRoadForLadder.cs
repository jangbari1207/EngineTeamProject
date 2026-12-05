using UnityEngine;

public class CutRoadForLadder : MonoBehaviour, IObject_JCY, ISaveable_JCY
{
    [SerializeField] private ItemSO requiredKey;
    [SerializeField] private GameObject ladder;
    [SerializeField] private Collider2D cliffCollider;

    [Header("세이브")]
    [Tooltip("오브젝트마다 다른 ID (비어 있으면 자동 생성)")]
    [SerializeField] private string saveId;

    private bool placed;

    public void Interaction(PlayerInterecttion_JCY player, FadePanel_JCY fadePanelJcy = null)
    {
        if (Time.timeScale == 0 || InventoryManager.instance == null ||
            InventoryManager.instance.IsRequesting || requiredKey == null ||
            !InventoryManager.instance.HasItem(requiredKey))
            return;

        InventoryManager.instance.BeginItemRequest(requiredKey, PlaceLadder);
    }
    private void PlaceLadder()
    {
        if (ladder == null || InventoryManager.instance == null || requiredKey == null ||
            !InventoryManager.instance.HasItem(requiredKey))
            return;

        ApplyPlaced();
        InventoryManager.instance.UseItem(requiredKey);

        // 직접 설치할 때만 소리 (불러오기 복원은 ApplyPlaced만 거치므로 소리 안 남)
        if (SoundManager.Instance != null)
            SoundManager.Instance.PlaySFX(SoundId.LadderPlace);
    }

    // 사다리를 이 자리에 설치한 상태로 만든다 (아이템 소모는 하지 않음 → 불러오기에서도 사용)
    private void ApplyPlaced()
    {
        placed = true;

        if (ladder != null)
        {
            ladder.transform.position = transform.position;
            Item ladderPickup = ladder.GetComponent<Item>();
            if (ladderPickup != null)
                ladderPickup.enabled = false;

            Collider2D[] ladderColliders = ladder.GetComponents<Collider2D>();
            foreach (Collider2D ladderCollider in ladderColliders)
                ladderCollider.enabled = false;

            ladder.SetActive(true);
        }

        if (cliffCollider != null)
            cliffCollider.enabled = false;

        gameObject.SetActive(false);
    }

    // ───────── 세이브 ─────────
    public string SaveId => saveId;
    // 사다리를 주웠으면 Item 복원이 사다리를 숨기므로, 그 뒤에 다시 설치 상태로 덮어쓴다
    public int RestoreOrder => SaveOrder_JCY.AfterWorldObject;

    public string CaptureState()
    {
        return JsonUtility.ToJson(new LadderSaveData_JCY { placed = placed });
    }

    public void RestoreState(string json)
    {
        LadderSaveData_JCY data = JsonUtility.FromJson<LadderSaveData_JCY>(json);
        if (data.placed)
            ApplyPlaced();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        SaveIdUtility_JCY.EnsureId(this, ref saveId);
    }
#endif
}

using UnityEngine;

public class CutRoadForLadder : MonoBehaviour, IObject_JCY
{
    [SerializeField] private ItemSO requiredKey;
    [SerializeField] private GameObject ladder;
    [SerializeField] private Collider2D cliffCollider;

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

        ladder.transform.position = transform.position;
        Item ladderPickup = ladder.GetComponent<Item>();
        if (ladderPickup != null)
            ladderPickup.enabled = false;

        Collider2D[] ladderColliders = ladder.GetComponents<Collider2D>();
        foreach (Collider2D ladderCollider in ladderColliders)
            ladderCollider.enabled = false;

        ladder.SetActive(true);
        if (cliffCollider != null)
            cliffCollider.enabled = false;

        InventoryManager.instance.UseItem(requiredKey);
        gameObject.SetActive(false);
    }
}

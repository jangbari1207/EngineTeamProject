using UnityEngine;

public class KeyColorChoice_JCY : MonoBehaviour
{
    [SerializeField] private ItemSO blueKeyItem;
    [Tooltip("열쇠를 얻었을 때 (SoundLibrary에 등록된 이름표)")]
    [SerializeField] private SoundId pickupSound = SoundId.KeyPickup;

    private bool hasCollectedKey;

    public void SelectBlueKey()
    {
        if (!ViewObject.IsOpen || hasCollectedKey)
            return;

        if (blueKeyItem == null || InventoryManager.instance == null)
        {
            Debug.LogWarning("[KeyColorChoice] BlueKey 또는 InventoryManager가 연결되지 않았습니다.", this);
            return;
        }

        int remaining = InventoryManager.instance.AddItem(blueKeyItem, 1);
        if (remaining > 0)
        {
            Debug.LogWarning("[KeyColorChoice] 인벤토리에 빈 칸이 없어 BlueKey를 넣지 못했습니다.", this);
            return;
        }

        hasCollectedKey = true;
        if (pickupSound != SoundId.None && SoundManager.Instance != null)
            SoundManager.Instance.PlaySFX(pickupSound);
        CloseSelectionPanel();
    }

    public void SelectWrongKey()
    {
        if (!ViewObject.IsOpen || hasCollectedKey)
            return;

        Debug.Log("[KeyColorChoice] 파란 열쇠가 아닌 선택지입니다.", this);
    }

    private void CloseSelectionPanel()
    {
        ViewObject viewObject = GetComponent<ViewObject>();
        if (viewObject != null)
            viewObject.enabled = false;

        Collider2D squareCollider = GetComponent<Collider2D>();
        if (squareCollider != null)
            squareCollider.enabled = false;
    }
}

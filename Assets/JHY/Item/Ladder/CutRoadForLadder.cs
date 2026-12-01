using UnityEngine;
using UnityEngine.InputSystem;

public class CutRoadForLadder : MonoBehaviour
{
    [SerializeField] private ItemSO requiredKey;
    private bool isPlayerInRange = false;
    [SerializeField] private GameObject ladder;
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
            isPlayerInRange = true;
    }
    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
            isPlayerInRange = false;
    }
    private void Update()
    {
        if (Time.timeScale == 0 || ItemUseUI.IsOpen) return;

        // 보유 여부와 상관없이 선택창을 띄우고, 플레이어가 인벤토리에서 직접 사다리를 고른다
        if (isPlayerInRange && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            ItemUseUI.instance.Open(requiredKey, PlaceLadder);
    }
    private void PlaceLadder()
    {
        ladder.SetActive(true);
        InventoryManager.instance.UseItem(requiredKey);
        gameObject.SetActive(false);
    }
}

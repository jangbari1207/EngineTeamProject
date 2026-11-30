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
        if (Time.timeScale == 0) return;

        if (isPlayerInRange && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (InventoryManager.instance.HasItem(requiredKey))
                ItemUseUI.instance.Open(requiredKey, PlaceLadder);
            else
                Debug.Log("사다리 필요.");
        }
    }
    private void PlaceLadder()
    {
        ladder.SetActive(true);
        InventoryManager.instance.UseItem(requiredKey);
        gameObject.SetActive(false);
    }
}

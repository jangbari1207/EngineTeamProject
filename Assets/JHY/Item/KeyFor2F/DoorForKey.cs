using UnityEngine;
using UnityEngine.InputSystem;

public class DoorForKey : MonoBehaviour
{
    [SerializeField] private ItemSO requiredKey;
    private bool isPlayerInRange = false;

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
                ItemUseUI.instance.Open(requiredKey, OpenDoor);
            else
                Debug.Log("열쇠가 필요하다.");
        }
    }
    private void OpenDoor()
    {
        gameObject.SetActive(false);
    }
}

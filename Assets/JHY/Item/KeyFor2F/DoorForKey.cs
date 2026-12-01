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
        if (Time.timeScale == 0 || ItemUseUI.IsOpen) return;

        // 보유 여부와 상관없이 선택창을 띄우고, 플레이어가 인벤토리에서 직접 열쇠를 고른다
        if (isPlayerInRange && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            ItemUseUI.instance.Open(requiredKey, OpenDoor);
    }
    private void OpenDoor()
    {
        gameObject.SetActive(false);
    }
}

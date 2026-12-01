using UnityEngine;
using UnityEngine.InputSystem;

public class PendantBox : MonoBehaviour
{
    [SerializeField] private ItemSO requiredPendant;   
    [SerializeField] private ItemSO rewardKey;       
    [SerializeField] private Sprite openedSprite;      
    [SerializeField] private ChoiceVisual choiceVisual;   // 확인창에 보여 줄 목함 그림(선택)

    private bool isPlayerInRange;
    private bool opened;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player")) isPlayerInRange = true;
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player")) isPlayerInRange = false;
    }

    private void Update()
    {
        if (opened || Time.timeScale == 0 || ItemUseUI.IsOpen) return;
        if (!isPlayerInRange || Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame) return;

        // 보유 여부와 상관없이 선택창을 띄우고, 플레이어가 인벤토리에서 직접 펜던트를 고른다
        ItemUseUI.instance.Open(requiredPendant, OpenBox, choiceVisual);
    }

    private void OpenBox()
    {
        opened = true;
        InventoryManager.instance.UseItem(requiredPendant);
        InventoryManager.instance.AddItem(rewardKey, 1);

        if (openedSprite != null && TryGetComponent(out SpriteRenderer sr))
            sr.sprite = openedSprite;
    }
}

using UnityEngine;
using UnityEngine.InputSystem;

public class Ample : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    [SerializeField] private ItemSO match;          // 성냥
    [SerializeField] private ItemSO keyReward;      // 얻는 열쇠
    [SerializeField] private GameObject choicePanel; // 앰플 선택창
    [SerializeField] private GameObject matchButton; // "성냥 사용" 버튼
    private bool isPlayerInRange = false;
    private bool opened = false;

    private void Awake()
    {
        choicePanel.SetActive(false);
    }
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
        if (Time.timeScale == 0 || opened || IsOpen) return;

        if (isPlayerInRange && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            matchButton.SetActive(InventoryManager.instance.HasItem(match));  
            IsOpen = true;
            choicePanel.SetActive(true);
        }
    }
    public void OpenWithMatch()  
    {
        ClosePanel();
        opened = true;
        InventoryManager.instance.UseItem(match);
        InventoryManager.instance.AddItem(keyReward, 1);
        gameObject.SetActive(false);
    }
    public void OpenPlain()       
    {
        ClosePanel();
        Debug.Log("Die");
        //PlayerHealth.instance.TakeDamage(PlayerHealth.instance.maxHealth);
    }
    public void ClosePanel()      
    {
        IsOpen = false;
        choicePanel.SetActive(false);
    }
}

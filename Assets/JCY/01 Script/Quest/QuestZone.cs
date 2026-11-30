using UnityEngine;

public class QuestZone : MonoBehaviour
{
    [SerializeField] private string questCode;  

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player") && QuestManager.instance != null)
            QuestManager.instance.TryComplete(questCode);
    }
}

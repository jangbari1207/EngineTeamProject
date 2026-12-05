using UnityEngine;
using UnityEngine.InputSystem;

public class LockedFloor : MonoBehaviour, ISaveable_JCY
{
    [SerializeField] private ItemSO requiredKey;
    [SerializeField] private string questCode;

    [Header("세이브")]
    [Tooltip("오브젝트마다 다른 ID (비어 있으면 자동 생성)")]
    [SerializeField] private string saveId;

    private bool isPlayerInRange = false;
    private bool unlocked;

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
            {
                QuestManager.instance.TryComplete(questCode);
                InventoryManager.instance.UseItem(requiredKey);
                unlocked = true;
                gameObject.SetActive(false);
            }
            else
            {
                Debug.Log("열쇠가 필요하다.");   // 나중에 대사창으로 바꾸면 됨
            }
        }
    }

    // ───────── 세이브 ─────────
    public string SaveId => saveId;
    public int RestoreOrder => SaveOrder_JCY.WorldObject;

    public string CaptureState()
    {
        return JsonUtility.ToJson(new FlagSaveData_JCY { done = unlocked });
    }

    public void RestoreState(string json)
    {
        FlagSaveData_JCY data = JsonUtility.FromJson<FlagSaveData_JCY>(json);
        unlocked = data.done;

        // 열쇠를 이미 써서 열었으면 사라진 상태로 (퀘스트가 다시 켜도 그 뒤에 복원되므로 이 값이 이김)
        if (unlocked)
            gameObject.SetActive(false);
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        SaveIdUtility_JCY.EnsureId(this, ref saveId);
    }
#endif
}

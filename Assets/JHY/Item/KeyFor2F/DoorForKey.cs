using UnityEngine;
using UnityEngine.InputSystem;

public class DoorForKey : MonoBehaviour, ISaveable_JCY
{
    [SerializeField] private ItemSO requiredKey;

    [Header("세이브")]
    [Tooltip("오브젝트마다 다른 ID (비어 있으면 자동 생성)")]
    [SerializeField] private string saveId;

    private bool isPlayerInRange = false;
    private bool opened;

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
        opened = true;
        gameObject.SetActive(false);
    }

    // ───────── 세이브 ─────────
    public string SaveId => saveId;
    public int RestoreOrder => SaveOrder_JCY.WorldObject;

    public string CaptureState()
    {
        return JsonUtility.ToJson(new FlagSaveData_JCY { done = opened });
    }

    public void RestoreState(string json)
    {
        FlagSaveData_JCY data = JsonUtility.FromJson<FlagSaveData_JCY>(json);
        opened = data.done;

        // 연 문은 사라진 상태로
        if (opened)
            gameObject.SetActive(false);
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        SaveIdUtility_JCY.EnsureId(this, ref saveId);
    }
#endif
}

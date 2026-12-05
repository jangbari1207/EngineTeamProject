using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class Ample : MonoBehaviour, ISaveable_JCY
{
    public static bool IsOpen { get; private set; }

    [SerializeField] private ItemSO match;
    [SerializeField] private ItemSO keyReward;
    [SerializeField] private GameObject choicePanel;
    [SerializeField] private GameObject matchButton;   // 이제 숨기지 않는다 (기존 연결 유지용)

    [Header("그림 (선택)")]
    [SerializeField] private Image displayImage;       // choicePanel 안의 Image
    [SerializeField] private Sprite beforeSprite;      // 열기 전 앰플
    [SerializeField] private Sprite afterPlainSprite;  // 그냥 열었을 때
    [SerializeField] private Sprite afterMatchSprite;  // 성냥을 사용했을 때
    [SerializeField, Min(0f)] private float afterHoldTime = 0.8f;

    [Header("안내 문구 (선택)")]
    [SerializeField] private TMP_Text noticeText;      // choicePanel 안의 Text
    [SerializeField] private string needMatchMessage = "성냥이 필요하다.";
    [SerializeField, Min(0f)] private float noticeTime = 1.5f;

    [Header("세이브")]
    [Tooltip("오브젝트마다 다른 ID (비어 있으면 자동 생성)")]
    [SerializeField] private string saveId;

    private bool isPlayerInRange = false;
    private bool opened = false;
    private bool busy = false;
    private Coroutine noticeRoutine;

    private void Awake()
    {
        choicePanel.SetActive(false);
        SetNotice("");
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
            if (matchButton != null) matchButton.SetActive(true);   // 성냥이 없어도 보인다
            busy = false;
            SetImage(beforeSprite);
            SetNotice("");
            IsOpen = true;
            choicePanel.SetActive(true);
        }
    }

    // 버튼: "도구를 사용한다" → 인벤토리를 열고 플레이어가 직접 성냥을 고른다
    public void OpenWithMatch()
    {
        if (busy) return;

        choicePanel.SetActive(false);   // IsOpen 은 유지
        InventoryManager.instance.BeginItemRequest(match, OnMatchSelected, OnMatchRequestCanceled);
    }

    private void OnMatchSelected()
    {
        choicePanel.SetActive(true);
        StartCoroutine(ResolveRoutine(afterMatchSprite, () =>
        {
            opened = true;
            InventoryManager.instance.UseItem(match);
            InventoryManager.instance.AddItem(keyReward, 1);
            gameObject.SetActive(false);
        }));
    }

    // 인벤토리를 그냥 닫으면 앰플 선택창으로 돌아온다
    private void OnMatchRequestCanceled()
    {
        choicePanel.SetActive(true);
    }

    // 버튼: "연다"
    public void OpenPlain()
    {
        if (busy) return;

        StartCoroutine(ResolveRoutine(afterPlainSprite, () =>
        {
            Debug.Log("Die");
            //PlayerHealth.instance.TakeDamage(PlayerHealth.instance.maxHealth);
        }));
    }

    // 버튼: 닫기 / 취소
    public void ClosePanel()
    {
        if (busy) return;
        IsOpen = false;
        choicePanel.SetActive(false);
        SetNotice("");
    }

    // 그림을 바꿔 잠깐 보여 준 뒤 패널을 닫고 결과를 실행한다
    private IEnumerator ResolveRoutine(Sprite afterSprite, System.Action result)
    {
        busy = true;
        SetNotice("");
        if (afterSprite != null)
        {
            SetImage(afterSprite);
            yield return new WaitForSecondsRealtime(afterHoldTime);
        }
        busy = false;

        ClosePanel();
        result?.Invoke();
    }

    private void ShowNotice(string message)
    {
        Debug.Log(message);
        if (noticeText == null) return;

        if (noticeRoutine != null) StopCoroutine(noticeRoutine);
        noticeRoutine = StartCoroutine(NoticeRoutine(message));
    }

    private IEnumerator NoticeRoutine(string message)
    {
        SetNotice(message);
        yield return new WaitForSecondsRealtime(noticeTime);
        SetNotice("");
        noticeRoutine = null;
    }

    private void SetNotice(string message)
    {
        if (noticeText != null) noticeText.text = message;
    }

    private void SetImage(Sprite sprite)
    {
        if (displayImage == null) return;
        displayImage.sprite = sprite;
        displayImage.enabled = sprite != null;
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

        // 성냥으로 연 앰플은 사라진 상태로 (성냥 사용 / 열쇠 지급은 인벤토리 세이브에 이미 반영됨)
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

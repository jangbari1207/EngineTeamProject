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
    [SerializeField] private AmpleMonsterCutscene plainOpenCutscene;
    [SerializeField] private GameObject choicePanel;
    [SerializeField] private GameObject matchButton;   

    [Header("그림 (선택)")]
    [SerializeField] private Image displayImage;     
    [SerializeField] private Sprite beforeSprite;  
    [SerializeField] private Sprite afterPlainSprite;
    [SerializeField, Min(0f)] private float afterHoldTime = 0.8f;

    [Header("성냥 사용 연출 (화면 페이드)")]
    [SerializeField, Min(0f)] private float fadeInTime = 0.5f;
    [SerializeField, Min(0f)] private float fadeBlackTime = 0.3f;
    [SerializeField, Min(0f)] private float fadeOutTime = 0.5f;

    [Header("안내 문구 (선택)")]
    [SerializeField] private TMP_Text noticeText;     
    [SerializeField] private string needMatchMessage = "성냥이 필요하다.";
    [SerializeField, Min(0f)] private float noticeTime = 1.5f;

    [Header("세이브")]
    [Tooltip("오브젝트마다 다른 ID (비어 있으면 자동 생성)")]
    [SerializeField] private string saveId;

    private bool isPlayerInRange = false;
    private bool opened = false;
    private bool busy = false;
    private bool cutscenePlaying = false;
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
        if (Time.timeScale == 0 || opened || IsOpen || cutscenePlaying) return;

        if (isPlayerInRange && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (matchButton != null) matchButton.SetActive(true);  
            busy = false;
            SetImage(beforeSprite);
            SetNotice("");
            IsOpen = true;
            choicePanel.SetActive(true);
        }
    }

    public void OpenWithMatch()
    {
        if (busy) return;

        choicePanel.SetActive(false);   // IsOpen 은 유지
        InventoryManager.instance.BeginItemRequest(match, OnMatchSelected, OnMatchRequestCanceled);
    }

    // 그림을 바꾸지 않고 화면 페이드를 한 번 재생한다. 아이템 교환은 화면이 어두워진 순간에 한다
    private void OnMatchSelected()
    {
        busy = true;   // 페이드 중에는 Esc 로 닫거나 다시 열 수 없다
        SetNotice("");
        SoundManager.Instance.PlaySFX(SoundId.MatchBurn);

        FadePanel_JCY fade = FindFirstObjectByType<FadePanel_JCY>(FindObjectsInactive.Include);
        if (fade != null)
            fade.FadeInOut(fadeInTime, fadeBlackTime, fadeOutTime, FinishMatchOpen);
        else
            FinishMatchOpen();
    }

    private void FinishMatchOpen()
    {
        busy = false;
        ClosePanel();
        opened = true;
        InventoryManager.instance.UseItem(match);
        InventoryManager.instance.AddItem(keyReward, 1);
        gameObject.SetActive(false);
    }

    private void OnMatchRequestCanceled()
    {
        choicePanel.SetActive(true);
    }

    public void OpenPlain()
    {
        if (busy) return;

        // 그냥 열면 몬스터에게 죽으므로, 열기 직전 상태를 저장해 둔다 (죽은 뒤 이어하면 앰플을 열기 전으로 돌아감)
        SaveManager_JCY saveManager = SaveManager_JCY.Instance;
        if (saveManager != null)
            saveManager.SaveBeforeDeathTrap("앰플 열기 전");

        StartCoroutine(ResolveRoutine(afterPlainSprite, () =>
        {
            cutscenePlaying = true;  
            if (plainOpenCutscene == null) plainOpenCutscene = GetComponent<AmpleMonsterCutscene>();
            if (plainOpenCutscene != null) plainOpenCutscene.Play();
            else PlayerHealth.instance.Die();
        }));
    }

    public void ClosePanel()
    {
        if (busy) return;
        IsOpen = false;
        choicePanel.SetActive(false);
        SetNotice("");
    }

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

using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 책장에 붙인다. E 로 상호작용하면 기록지 창이 뜨고, TalkManager 대사창의 선택지로 "빼낸다 / 안 빼낸다" 를 고른다.
/// isFakeRecord 가 켜진 책장에서 "빼낸다" 를 고르면 달칵 소리 + 독백과 함께 targetDoor 가 열린다.
/// 선택지 버튼은 TalkManager 의 selectionButtons 를 그대로 쓴다 (따로 연결할 필요 없음).
/// 기록지 창은 책장 여러 개가 같이 써도 된다.
/// 이 오브젝트의 레이어는 PlayerInterecttion_JCY 의 _whatIsObj(Object) 에 포함돼야 한다.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class RecordShelf_JCY : MonoBehaviour, IObject_JCY, ISaveable_JCY
{
    /// <summary>기록지 창이 떠 있는지 (책장 전체 공용)</summary>
    public static bool IsOpen { get; private set; }

    [Header("기록지 창 (책장끼리 같이 써도 됨)")]
    [SerializeField] private GameObject viewPanel;     // 전체 화면 패널
    [SerializeField] private Image viewImage;          // 패널 안 기록지 이미지
    [Tooltip("이 책장에서 보여줄 기록지 그림 (비우면 창에 들어 있던 그림 그대로)")]
    [SerializeField] private Sprite recordSprite;

    [Header("선택지 (TalkManager 대사창 버튼 사용)")]
    [SerializeField] private string choiceTitle = TalkManager.PlayerName;
    [SerializeField] private string choiceQuestion = "이 기록을 빼낼까?";
    [SerializeField] private string pullText = "빼낸다";
    [SerializeField] private string leaveText = "안 빼낸다";

    [Header("위조된 기록")]
    [Tooltip("켜면 이 책장의 기록이 위조된 기록 → 빼내면 문이 열린다")]
    [SerializeField] private bool isFakeRecord;
    [Tooltip("위조된 기록을 빼내면 열릴 문")]
    [SerializeField] private Door_JCY targetDoor;
    [Tooltip("체크하면 게임 시작 시 문을 잠가둔다 (위조된 기록 책장에서만)")]
    [SerializeField] private bool lockDoorOnStart = true;
    [Tooltip("빼냈을 때 (SoundLibrary에 등록된 이름표). 달칵 소리")]
    [SerializeField] private SoundId pullSound = SoundId.DoorUnlock;
    [Tooltip("넣으면 아래 문자열 대신 이 대사를 쓴다")]
    [SerializeField] private TalkTextSO openedTalkText;
    [SerializeField] private string openedDialogue = "어딘가 열리는 소리가 들렸다.";
    [Tooltip("빼냈을 때 완료할 퀘스트 단계 (없으면 비워둔다)")]
    [SerializeField] private QuestStepData questStepOnPulled;

    [Header("빼냈을 때 떨어지는 기록지 (위조된 기록만, 액자 떨어지는 연출과 같음)")]
    [Tooltip("떨어질 기록지 스프라이트 렌더러. 평소엔 숨어 있다가 빼내면 나타나서 떨어진다.\n" +
             "그림이 비어 있으면 위의 Record Sprite 를 넣는다. 비워두면 아무것도 안 떨어진다")]
    [SerializeField] private SpriteRenderer fallingRecord;
    [SerializeField, Min(0.05f)] private float fallDuration = 0.4f;
    [Tooltip("바닥에 닿는 순간 소리")]
    [SerializeField] private SoundId fallSound = SoundId.FrameFall;

    [Header("가짜가 아닌 기록을 빼냈을 때 (비우면 아무 일 없음)")]
    [SerializeField] private string wrongDialogue = "";

    [Header("세이브 (위조된 기록 책장일 때만 저장)")]
    [Tooltip("오브젝트마다 다른 ID (비어 있으면 자동 생성)")]
    [SerializeField] private string saveId;

    [SerializeField] private EnemyDirector _director;

    private const int PullIndex = 0;

    // 떨어진 기록지의 최종 모습 (ViewObject 액자와 같은 값, 연출과 불러오기에서 같이 사용)
    private const float FallOffsetY = 0.35f;
    private const float FallAngleZ = -80f;
    private Tween fallTween;

    private bool isViewing;
    private bool waitingChoice;
    private bool solved;
    private Collider2D shelfCollider;

    private void Awake()
    {
        shelfCollider = GetComponent<Collider2D>();

        if (fallingRecord != null)
        {
            if (fallingRecord.sprite == null && recordSprite != null)
                fallingRecord.sprite = recordSprite;
            // 빼내기 전에는 숨겨둔다 (불러오기로 이미 빼낸 상태면 ApplyFallenPose 가 다시 켠다)
            if (!solved)
                fallingRecord.enabled = false;
        }
    }

    private void Start()
    {
        if (isFakeRecord && lockDoorOnStart && !solved && targetDoor != null)
            targetDoor.SetLocked(true);
    }

    public void Interaction(PlayerInterecttion_JCY player, FadePanel_JCY fadePanelJcy = null)
    {
        // 창이 떠 있는 동안에는 선택지 버튼으로만 닫는다
        if (isViewing || solved || Time.timeScale == 0 || IsOpen || ViewObject.IsOpen)
            return;

        if (viewPanel == null)
        {
            Debug.LogError($"{name}: 기록지 창(viewPanel)이 연결되지 않았습니다.", this);
            return;
        }

        TalkManager talkManager = TalkManager.Instance;
        if (talkManager == null || talkManager._isDisplay || talkManager.IsSelecting)
            return;

        SetView(true);

        waitingChoice = true;
        talkManager.ShowObjectInfo(choiceTitle, choiceQuestion, OnChoice, pullText, leaveText);
    }

    private void Update()
    {
        if (!isViewing || !waitingChoice)
            return;

        // 다른 이유로 대사창/선택지가 닫혀버렸으면 기록지 창도 닫는다
        TalkManager talkManager = TalkManager.Instance;
        if (talkManager == null || (!talkManager._isDisplay && !talkManager.IsSelecting))
            SetView(false);
    }

    private void OnChoice(int index)
    {
        if (!isViewing)
            return;

        SetView(false);

        if (index != PullIndex)
            return;

        if (!isFakeRecord)
        {
            _director.StartChaseAt(new Vector3(transform.position.x , transform.position.y - 2, transform.position.z));
 
            if (!string.IsNullOrEmpty(wrongDialogue))
                StartCoroutine(ShowTalkNextFrame(null, wrongDialogue));
            return;
        }

        ApplySolved();

        if (pullSound != SoundId.None && SoundManager.Instance != null)
            SoundManager.Instance.PlaySFX(pullSound);

        PlayFall();

        QuestStepUtil_JCY.Complete(questStepOnPulled);
        StartCoroutine(ShowTalkNextFrame(openedTalkText, openedDialogue));
    }

    private void SetView(bool open)
    {
        isViewing = open;
        IsOpen = open;
        if (!open)
            waitingChoice = false;

        if (open && viewImage != null && recordSprite != null)
            viewImage.sprite = recordSprite;

        if (viewPanel != null)
            viewPanel.SetActive(open);
    }

    private IEnumerator ShowTalkNextFrame(TalkTextSO talkText, string dialogue)
    {
        // 선택지 대사창이 닫힌 다음 프레임에 독백
        yield return null;
        TalkManager talkManager = TalkManager.Instance;
        if (talkManager == null)
            yield break;

        if (talkText != null)
            talkManager.ShowTalk(talkText);
        else if (!string.IsNullOrEmpty(dialogue))
            talkManager.ShowTalk(TalkManager.PlayerName, dialogue);
    }

    // 빼낸 뒤 상태: 문 열림, 책장은 더 이상 상호작용 안 됨 (불러오기에서도 사용)
    private void ApplySolved()
    {
        solved = true;
        if (shelfCollider != null)
            shelfCollider.enabled = false;

        if (targetDoor != null)
            targetDoor.SetLocked(false);
        else
            Debug.LogError($"{name}: 열 문(targetDoor)이 연결되지 않았습니다.", this);
    }

    // 빼낸 기록지가 나타나서 기울며 아래로 떨어진다 (ViewObject 액자 떨어지는 연출과 같음)
    private void PlayFall()
    {
        if (fallingRecord == null)
            return;

        fallingRecord.enabled = true;
        Transform record = fallingRecord.transform;

        fallTween?.Kill();
        fallTween = DOTween.Sequence()
            .Join(record.DOMoveY(record.position.y - FallOffsetY, fallDuration).SetEase(Ease.InQuad))
            .Join(record.DORotate(new Vector3(0f, 0f, FallAngleZ), fallDuration).SetEase(Ease.InQuad))
            .OnComplete(() =>
            {
                // 바닥에 닿는 순간 (불러오기 복원에서는 이 연출을 안 거치므로 소리 안 남)
                if (fallSound != SoundId.None && SoundManager.Instance != null)
                    SoundManager.Instance.PlaySFX(fallSound);
            })
            .SetLink(fallingRecord.gameObject)
            .SetUpdate(true);   // 바로 이어지는 독백 대사가 시간을 멈춰도 끝까지 떨어지게
    }

    private void OnDisable()
    {
        fallTween?.Kill();
        if (isViewing) SetView(false);
    }

    // ───────── 세이브 ─────────
    // 가짜가 아닌 책장은 저장할 상태가 없으므로 null → 저장 대상에서 빠짐
    public string SaveId => isFakeRecord ? saveId : null;
    public int RestoreOrder => SaveOrder_JCY.WorldObject;

    public string CaptureState()
    {
        return JsonUtility.ToJson(new FlagSaveData_JCY { done = solved });
    }

    public void RestoreState(string json)
    {
        FlagSaveData_JCY data = JsonUtility.FromJson<FlagSaveData_JCY>(json);
        if (!data.done || solved)
            return;

        ApplySolved();

        // 떨어지는 연출 없이 떨어진 결과 모습만 적용
        if (fallingRecord != null)
        {
            fallTween?.Kill();
            fallingRecord.enabled = true;
            fallingRecord.transform.position += Vector3.down * FallOffsetY;
            fallingRecord.transform.rotation = Quaternion.Euler(0f, 0f, FallAngleZ);
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        SaveIdUtility_JCY.EnsureId(this, ref saveId);
    }
#endif
}

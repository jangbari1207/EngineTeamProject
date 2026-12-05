using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 오브젝트에 붙이고 Key 만 적으면, 상호작용(E)할 때 ItemTalkSO_JCY 에서 그 Key 의 독백을 띄운다.
/// 자물쇠·열쇠처럼 Key 의 "hideWhenCompleted" 가 켜진 독백은 아래 완료 조건을 채우면 더 이상 나오지 않는다.
///  - 같은 오브젝트(또는 연결한) 문이 열렸을 때
///  - 연결한 아이템을 한 번이라도 얻었을 때
///  - 다른 스크립트/이벤트에서 MarkCompleted() 를 불렀을 때
/// </summary>
public class ItemTalk_JCY : MonoBehaviour, IObjectDescription_JCY, ISaveable_JCY
{
    [Header("독백")]
    [Tooltip("비워두면 Resources/ItemTalk/ItemTalkData 를 쓴다")]
    [SerializeField] private ItemTalkSO_JCY talkData;
    [Tooltip("노션 표의 Key (예: 1_Parlor_Bed)")]
    [SerializeField] private string talkKey;

    [Header("완료 조건 (자물쇠 / 열쇠)")]
    [Tooltip("이 문이 열리면 완료. 비워두면 같은 오브젝트의 Door_JCY 를 쓴다")]
    [SerializeField] private Door_JCY completeWhenDoorUnlocked;
    [Tooltip("이 아이템을 한 번이라도 얻으면 완료 (예: 시체 품의 열쇠, 목함의 열쇠)")]
    [SerializeField] private ItemSO completeWhenItemObtained;

    [Header("세이브")]
    [Tooltip("오브젝트마다 다른 ID (비어 있으면 자동 생성)")]
    [SerializeField] private string saveId;

    private bool _completed;

    public string TalkKey => talkKey;
    public ItemTalkSO_JCY Data => talkData != null ? talkData : ItemTalkSO_JCY.Default;

    private void Awake()
    {
        if (completeWhenDoorUnlocked == null)
            completeWhenDoorUnlocked = GetComponent<Door_JCY>();
    }

    private void Update()
    {
        // 열쇠를 얻자마자 문에 써서 사라져도 "얻었음"을 놓치지 않도록 매 프레임 확인
        if (_completed || completeWhenItemObtained == null || InventoryManager.instance == null)
            return;

        if (InventoryManager.instance.HasItem(completeWhenItemObtained))
            _completed = true;
    }

    /// <summary>퍼즐을 풀었을 때 등 외부에서 완료 처리 (UnityEvent 에 연결해도 된다)</summary>
    public void MarkCompleted()
    {
        _completed = true;
    }

    public bool IsCompleted
    {
        get
        {
            if (_completed)
                return true;

            if (completeWhenDoorUnlocked != null && !completeWhenDoorUnlocked.IsLocked)
                return true;

            if (completeWhenItemObtained != null && InventoryManager.instance != null &&
                InventoryManager.instance.HasItem(completeWhenItemObtained))
            {
                _completed = true;
                return true;
            }

            return false;
        }
    }

    /// <summary>지금 띄울 독백이 있는지. ignoreCompletion 이면 완료돼도 내용을 돌려준다 (완료되는 그 순간용)</summary>
    public bool TryGetLine(out string title, out string content, bool ignoreCompletion = false)
    {
        title = null;
        content = null;

        ItemTalkSO_JCY data = Data;
        if (data == null || !data.TryGet(talkKey, out ItemTalkSO_JCY.Entry entry))
        {
            if (data != null && !string.IsNullOrWhiteSpace(talkKey))
                Debug.LogWarning($"[ItemTalk] '{talkKey}' Key 가 데이터에 없습니다.", this);
            return false;
        }

        if (string.IsNullOrWhiteSpace(entry.content))
            return false;

        if (!ignoreCompletion && entry.hideWhenCompleted && IsCompleted)
            return false;

        title = entry.objectName;
        content = entry.content;
        return true;
    }

    public bool HasLine(bool ignoreCompletion = false)
    {
        return TryGetLine(out _, out _, ignoreCompletion);
    }

    /// <summary>바로 띄운다. 띄웠으면 true</summary>
    public bool TryShow(bool ignoreCompletion = false)
    {
        TalkManager talkManager = TalkManager.Instance;
        if (talkManager == null || !TryGetLine(out string title, out string content, ignoreCompletion))
            return false;

        talkManager.ShowObjectInfo(title, content);
        return true;
    }

    // E 상호작용 (PlayerInterecttion_JCY 가 부른다)
    public void ShowDescription()
    {
        ShowWhenReady(false);
    }

    /// <summary>그림 보기 창 등이 닫힌 뒤에 띄운다. 아이템을 주워 오브젝트가 꺼져도 동작한다</summary>
    public void ShowWhenReady(bool ignoreCompletion)
    {
        if (TryGetLine(out string title, out string content, ignoreCompletion))
            Request(title, content);
    }

    /// <summary>아이템 획득 기본 문구 "{아이템명}을/를 얻었다." 를 띄운다</summary>
    public static void ShowGetItem(ItemSO item)
    {
        if (item == null)
            return;

        ItemTalkSO_JCY data = ItemTalkSO_JCY.Default;
        string line = data != null
            ? data.FormatGetItem(item.itemName)
            : ItemTalkSO_JCY.FillItemName(ItemTalkSO_JCY.ItemNameToken + ItemTalkSO_JCY.ObjectJosaToken + " 얻었다.", item.itemName);

        Request(item.itemName, line);
    }

    // ───────── 띄우기 (공용) ─────────

    // 다른 대사창이 닫히길 기다리는 최대 시간(초). 넘으면 이 독백은 건너뛴다
    private const float MaxWaitOtherTalk = 3f;

    private static string _lastContent;

    // 오브젝트가 주운 뒤 꺼져도 되도록 코루틴은 TalkManager 에서 돌린다
    private static void Request(string title, string content)
    {
        TalkManager talkManager = TalkManager.Instance;
        if (talkManager == null || string.IsNullOrEmpty(content))
            return;

        // 같은 독백이 이미 떠 있으면 E 를 다시 눌러도 또 띄우지 않는다
        if (talkManager._isDisplay && _lastContent == content)
            return;

        talkManager.StartCoroutine(ShowRoutine(title, content));
    }

    private static IEnumerator ShowRoutine(string title, string content)
    {
        // 같은 프레임에 시작된 잠금 해제·퀘스트 대사가 먼저 자리를 잡도록 한 프레임 뒤에
        yield return null;

        // 그림 보기 창 / 선택지 창(게임 정지)이 닫힐 때까지
        yield return new WaitUntil(() => !ViewObject.IsOpen && Time.timeScale > 0f);

        // 다른 대사가 떠 있으면 끝날 때까지 기다리고, 너무 오래 걸리면 건너뛴다 (대화를 덮어쓰지 않게)
        float waited = 0f;
        while (TalkManager.Instance != null && TalkManager.Instance._isDisplay)
        {
            waited += Time.unscaledDeltaTime;
            if (waited > MaxWaitOtherTalk)
                yield break;
            yield return null;
        }

        if (TalkManager.Instance == null)
            yield break;

        _lastContent = content;
        TalkManager.Instance.ShowObjectInfo(title, content);
    }

    // ───────── 세이브 ─────────
    public string SaveId => saveId;
    public int RestoreOrder => SaveOrder_JCY.WorldObject;

    public string CaptureState()
    {
        return JsonUtility.ToJson(new ItemTalkSaveData_JCY { completed = _completed });
    }

    public void RestoreState(string json)
    {
        ItemTalkSaveData_JCY data = JsonUtility.FromJson<ItemTalkSaveData_JCY>(json);
        _completed = data.completed;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        SaveIdUtility_JCY.EnsureId(this, ref saveId);
    }
#endif
}

[Serializable]
public struct ItemTalkSaveData_JCY
{
    public bool completed;
}

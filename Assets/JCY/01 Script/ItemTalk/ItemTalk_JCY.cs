using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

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

    [Header("선택지")]
    [Tooltip("켜면 독백이 끝난 뒤 아래 선택지를 띄운다")]
    [SerializeField] private bool isSelect;
    [Tooltip("버튼에 나올 글자와, 골랐을 때 할 일. 위에서부터 0, 1, 2 … 번")]
    [SerializeField] private List<Choice> choices = new List<Choice>
    {
        new Choice { text = "가져간다", markCompleted = true },
        new Choice { text = "지나친다" }
    };

    [Serializable]
    public class Choice
    {
        [Tooltip("버튼에 나오는 글자")]
        public string text;

        [Tooltip("고르면 인벤토리에 넣을 아이템 (없으면 비워둔다)")]
        public ItemSO giveItem;
        [Min(1)] public int giveCount = 1;

        [Tooltip("고르면 이 오브젝트를 숨긴다 (가져가서 사라지는 물건)")]
        public bool hideObject;

        [Tooltip("고르면 완료 처리 → 데이터에서 hideWhenCompleted 가 켜진 독백은 더 이상 안 나온다")]
        public bool markCompleted;

        [Tooltip("고르면 추가로 실행할 것")]
        public UnityEvent onSelected;
    }

    [Header("세이브")]
    [Tooltip("오브젝트마다 다른 ID (비어 있으면 자동 생성)")]
    [SerializeField] private string saveId;

    private bool _completed;
    private bool _hiddenByChoice;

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

    public void ShowDescription()
    {
        ShowWhenReady(false);
    }

    public void ShowWhenReady(bool ignoreCompletion)
    {
        if (!TryGetLine(out string title, out string content, ignoreCompletion))
            return;

        // 아이템을 얻는 순간(ignoreCompletion)의 독백은 주인공이 말하는 것이므로 제목은 주인공 이름
        if (ignoreCompletion)
            title = TalkManager.PlayerName;

        // 아이템을 얻는 순간(ignoreCompletion)에는 선택지 없이 독백만
        if (isSelect && !ignoreCompletion && TryGetChoiceTexts(out string[] choiceTexts))
            Request(title, content, OnChoiceSelected, choiceTexts);
        else
            Request(title, content);
    }

    // ───────── 선택지 ─────────

    private bool TryGetChoiceTexts(out string[] texts)
    {
        texts = null;
        if (choices == null || choices.Count == 0)
            return false;

        texts = new string[choices.Count];
        for (int i = 0; i < choices.Count; i++)
            texts[i] = choices[i] != null ? choices[i].text : string.Empty;
        return true;
    }

    private void OnChoiceSelected(int index)
    {
        // 고르는 사이에 오브젝트가 사라졌으면 무시
        if (this == null || choices == null || index < 0 || index >= choices.Count || choices[index] == null)
            return;

        Choice choice = choices[index];

        if (choice.giveItem != null)
        {
            InventoryManager inventory = InventoryManager.instance;
            int remaining = inventory != null ? inventory.AddItem(choice.giveItem, choice.giveCount) : choice.giveCount;
            if (remaining > 0)
            {
                // 가방이 가득 차서 못 넣었으면 숨기거나 완료 처리하지 않는다
                Debug.LogWarning($"[ItemTalk] 인벤토리에 빈 칸이 없어 {choice.giveItem.itemName} 을(를) 넣지 못했습니다.", this);
                return;
            }

            ShowGetItem(choice.giveItem);
        }

        if (choice.markCompleted)
            _completed = true;

        choice.onSelected?.Invoke();

        if (choice.hideObject)
        {
            _hiddenByChoice = true;
            gameObject.SetActive(false);
        }
    }

    public static void ShowGetItem(ItemSO item)
    {
        if (item == null)
            return;

        ItemTalkSO_JCY data = ItemTalkSO_JCY.Default;
        string line = data != null
            ? data.FormatGetItem(item.itemName)
            : ItemTalkSO_JCY.FillItemName(ItemTalkSO_JCY.ItemNameToken + ItemTalkSO_JCY.ObjectJosaToken + " 얻었다.", item.itemName);

        // 획득 독백은 주인공이 말하는 것이므로 제목은 주인공 이름
        Request(TalkManager.PlayerName, line);

        // 같은 획득을 ItemChangeNotice_JCY 가 또 띄우지 않게 알려 둔다
        ItemChangeNotice_JCY.MarkGainHandled(item);
    }

    public static void ShowUseItem(ItemSO item)
    {
        if (item == null)
            return;

        ItemTalkSO_JCY data = ItemTalkSO_JCY.Default;
        string line = data != null
            ? data.FormatUseItem(item.itemName)
            : ItemTalkSO_JCY.FillItemName(ItemTalkSO_JCY.ItemNameToken + ItemTalkSO_JCY.ObjectJosaToken + " 소모했다.", item.itemName);

        Request(TalkManager.PlayerName, line);
    }

    // ───────── 띄우기 (공용) ─────────

    // 다른 대사창이 닫히길 기다리는 최대 시간(초). 넘으면 이 독백은 건너뛴다
    private const float MaxWaitOtherTalk = 3f;

    private static string _lastContent;

    // 이 클래스가 띄운 독백이 끝나기 전에 다음 독백이 덮어쓰지 않도록 한 번에 하나씩 (예: 성냥 소모 → 열쇠 획득)
    private const float MaxOwnTalkSeconds = 20f;
    private static bool _showing;
    private static float _showingSince;

    private static bool OwnTalkInProgress => _showing && Time.unscaledTime - _showingSince < MaxOwnTalkSeconds;

    // 오브젝트가 주운 뒤 꺼져도 되도록 코루틴은 TalkManager 에서 돌린다
    private static void Request(string title, string content,
        Action<int> onSelected = null, string[] choiceTexts = null)
    {
        TalkManager talkManager = TalkManager.Instance;
        if (talkManager == null || string.IsNullOrEmpty(content))
            return;

        // 같은 독백이 이미 떠 있거나 선택지를 고르는 중이면 E 를 다시 눌러도 또 띄우지 않는다
        if (talkManager.IsSelecting || (talkManager._isDisplay && _lastContent == content))
            return;

        talkManager.StartCoroutine(ShowRoutine(title, content, onSelected, choiceTexts));
    }

    private static IEnumerator ShowRoutine(string title, string content,
        Action<int> onSelected, string[] choiceTexts)
    {
        // 같은 프레임에 시작된 잠금 해제·퀘스트 대사가 먼저 자리를 잡도록 한 프레임 뒤에
        yield return null;

        // 그림 보기 창 / 선택지 창(게임 정지)이 닫힐 때까지
        yield return new WaitUntil(() => !ViewObject.IsOpen && Time.timeScale > 0f);

        // 앞서 이 클래스가 띄운 독백이 끝날 때까지 줄 선다
        while (OwnTalkInProgress)
            yield return null;
        _showing = true;
        _showingSince = Time.unscaledTime;

        try
        {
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
            if (choiceTexts != null && choiceTexts.Length > 0)
                TalkManager.Instance.ShowObjectInfo(title, content, onSelected, choiceTexts);
            else
                TalkManager.Instance.ShowObjectInfo(title, content);

            // 이 독백이 닫힐 때까지 다음 독백은 기다린다
            yield return null;
            while (TalkManager.Instance != null && TalkManager.Instance._isDisplay)
                yield return null;
        }
        finally
        {
            _showing = false;
        }
    }

    // ───────── 세이브 ─────────
    public string SaveId => saveId;
    public int RestoreOrder => SaveOrder_JCY.WorldObject;

    public string CaptureState()
    {
        return JsonUtility.ToJson(new ItemTalkSaveData_JCY
        {
            completed = _completed,
            hiddenByChoice = _hiddenByChoice
        });
    }

    public void RestoreState(string json)
    {
        ItemTalkSaveData_JCY data = JsonUtility.FromJson<ItemTalkSaveData_JCY>(json);
        _completed = data.completed;
        _hiddenByChoice = data.hiddenByChoice;

        // 선택지로 가져가서 숨긴 오브젝트는 불러와도 숨긴 채로
        if (_hiddenByChoice)
            gameObject.SetActive(false);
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
    public bool hiddenByChoice;
}

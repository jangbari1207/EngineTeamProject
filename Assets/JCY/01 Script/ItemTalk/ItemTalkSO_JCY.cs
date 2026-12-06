using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 아이템·오브젝트 상호작용 독백 모음. Key 하나에 내용 하나 (노션 "대사 및 텍스트" 표 그대로).
/// Resources/ItemTalk/ItemTalkData 에 두면 ItemTalk_JCY 와 아이템 획득 기본 문구가 자동으로 찾아 쓴다.
/// </summary>
[CreateAssetMenu(fileName = "ItemTalkData", menuName = "Talk/Item Talk Data")]
public class ItemTalkSO_JCY : ScriptableObject
{
    public const string ResourcesPath = "ItemTalk/ItemTalkData";

    /// <summary>아이템을 얻으면 기본으로 나오는 독백의 Key</summary>
    public const string GetItemKey = "Get_Item";

    /// <summary>아이템을 소모하면 기본으로 나오는 독백의 Key (데이터에 없으면 "{아이템명}{을/를} 소모했다.")</summary>
    public const string UseItemKey = "Use_Item";

    /// <summary>내용 안에서 아이템 이름으로 바뀌는 자리</summary>
    public const string ItemNameToken = "{아이템명}";

    /// <summary>내용 안에서 앞 글자 받침에 맞춰 "을" 또는 "를" 로 바뀌는 자리</summary>
    public const string ObjectJosaToken = "{을/를}";

    [Serializable]
    public class Entry
    {
        [Tooltip("코드와 오브젝트에서 찾는 이름 (겹치면 안 됨)")]
        public string key;

        [Tooltip("대사창 제목에 나오는 오브젝트 이름")]
        public string objectName;

        [Tooltip("어느 방에 있는지 (정리용)")]
        public string region;

        [Tooltip("상호작용하면 나오는 독백. 비어 있으면 아무것도 안 나온다")]
        [TextArea(2, 5)] public string content;

        [Tooltip("선택지가 있는 오브젝트의 질문과 선택지 (정리용, 선택지 창은 각 오브젝트 스크립트가 띄운다)")]
        [TextArea(1, 3)] public string choices;

        [Tooltip("자물쇠·열쇠처럼 풀고 나면 더 이상 나오면 안 되는 독백")]
        public bool hideWhenCompleted;
    }

    [SerializeField] private List<Entry> entries = new List<Entry>();

    private Dictionary<string, Entry> _lookup;

    public IReadOnlyList<Entry> Entries => entries;

    private static ItemTalkSO_JCY _default;
    private static bool _warnedMissing;

    /// <summary>Resources 에 둔 기본 데이터</summary>
    public static ItemTalkSO_JCY Default
    {
        get
        {
            if (_default == null)
            {
                _default = Resources.Load<ItemTalkSO_JCY>(ResourcesPath);
                if (_default == null && !_warnedMissing)
                {
                    _warnedMissing = true;
                    Debug.LogWarning($"[ItemTalk] Resources/{ResourcesPath} 에셋을 찾지 못했습니다.");
                }
            }
            return _default;
        }
    }

    public bool TryGet(string key, out Entry entry)
    {
        entry = null;
        if (string.IsNullOrWhiteSpace(key))
            return false;

        if (_lookup == null)
            BuildLookup();

        return _lookup.TryGetValue(key.Trim(), out entry);
    }

    /// <summary>Key 에 해당하는 내용. 없으면 null</summary>
    public string GetContent(string key)
    {
        return TryGet(key, out Entry entry) ? entry.content : null;
    }

    /// <summary>"Get_Item" 내용에 아이템 이름과 조사를 채워 넣은 문장</summary>
    public string FormatGetItem(string itemName)
    {
        string template = GetContent(GetItemKey);
        if (string.IsNullOrEmpty(template))
            template = ItemNameToken + ObjectJosaToken + " 얻었다.";

        return FillItemName(template, itemName);
    }

    /// <summary>"Use_Item" 내용에 아이템 이름과 조사를 채워 넣은 문장</summary>
    public string FormatUseItem(string itemName)
    {
        string template = GetContent(UseItemKey);
        if (string.IsNullOrEmpty(template))
            template = ItemNameToken + ObjectJosaToken + " 소모했다.";

        return FillItemName(template, itemName);
    }

    public static string FillItemName(string template, string itemName)
    {
        if (string.IsNullOrEmpty(template))
            return template;

        itemName = itemName ?? string.Empty;
        return template
            .Replace(ItemNameToken, itemName)
            .Replace(ObjectJosaToken, ObjectJosa(itemName));
    }

    /// <summary>마지막 글자에 받침이 있으면 "을", 없으면 "를". 한글이 아니면 "을(를)"</summary>
    public static string ObjectJosa(string word)
    {
        word = word?.TrimEnd();
        if (string.IsNullOrEmpty(word))
            return "을(를)";

        char last = word[word.Length - 1];
        if (last < '가' || last > '힣')
            return "을(를)";

        bool hasFinalConsonant = (last - '가') % 28 != 0;
        return hasFinalConsonant ? "을" : "를";
    }

    private void BuildLookup()
    {
        _lookup = new Dictionary<string, Entry>(StringComparer.Ordinal);
        foreach (Entry entry in entries)
        {
            if (entry == null || string.IsNullOrWhiteSpace(entry.key))
                continue;

            string key = entry.key.Trim();
            if (_lookup.ContainsKey(key))
            {
                Debug.LogWarning($"[ItemTalk] Key 가 겹칩니다: {key}", this);
                continue;
            }

            _lookup.Add(key, entry);
        }
    }

    private void OnEnable()
    {
        _lookup = null;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        _lookup = null;
    }
#endif
}

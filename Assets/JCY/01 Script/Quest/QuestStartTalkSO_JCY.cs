using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 퀘스트 단계가 시작될 때 보여 줄 대사 표. 단계(QuestStepData) 하나에 대사(TalkTextSO) 배열 하나.
/// Resources/QuestTalk/QuestStartTalkData 에 두면 자동으로 찾아 쓴다.
///  · 단계에 QuestIntroTalk_JCY 가 붙어 있으면(미술관·끊긴 복도 같은 숨김 단계) 그 컴포넌트가 이 표의 대사를 보여 준다
///  · 아니면 QuestStartTalkPlayer_JCY 가 단계가 시작되자마자 보여 준다
/// </summary>
[CreateAssetMenu(fileName = "QuestStartTalkData", menuName = "Quest/Quest Start Talk Data")]
public class QuestStartTalkSO_JCY : ScriptableObject
{
    public const string ResourcesPath = "QuestTalk/QuestStartTalkData";

    [Serializable]
    public class Entry
    {
        [Tooltip("목록에 보이는 이름 (단계를 넣으면 자동으로 채워진다)")]
        public string label;

        [Tooltip("이 단계가 시작되면")]
        public QuestStepData step;

        [Tooltip("순서대로 보여 줄 대사. 비워 두면 아무것도 안 나온다")]
        public TalkTextSO[] talks = Array.Empty<TalkTextSO>();
    }

    [Tooltip("대사와 대사 사이 기다리는 시간(초). Space 로 바로 넘길 수 있다")]
    [Min(0f)] public float delayBetweenTalks = 3f;

    [Tooltip("다른 대사창이 닫히길 기다리는 최대 시간(초)")]
    [Min(0f)] public float maxWaitOtherTalk = 5f;

    [SerializeField] private List<Entry> entries = new List<Entry>();

    public IReadOnlyList<Entry> Entries => entries;

    private static QuestStartTalkSO_JCY _default;
    private static bool _warnedMissing;

    /// <summary>Resources 에 둔 기본 데이터</summary>
    public static QuestStartTalkSO_JCY Default
    {
        get
        {
            if (_default == null)
            {
                _default = Resources.Load<QuestStartTalkSO_JCY>(ResourcesPath);
                if (_default == null && !_warnedMissing)
                {
                    _warnedMissing = true;
                    Debug.LogWarning($"[퀘스트 시작 대사] Resources/{ResourcesPath} 에셋을 찾지 못했습니다.");
                }
            }
            return _default;
        }
    }

    /// <summary>step 의 시작 대사 (null 칸은 뺀다). 표에 없거나 비어 있으면 false</summary>
    public bool TryGetTalks(QuestStepData step, out List<TalkTextSO> talks)
    {
        talks = null;
        if (step == null)
            return false;

        foreach (Entry entry in entries)
        {
            if (entry == null || entry.step != step || entry.talks == null)
                continue;

            foreach (TalkTextSO talk in entry.talks)
            {
                if (talk == null)
                    continue;
                talks ??= new List<TalkTextSO>();
                talks.Add(talk);
            }
        }

        return talks != null;
    }

    /// <summary>표에 step 의 시작 대사가 있으면 true</summary>
    public bool HasTalks(QuestStepData step) => TryGetTalks(step, out _);

#if UNITY_EDITOR
    private const string SecondFloorStepFolder = "Assets/JCY/03 SO/QuestData_2floor_Flow";

    private void OnValidate()
    {
        foreach (Entry entry in entries)
        {
            if (entry != null && entry.step != null)
                entry.label = entry.step.name;
        }
    }

    // Inspector 오른쪽 위 ⋮ 메뉴 → 2층 단계 전부 넣기
    [ContextMenu("2층 단계 전부 넣기 (없는 단계만 추가)")]
    private void AddSecondFloorSteps()
    {
        UnityEditor.Undo.RecordObject(this, "2층 단계 전부 넣기");

        string[] guids = UnityEditor.AssetDatabase.FindAssets("t:QuestStepData", new[] { SecondFloorStepFolder });
        List<string> paths = new List<string>();
        foreach (string guid in guids)
            paths.Add(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
        paths.Sort((a, b) => string.CompareOrdinal(System.IO.Path.GetFileName(a), System.IO.Path.GetFileName(b)));

        int added = 0;
        foreach (string path in paths)
        {
            QuestStepData step = UnityEditor.AssetDatabase.LoadAssetAtPath<QuestStepData>(path);
            if (step == null || entries.Exists(e => e != null && e.step == step))
                continue;

            entries.Add(new Entry { label = step.name, step = step });
            added++;
        }

        UnityEditor.EditorUtility.SetDirty(this);
        Debug.Log($"[퀘스트 시작 대사] 2층 단계 {added}개를 추가했습니다.", this);
    }
#endif
}

using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools > JCY > 2층 격리 복도 연결
// 열린 2층 씬(Second_Floor_tileArt_JCY)에 "미술관 → 격리 복도" 구간을 연결한다. 여러 번 눌러도 안전하다.
//  1) QuestManager 단계: Quest_03(격리 복도로 나가보자) 뒤에 Quest_03_1(사다리를 놓아 건너가자)을 끼워 넣는다
//  2) 판자 + 사다리 + 성냥을 모두 챙기면 Quest_02 가 끝나도록 PlayerInterecttion 에 성냥을 연결한다
//  3) Quest_02 동안 미술관 문(Art_Door*)은 임시 잠금 → "아직 더 챙길 게 남아있는 것 같아." 독백
//  4) 격리 복도 끊긴 길 근처에 도착하면 독백("뛰어 넘어가기엔 거리가 너무 멀어..") 후 Quest_03 완료,
//     사다리를 놓아 끊긴 길이 사라지면 Quest_03_1 완료
//  5) 사다리를 놓은 뒤에도 사다리 폭만큼만 지나갈 수 있게, 사다리 위아래에 막는 콜라이더를 만든다
//  6) 아이템 독백(ItemTalk_JCY)을 판자 / 사다리 / 성냥 / 페놀프탈레인 / 약품 벽 / 빈 기록지에 붙인다
public static class SecondFloorIsolationSetup_JCY
{
    private const string StepFolder = "Assets/JCY/01 Script/Quest/QuestData_2floor";
    private const string TalkFolder = "Assets/JCY/03 SO/TalkText/2Floor";
    private const string FlowName = "Q2_IsolationFlow";
    private const string BlockerName = "ChasmBlocker";

    // 사다리를 지나는 폭(캐릭터 콜라이더 높이 1 보다 조금 넉넉하게). 사다리 그림 중심 기준 위아래 절반씩
    private const float WalkHalfHeight = 0.6f;

    private static readonly StringBuilder Report = new StringBuilder();
    private static int _warnings;

    [MenuItem("Tools/JCY/2층 격리 복도 연결")]
    private static void Setup()
    {
        Report.Clear();
        _warnings = 0;

        QuestManager manager = Object.FindFirstObjectByType<QuestManager>(FindObjectsInactive.Include);
        if (manager == null)
        {
            EditorUtility.DisplayDialog("2층 격리 복도 연결", "열린 씬에 QuestManager 가 없습니다.", "확인");
            return;
        }

        QuestStepData q02 = LoadStep("Quest_02");
        QuestStepData q03 = LoadStep("Quest_03");
        QuestStepData q031 = LoadStep("Quest_03_1");
        if (q02 == null || q03 == null || q031 == null)
        {
            EditorUtility.DisplayDialog("2층 격리 복도 연결", $"{StepFolder} 에서 Quest_02 / Quest_03 / Quest_03_1 을 찾지 못했습니다.", "확인");
            return;
        }

        SetupQuestSteps(manager, q03, q031);
        SetupMatchRequirement(q02);
        SetupGalleryLock(q02);

        CutRoadForLadder cutRoad = Object.FindFirstObjectByType<CutRoadForLadder>(FindObjectsInactive.Include);
        if (cutRoad != null)
        {
            SetupArrival(cutRoad, q03, q031);
            SetupLadderWalkway(cutRoad);
        }
        else Warn("CutRoadForLadder(끊긴 복도)가 없어 도착 독백과 사다리 길을 연결하지 못했습니다.");

        SetupItemTalks();

        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        string title = _warnings == 0 ? "[2층 격리 복도] 연결 완료" : $"[2층 격리 복도] 연결 완료 (경고 {_warnings}개)";
        Debug.Log($"{title}\n{Report}씬을 저장해 주세요.");
    }

    // ───────── 1) 퀘스트 단계 ─────────

    private static void SetupQuestSteps(QuestManager manager, QuestStepData q03, QuestStepData q031)
    {
        if (manager.steps == null)
            manager.steps = new List<QuestStepData>();

        if (manager.steps.Contains(q031))
        {
            Log("Quest_03_1 은 이미 단계 목록에 있음");
            return;
        }

        int index = manager.steps.IndexOf(q03);
        if (index < 0)
        {
            Warn("QuestManager 단계 목록에 Quest_03 이 없어 Quest_03_1 을 넣지 못했습니다.");
            return;
        }

        Undo.RecordObject(manager, "2층 격리 복도 연결");
        manager.steps.Insert(index + 1, q031);
        EditorUtility.SetDirty(manager);
        Log($"단계 목록 {index + 1}번 자리에 Quest_03_1 추가");
    }

    // ───────── 2) 판자 + 사다리 + 성냥 ─────────

    private static void SetupMatchRequirement(QuestStepData q02)
    {
        PlayerInterecttion_JCY player = Object.FindFirstObjectByType<PlayerInterecttion_JCY>(FindObjectsInactive.Include);
        ItemSO match = LoadItem("Match");
        if (player == null || match == null)
        {
            Warn("PlayerInterecttion_JCY 또는 성냥(Match) 아이템을 찾지 못해 성냥 조건을 연결하지 못했습니다.");
            return;
        }

        SerializedObject so = new SerializedObject(player);
        so.FindProperty("matchItem").objectReferenceValue = match;
        // 판자·사다리 신호가 Quest_02 에서 오도록 (이미 그렇게 연결돼 있으면 그대로)
        SerializedProperty quest = so.FindProperty("panjaAndLadderQuest");
        if (quest.objectReferenceValue == null)
            quest.objectReferenceValue = q02;
        so.ApplyModifiedProperties();
        Log("판자 + 사다리 + 성냥을 모두 가지면 Quest_02 완료");
    }

    // ───────── 3) 미술관 문 임시 잠금 ─────────

    private static void SetupGalleryLock(QuestStepData q02)
    {
        TalkTextSO talk = AssetDatabase.LoadAssetAtPath<TalkTextSO>($"{TalkFolder}/Talk_2F_GalleryNotYet.asset");
        if (talk == null)
            Warn("독백 에셋 Talk_2F_GalleryNotYet 이 없습니다.");

        int count = 0;
        foreach (Door_JCY door in Object.FindObjectsByType<Door_JCY>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!door.gameObject.name.StartsWith("Art_Door"))
                continue;

            SerializedObject so = new SerializedObject(door);
            SerializedProperty list = so.FindProperty("tempLockQuests");
            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = q02;
            so.FindProperty("tempLockTalkText").objectReferenceValue = talk;
            so.ApplyModifiedProperties();
            count++;
        }

        if (count == 0) Warn("이름이 Art_Door 로 시작하는 문을 찾지 못했습니다.");
        else Log($"미술관 문 {count}개: Quest_02 동안 임시 잠금 + 독백");
    }

    // ───────── 4) 격리 복도 도착 독백 / 단계 완료 ─────────

    private static void SetupArrival(CutRoadForLadder cutRoad, QuestStepData q03, QuestStepData q031)
    {
        GameObject old = GameObject.Find(FlowName);
        if (old != null)
            Undo.DestroyObjectImmediate(old);

        GameObject go = new GameObject(FlowName);
        Undo.RegisterCreatedObjectUndo(go, "2층 격리 복도 연결");
        go.transform.position = cutRoad.transform.position;

        // 끊긴 복도 왼쪽에 도착해도 닿도록 넉넉하게
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(10f, 10f);

        QuestIntroTalk_JCY intro = go.AddComponent<QuestIntroTalk_JCY>();
        SerializedObject introSo = new SerializedObject(intro);
        introSo.FindProperty("introStep").objectReferenceValue = q03;
        introSo.FindProperty("startMode").enumValueIndex = (int)QuestIntroTalk_JCY.StartMode.TriggerEnter;
        TalkTextSO[] lines =
        {
            AssetDatabase.LoadAssetAtPath<TalkTextSO>($"{TalkFolder}/Talk_2F_IsolationArrive_1.asset"),
            AssetDatabase.LoadAssetAtPath<TalkTextSO>($"{TalkFolder}/Talk_2F_IsolationArrive_2.asset"),
        };
        SerializedProperty arr = introSo.FindProperty("lines");
        arr.arraySize = lines.Length;
        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i] == null) Warn($"독백 에셋 Talk_2F_IsolationArrive_{i + 1} 이 없습니다.");
            arr.GetArrayElementAtIndex(i).objectReferenceValue = lines[i];
        }
        introSo.ApplyModifiedPropertiesWithoutUndo();

        QuestStepCompleter_JCY completer = go.AddComponent<QuestStepCompleter_JCY>();
        SerializedObject compSo = new SerializedObject(completer);
        compSo.FindProperty("step").objectReferenceValue = q031;
        compSo.FindProperty("condition").enumValueIndex = (int)QuestStepCompleter_JCY.Condition.TargetInactive;
        compSo.FindProperty("target").objectReferenceValue = cutRoad.gameObject;
        compSo.ApplyModifiedPropertiesWithoutUndo();

        Log($"{FlowName}: 도착하면 독백 후 Quest_03 완료, 사다리를 놓으면 Quest_03_1 완료");
    }

    // ───────── 5) 사다리 폭만큼만 지나가기 ─────────

    // 끊긴 길 오브젝트는 사다리를 놓으면 통째로 꺼져서(자식 콜라이더 포함) 구덩이 전체가 걸어 다닐 수 있게 된다.
    // 그래서 꺼지지 않는 별도 오브젝트에, 사다리 위·아래 구덩이를 막는 콜라이더를 둔다.
    // 구덩이 범위(씬 값): 끊긴 길 위치 기준 x +0.7 ~ +5.7, y -2.7 ~ +2.4 / 사다리 그림 중심은 끊긴 길 위치
    private static void SetupLadderWalkway(CutRoadForLadder cutRoad)
    {
        GameObject old = GameObject.Find(BlockerName);
        if (old != null)
            Undo.DestroyObjectImmediate(old);

        GameObject go = new GameObject(BlockerName);
        Undo.RegisterCreatedObjectUndo(go, "2층 격리 복도 연결");
        go.transform.position = cutRoad.transform.position;

        const float left = 0.7f;
        const float width = 5.0f;

        AddBlocker(go, new Vector2(left + width / 2f, (WalkHalfHeight + 2.4f) / 2f), new Vector2(width, 2.4f - WalkHalfHeight));
        AddBlocker(go, new Vector2(left + width / 2f, -(WalkHalfHeight + 2.7f) / 2f), new Vector2(width, 2.7f - WalkHalfHeight));

        Log($"{BlockerName}: 사다리 위아래 구덩이를 막음 (지나가는 폭 {WalkHalfHeight * 2f}) — 위치·크기는 씬에서 조절");
    }

    private static void AddBlocker(GameObject go, Vector2 offset, Vector2 size)
    {
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.offset = offset;
        box.size = size;
    }

    // ───────── 6) 아이템 독백 ─────────

    private static void SetupItemTalks()
    {
        int done = 0;

        foreach (Item item in Object.FindObjectsByType<Item>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            ItemSO data = new SerializedObject(item).FindProperty("itemData").objectReferenceValue as ItemSO;
            if (data == null) continue;

            string key = null;
            switch (data.name)
            {
                case "Panja": key = "2_ArtStorage_Plank"; break;
                case "Ladder": if (item.gameObject.name == "Ladder") key = "2_ArtStorage_Ladder"; break;
                case "Match": key = "2_IsolationCorridor_Match"; break;
                case "Phenolphthalein": key = "2_MedicineStorage_Phenolphthalein"; break;
            }

            if (key != null && AttachTalk(item.gameObject, key)) done++;
        }

        PhenolphthaleinWall_JCY wall = Object.FindFirstObjectByType<PhenolphthaleinWall_JCY>(FindObjectsInactive.Include);
        if (wall != null) { if (AttachTalk(wall.gameObject, "2_IntensiveCare_Wall")) done++; }
        else Warn("PhenolphthaleinWall_JCY(약품 벽)가 없어 2_IntensiveCare_Wall 을 붙이지 못했습니다.");

        DoorUnlockInteraction_JCY record = Object.FindFirstObjectByType<DoorUnlockInteraction_JCY>(FindObjectsInactive.Include);
        if (record != null) { if (AttachTalk(record.gameObject, "2_Archive_BlankRecord")) done++; }
        else Warn("DoorUnlockInteraction_JCY(빈 기록지)가 없어 2_Archive_BlankRecord 를 붙이지 못했습니다.");

        Log($"아이템 독백 {done}곳 연결 (자체 선택창이 있는 앰플·목함·열쇠 탁자·3층 사다리 등은 건드리지 않음)");
    }

    private static bool AttachTalk(GameObject go, string key)
    {
        ItemTalk_JCY talk = go.GetComponent<ItemTalk_JCY>();
        if (talk == null)
            talk = Undo.AddComponent<ItemTalk_JCY>(go);

        SerializedObject so = new SerializedObject(talk);
        so.FindProperty("talkKey").stringValue = key;
        so.ApplyModifiedProperties();

        if (!talk.HasLine(true))
        {
            Warn($"{go.name}: '{key}' Key 가 ItemTalkData 에 없거나 내용이 비어 있습니다.");
            return false;
        }

        Log($"{go.name} ← {key}");
        return true;
    }

    // ───────── 도우미 ─────────

    private static QuestStepData LoadStep(string name)
    {
        return AssetDatabase.LoadAssetAtPath<QuestStepData>($"{StepFolder}/{name}.asset");
    }

    private static ItemSO LoadItem(string name)
    {
        return AssetDatabase.FindAssets($"{name} t:ItemSO")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<ItemSO>)
            .FirstOrDefault(item => item != null && item.name == name);
    }

    private static void Log(string line) => Report.AppendLine("· " + line);

    private static void Warn(string line)
    {
        _warnings++;
        Report.AppendLine("⚠ " + line);
        Debug.LogWarning("[2층 격리 복도] " + line);
    }
}

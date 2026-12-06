using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools > JCY > 2층 퀘스트 씬 연결
// 열린 2층 씬(Second_Floor_tileArt_JCY)에 QuestData_2floor_Flow 단계들을 실제로 연결한다.
//  1) QuestManager.steps 를 단계 에셋으로 채운다
//  2) "Quest2F_Flow" 오브젝트 아래에 독백 트리거 / 완료 조건 오브젝트를 만든다 (다시 누르면 지우고 새로 만든다)
//  3) 퀘스트 창 숨김 패널, 문고리 퍼즐의 문을 연결한다
// 씬에서 찾지 못한 대상은 Console 에 경고로 알려 준다.
public static class SecondFloorQuestSceneSetup_JCY
{
    private const string StepFolder = "Assets/JCY/03 SO/QuestData_2floor_Flow";
    private const string TalkFolder = "Assets/JCY/03 SO/TalkText/2Floor";
    private const string RootName = "Quest2F_Flow";

    private static readonly StringBuilder Report = new StringBuilder();
    private static int _warnings;

    [MenuItem("Tools/JCY/2층 퀘스트 씬 연결")]
    private static void Setup()
    {
        Report.Clear();
        _warnings = 0;

        QuestManager manager = Object.FindFirstObjectByType<QuestManager>(FindObjectsInactive.Include);
        if (manager == null)
        {
            EditorUtility.DisplayDialog("2층 퀘스트 씬 연결", "열린 씬에 QuestManager 가 없습니다.", "확인");
            return;
        }

        Dictionary<string, QuestStepData> steps = LoadSteps(out List<QuestStepData> ordered);
        if (ordered.Count == 0)
        {
            EditorUtility.DisplayDialog("2층 퀘스트 씬 연결", $"{StepFolder} 에 단계 에셋이 없습니다.", "확인");
            return;
        }

        // 1) QuestManager 단계 목록
        Undo.RecordObject(manager, "2층 퀘스트 씬 연결");
        manager.steps = ordered;
        manager.currentStep = 0;
        EditorUtility.SetDirty(manager);
        Log($"QuestManager 단계 {ordered.Count}개 적용");

        // 2) 연결 오브젝트 새로 만들기
        GameObject old = GameObject.Find(RootName);
        if (old != null)
            Undo.DestroyObjectImmediate(old);

        GameObject root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "2층 퀘스트 씬 연결");
        SceneManager_MoveToActive(root);

        // Q2_00 미술관: 2층 시작 위치가 미술관이라 시작하자마자 독백
        AddIntro(root, "00_ArtIntro", Step(steps, "Q2_00"), QuestIntroTalk_JCY.StartMode.OnStepActive,
            Talks("Talk_2F_ArtIntro_1", "Talk_2F_ArtIntro_2"));

        // Q2_03 / Q2_04 끊긴 복도
        CutRoadForLadder cutRoad = Find<CutRoadForLadder>();
        if (cutRoad != null)
        {
            AddIntro(root, "03_BridgeIntro", Step(steps, "Q2_03"), QuestIntroTalk_JCY.StartMode.TriggerEnter,
                Talks("Talk_2F_BridgeIntro_1", "Talk_2F_BridgeIntro_2"),
                cutRoad.transform.position, new Vector2(10f, 10f));

            AddCompleter(root, "04_CrossBridge", Step(steps, "Q2_04"), QuestStepCompleter_JCY.Condition.TargetInactive,
                target: cutRoad.gameObject);
        }
        else Warn("CutRoadForLadder(끊긴 복도) 가 없어 Q2_03, Q2_04 를 연결하지 못했습니다.");

        // Q2_05 앰플 발견
        Ample ample = Find<Ample>();
        if (ample != null)
            AddIntro(root, "05_AmpouleIntro", Step(steps, "Q2_05"), QuestIntroTalk_JCY.StartMode.TriggerEnter,
                Talks("Talk_2F_AmpouleIntro_1", "Talk_2F_AmpouleIntro_2"),
                ample.transform.position, new Vector2(7f, 7f));
        else Warn("Ample 이 없어 Q2_05 를 연결하지 못했습니다.");

        // Q2_07 이상한 벽 (페놀프탈레인): 벽에 뿌린 뒤 눈 변형으로 글자까지 확인해야 완료 (Wait For Text Reveal 기본 켜짐)
        PhenolphthaleinWall_JCY wall = Find<PhenolphthaleinWall_JCY>();
        if (wall != null)
            AddCompleter(root, "07_StrangeWall", Step(steps, "Q2_07"), QuestStepCompleter_JCY.Condition.WallApplied,
                wall: wall);
        else Warn("PhenolphthaleinWall_JCY 가 없어 Q2_07 을 연결하지 못했습니다.");

        // Q2_08 관리실 비밀번호 문
        Door_JCY passwordDoor = FindDoor(so => so.FindProperty("_isPassword").boolValue);
        if (passwordDoor != null)
            AddCompleter(root, "08_ControlRoomDoor", Step(steps, "Q2_08"), QuestStepCompleter_JCY.Condition.DoorUnlocked,
                door: passwordDoor);
        else Warn("비밀번호 문(_isPassword)이 없어 Q2_08 을 연결하지 못했습니다.");

        // Q2_09 / Q2_10 기록 보관소: 빈 기록지가 숨겨진 문을 연다
        DoorUnlockInteraction_JCY record = Find<DoorUnlockInteraction_JCY>();
        if (record != null)
        {
            Vector2 center = record.transform.position;
            Vector2 size = new Vector2(10f, 8f);
            if (TryGetRoomBounds(center, out Bounds room))
            {
                center = room.center;
                size = room.size;
            }

            AddCompleter(root, "09_EnterArchive", Step(steps, "Q2_09"), QuestStepCompleter_JCY.Condition.PlayerEnter,
                zoneCenter: center, zoneSize: size);

            Door_JCY hiddenDoor = new SerializedObject(record).FindProperty("targetDoor").objectReferenceValue as Door_JCY;
            if (hiddenDoor != null)
                AddCompleter(root, "10_ReadRecord", Step(steps, "Q2_10"), QuestStepCompleter_JCY.Condition.DoorUnlocked,
                    door: hiddenDoor);
            else Warn("빈 기록지(DoorUnlockInteraction_JCY)의 targetDoor 가 비어 있어 Q2_10 을 연결하지 못했습니다.");
        }
        else Warn("빈 기록지(DoorUnlockInteraction_JCY)가 없어 Q2_09, Q2_10 을 연결하지 못했습니다.");

        // Q2_12 펜던트 / Q2_13 숙소 열쇠: 단계 에셋의 requiredItem 으로 자동 완료
        PendantBox pendantBox = Find<PendantBox>();
        ItemSO quartersKey = pendantBox != null
            ? new SerializedObject(pendantBox).FindProperty("rewardKey").objectReferenceValue as ItemSO
            : null;
        QuestStepData q13 = Step(steps, "Q2_13");
        if (quartersKey != null && q13 != null && q13.requiredItem != quartersKey)
        {
            Undo.RecordObject(q13, "2층 퀘스트 씬 연결");
            q13.requiredItem = quartersKey;
            EditorUtility.SetDirty(q13);
            Log($"Q2_13 완료 아이템을 목함 보상({quartersKey.name})으로 맞춤");
        }

        // Q2_14 / Q2_15 숙소로 도주: 숙소 열쇠를 얻자마자 독백, 숙소 문을 열면 완료
        AddIntro(root, "14_ChaseIntro", Step(steps, "Q2_14"), QuestIntroTalk_JCY.StartMode.OnStepActive,
            Talks("Talk_2F_ChaseIntro_1", "Talk_2F_ChaseIntro_2"));

        Door_JCY quartersDoor = quartersKey != null
            ? FindDoor(so => so.FindProperty("_keyItem").objectReferenceValue == quartersKey)
            : null;
        if (quartersDoor != null)
            AddCompleter(root, "15_Escape", Step(steps, "Q2_15"), QuestStepCompleter_JCY.Condition.DoorUnlocked,
                door: quartersDoor);
        else Warn("숙소 열쇠를 쓰는 문이 없어 Q2_15 를 연결하지 못했습니다.");

        // Q2_17 호실 문손잡이 퍼즐
        DoorKnob knob = Find<DoorKnob>();
        Door_JCY knobDoor = knob != null
            ? new SerializedObject(knob).FindProperty("door").objectReferenceValue as Door_JCY
            : null;
        if (knobDoor != null)
        {
            AddCompleter(root, "17_RoomDoor", Step(steps, "Q2_17"), QuestStepCompleter_JCY.Condition.DoorUnlocked,
                door: knobDoor);

            DoorKnobTurn_JCY knobTurn = Find<DoorKnobTurn_JCY>();
            if (knobTurn != null)
                SetRefs(knobTurn, ("_doorKnob", knob), ("_door", knobDoor));
        }
        else Warn("DoorKnob(문손잡이 퍼즐)이나 그 문이 없어 Q2_17 을 연결하지 못했습니다.");

        // Q2_18 / Q2_19 비밀 통로 입구와 끝
        SecretPassageAmbush secret = Find<SecretPassageAmbush>();
        if (secret != null && secret.TryGetComponent(out BoxCollider2D secretBox))
            AddCompleter(root, "18_FindPassage", Step(steps, "Q2_18"), QuestStepCompleter_JCY.Condition.PlayerEnter,
                zoneCenter: BoxCenter(secretBox), zoneSize: BoxSize(secretBox));
        else Warn("SecretPassageAmbush(비밀 통로 입구)가 없어 Q2_18 을 연결하지 못했습니다.");

        SecretPassageAmbushEnd secretEnd = Find<SecretPassageAmbushEnd>();
        if (secretEnd != null && secretEnd.TryGetComponent(out BoxCollider2D endBox))
            AddCompleter(root, "19_PassageEnd", Step(steps, "Q2_19"), QuestStepCompleter_JCY.Condition.PlayerEnter,
                zoneCenter: BoxCenter(endBox), zoneSize: BoxSize(endBox));
        else Warn("SecretPassageAmbushEnd(비밀 통로 끝)가 없어 Q2_19 를 연결하지 못했습니다.");

        // Q2_20 통로 끝 독백 → Q2_21 사다리로 3층 (LadderFor3F 가 씬을 넘긴다)
        AddIntro(root, "20_CollapseIntro", Step(steps, "Q2_20"), QuestIntroTalk_JCY.StartMode.OnStepActive,
            Talks("Talk_2F_CollapseIntro_1", "Talk_2F_CollapseIntro_2"));

        // 3) 퀘스트 창: 숨김 단계에서 배경 패널 끄기
        QuestTestUI questUI = Find<QuestTestUI>();
        if (questUI != null)
        {
            Transform panel = questUI.transform.Find("Image");
            if (panel != null)
                SetRefs(questUI, ("hideWhenEmpty", panel.gameObject));
            else Warn("QuestCanvas 아래에 배경 Image 가 없어 숨김 패널을 연결하지 않았습니다.");
        }

        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;

        string title = _warnings == 0 ? "[2층 퀘스트] 씬 연결 완료" : $"[2층 퀘스트] 씬 연결 완료 (경고 {_warnings}개)";
        Debug.Log($"{title}\n{Report}", root);
    }

    // ───────── 만들기 ─────────

    private static void AddIntro(GameObject root, string name, QuestStepData step,
        QuestIntroTalk_JCY.StartMode mode, TalkTextSO[] lines,
        Vector2? center = null, Vector2? size = null)
    {
        if (step == null) return;

        GameObject go = NewChild(root, name, center, size);
        QuestIntroTalk_JCY intro = go.AddComponent<QuestIntroTalk_JCY>();
        SerializedObject so = new SerializedObject(intro);
        so.FindProperty("introStep").objectReferenceValue = step;
        so.FindProperty("startMode").enumValueIndex = (int)mode;
        SerializedProperty arr = so.FindProperty("lines");
        arr.arraySize = lines.Length;
        for (int i = 0; i < lines.Length; i++)
            arr.GetArrayElementAtIndex(i).objectReferenceValue = lines[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        Log($"{name}: {step.name} 독백 ({mode})");
    }

    private static void AddCompleter(GameObject root, string name, QuestStepData step,
        QuestStepCompleter_JCY.Condition condition,
        GameObject target = null, Door_JCY door = null, PhenolphthaleinWall_JCY wall = null,
        Vector2? zoneCenter = null, Vector2? zoneSize = null)
    {
        if (step == null) return;

        GameObject go = NewChild(root, name, zoneCenter, zoneSize);
        QuestStepCompleter_JCY completer = go.AddComponent<QuestStepCompleter_JCY>();
        SerializedObject so = new SerializedObject(completer);
        so.FindProperty("step").objectReferenceValue = step;
        so.FindProperty("condition").enumValueIndex = (int)condition;
        so.FindProperty("target").objectReferenceValue = target;
        so.FindProperty("door").objectReferenceValue = door;
        so.FindProperty("wall").objectReferenceValue = wall;
        so.ApplyModifiedPropertiesWithoutUndo();

        string what = target != null ? target.name : door != null ? door.name : wall != null ? wall.name : "트리거 구역";
        Log($"{name}: {step.name} 완료 조건 {condition} ({what})");
    }

    // 구역이 있으면 그 자리에 트리거 콜라이더를 단 오브젝트, 없으면 빈 오브젝트
    private static GameObject NewChild(GameObject root, string name, Vector2? center, Vector2? size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(root.transform, false);

        if (center.HasValue)
        {
            go.transform.position = center.Value;
            BoxCollider2D box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = size ?? new Vector2(6f, 6f);
        }

        return go;
    }

    private static void SetRefs(Object target, params (string prop, Object value)[] refs)
    {
        SerializedObject so = new SerializedObject(target);
        foreach ((string prop, Object value) in refs)
        {
            SerializedProperty p = so.FindProperty(prop);
            if (p != null) p.objectReferenceValue = value;
        }
        so.ApplyModifiedProperties();
        Log($"{target.name} ({target.GetType().Name}) 연결: {string.Join(", ", refs.Select(r => r.prop))}");
    }

    // ───────── 찾기 ─────────

    private static Dictionary<string, QuestStepData> LoadSteps(out List<QuestStepData> ordered)
    {
        ordered = AssetDatabase.FindAssets("t:QuestStepData", new[] { StepFolder })
            .Select(guid => AssetDatabase.GUIDToAssetPath(guid))
            .OrderBy(path => System.IO.Path.GetFileName(path), System.StringComparer.Ordinal)
            .Select(path => AssetDatabase.LoadAssetAtPath<QuestStepData>(path))
            .Where(step => step != null)
            .ToList();

        var byPrefix = new Dictionary<string, QuestStepData>();
        foreach (QuestStepData step in ordered)
            if (step.name.Length >= 5)
                byPrefix[step.name.Substring(0, 5)] = step;   // "Q2_07"
        return byPrefix;
    }

    private static QuestStepData Step(Dictionary<string, QuestStepData> steps, string prefix)
    {
        if (steps.TryGetValue(prefix, out QuestStepData step))
            return step;
        Warn($"{prefix} 단계 에셋이 없습니다.");
        return null;
    }

    private static TalkTextSO[] Talks(params string[] names)
    {
        var list = new List<TalkTextSO>();
        foreach (string n in names)
        {
            TalkTextSO talk = AssetDatabase.LoadAssetAtPath<TalkTextSO>($"{TalkFolder}/{n}.asset");
            if (talk != null) list.Add(talk);
            else Warn($"독백 에셋 {n} 이 없습니다.");
        }
        return list.ToArray();
    }

    private static T Find<T>() where T : Object
    {
        return Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
    }

    private static Door_JCY FindDoor(System.Func<SerializedObject, bool> match)
    {
        foreach (Door_JCY door in Object.FindObjectsByType<Door_JCY>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (match(new SerializedObject(door)))
                return door;
        return null;
    }

    // 점을 품은 방 카메라 구역(BoxCollider2D)의 범위
    private static bool TryGetRoomBounds(Vector2 point, out Bounds bounds)
    {
        bounds = default;
        float best = float.MaxValue;
        foreach (RoomCameraZone zone in Object.FindObjectsByType<RoomCameraZone>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!zone.TryGetComponent(out BoxCollider2D box)) continue;
            Bounds b = new Bounds(BoxCenter(box), BoxSize(box));
            b.extents = new Vector3(b.extents.x, b.extents.y, 1000f);
            float area = b.size.x * b.size.y;
            if (b.Contains(new Vector3(point.x, point.y, b.center.z)) && area < best)
            {
                best = area;
                bounds = new Bounds(b.center, new Vector3(b.size.x, b.size.y, 0f));
            }
        }
        return best < float.MaxValue;
    }

    private static Vector2 BoxCenter(BoxCollider2D box) => box.transform.TransformPoint(box.offset);

    private static Vector2 BoxSize(BoxCollider2D box)
    {
        Vector3 s = box.transform.lossyScale;
        return new Vector2(Mathf.Abs(box.size.x * s.x), Mathf.Abs(box.size.y * s.y));
    }

    private static void SceneManager_MoveToActive(GameObject go)
    {
        UnityEngine.SceneManagement.Scene active = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (go.scene != active)
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, active);
    }

    private static void Log(string line) => Report.AppendLine("· " + line);

    private static void Warn(string line)
    {
        _warnings++;
        Report.AppendLine("⚠ " + line);
        Debug.LogWarning("[2층 퀘스트] " + line);
    }
}

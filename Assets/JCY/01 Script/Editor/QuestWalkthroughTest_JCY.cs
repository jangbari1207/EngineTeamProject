using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class QuestWalkthroughTest_JCY
{
    private const float StepTimeout = 12f;
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    [MenuItem("Tools/JCY/2층 퀘스트 점검 (정적)")]
    private static void StaticCheck()
    {
        QuestManager manager = UnityEngine.Object.FindFirstObjectByType<QuestManager>(FindObjectsInactive.Include);
        if (manager == null)
        {
            Debug.LogWarning("[퀘스트 점검] 열린 씬에 QuestManager 가 없습니다.");
            return;
        }

        var sb = new StringBuilder();
        int problems = 0;
        sb.AppendLine($"씬 {manager.gameObject.scene.name} / 단계 {manager.steps.Count}개");

        QuestStepCompleter_JCY[] completers = UnityEngine.Object.FindObjectsByType<QuestStepCompleter_JCY>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        QuestIntroTalk_JCY[] intros = UnityEngine.Object.FindObjectsByType<QuestIntroTalk_JCY>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var targetIds = new HashSet<string>();
        foreach (QuestTarget t in UnityEngine.Object.FindObjectsByType<QuestTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            targetIds.Add(t.id);

        for (int i = 0; i < manager.steps.Count; i++)
        {
            QuestStepData step = manager.steps[i];
            if (step == null)
            {
                sb.AppendLine($"✗ [{i}] 단계 에셋이 비어 있음(삭제된 에셋 참조)");
                problems++;
                continue;
            }

            var owners = new List<string>();
            if (step.requiredItem != null) owners.Add($"아이템 {step.requiredItem.name}");
            if (FindGatherOwner(step) != null) owners.Add("판자·사다리·성냥 모으기(PlayerInterecttion)");
            foreach (QuestStepCompleter_JCY c in completers)
                if (GetField<QuestStepData>(c, "step") == step)
                    owners.Add($"{c.name}({GetField<object>(c, "condition")}){CompleterProblem(c)}");
            foreach (QuestIntroTalk_JCY intro in intros)
                if (intro.IntroStep == step)
                    owners.Add($"독백 {intro.name}");

            bool lastLadder = step.name.Contains("Ladder3F");
            string status = owners.Count > 0 ? "✓" : (lastLadder ? "△" : "✗");
            if (owners.Count == 0 && !lastLadder) problems++;
            if (owners.Exists(o => o.Contains("!!"))) problems++;

            sb.AppendLine($"{status} [{i}] {step.name}: " + (owners.Count > 0 ? string.Join(" + ", owners) : lastLadder ? "LadderFor3F 가 씬을 넘기는지 직접 확인" : "완료시키는 곳이 없음"));

            foreach (string id in step.turnOnIds ?? Array.Empty<string>())
                if (!targetIds.Contains(id)) { sb.AppendLine($"   ✗ turnOn id '{id}' 인 QuestTarget 이 씬에 없음"); problems++; }
            foreach (string id in step.turnOffIds ?? Array.Empty<string>())
                if (!targetIds.Contains(id)) { sb.AppendLine($"   ✗ turnOff id '{id}' 인 QuestTarget 이 씬에 없음"); problems++; }
        }

        foreach (QuestStepCompleter_JCY c in completers)
        {
            QuestStepData s = GetField<QuestStepData>(c, "step");
            if (s == null || !manager.steps.Contains(s))
            {
                sb.AppendLine($"△ 남은 찌꺼기: {c.name} (QuestStepCompleter) 가 목록에 없는 단계를 가리킴");
                problems++;
            }
        }
        foreach (QuestIntroTalk_JCY intro in intros)
        {
            if (intro.IntroStep == null || !manager.steps.Contains(intro.IntroStep))
            {
                sb.AppendLine($"△ 남은 찌꺼기: {intro.name} (QuestIntroTalk) 가 목록에 없는 단계를 가리킴");
                problems++;
            }
        }

        sb.AppendLine(problems == 0 ? "문제 없음" : $"문제 {problems}개");
        Debug.Log("[2층 퀘스트 점검]\n" + sb);
    }

    private static string CompleterProblem(QuestStepCompleter_JCY c)
    {
        string cond = GetField<object>(c, "condition")?.ToString();
        bool Null(string f) => GetField<UnityEngine.Object>(c, f) == null;
        switch (cond)
        {
            case "DoorUnlocked": return Null("door") ? " !!door 비어 있음" : "";
            case "TargetInactive":
            case "TargetActive": return Null("target") ? " !!target 비어 있음" : "";
            case "WallApplied": return Null("wall") ? " !!wall 비어 있음" : "";
            case "HasItem": return Null("item") ? " !!item 비어 있음" : "";
            case "PlayerEnter":
                return c.TryGetComponent(out Collider2D col) && col.isTrigger ? "" : " !!트리거 콜라이더 없음";
            default: return "";
        }
    }

    private static bool _running;
    private static int _lastStep;
    private static double _stepStart;
    private static double _lastAction;
    private static readonly StringBuilder Log = new StringBuilder();
    private static readonly List<string> Stuck = new List<string>();

    [MenuItem("Tools/JCY/2층 퀘스트 자동 진행 (플레이)")]
    private static void StartRun()
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("2층 퀘스트 자동 진행", "플레이 모드에서 눌러 주세요.", "확인");
            return;
        }
        if (QuestManager.instance == null)
        {
            Debug.LogWarning("[자동 진행] QuestManager 가 없습니다.");
            return;
        }

        Log.Clear();
        Stuck.Clear();
        _lastStep = -1;
        _stepStart = EditorApplication.timeSinceStartup;
        _lastAction = 0;
        if (!_running)
        {
            _running = true;
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayState;
        }
        Debug.Log("[자동 진행] 시작");
    }

    private static void OnPlayState(PlayModeStateChange s)
    {
        if (s == PlayModeStateChange.ExitingPlayMode) Stop("플레이 종료로 중단");
    }

    private static void Stop(string reason)
    {
        if (!_running) return;
        _running = false;
        EditorApplication.update -= Tick;
        EditorApplication.playModeStateChanged -= OnPlayState;
        string stuck = Stuck.Count == 0 ? "막힌 단계 없음" : "막힌 단계: " + string.Join(", ", Stuck);
        Debug.Log($"[자동 진행] 끝 ({reason})\n{Log}\n{stuck}");
    }

    private static void Tick()
    {
        QuestManager qm = QuestManager.instance;
        if (!Application.isPlaying || qm == null) { Stop("QuestManager 없음"); return; }

        double now = EditorApplication.timeSinceStartup;

        if (qm.currentStep >= qm.steps.Count)
        {
            Stop("모든 단계 완료");
            return;
        }

        if (qm.currentStep != _lastStep)
        {
            if (_lastStep >= 0)
                Log.AppendLine($"  ✓ [{_lastStep}] {qm.steps[_lastStep]?.name} {now - _stepStart:0.0}초");
            _lastStep = qm.currentStep;
            _stepStart = now;
            _lastAction = 0;
        }

        QuestStepData step = qm.steps[qm.currentStep];
        if (step == null) { Stuck.Add($"[{qm.currentStep}] 에셋 비어 있음"); Stop("빈 단계"); return; }

        if (step.name.Contains("Ladder3F"))
        {
            Log.AppendLine($"  ▶ [{qm.currentStep}] {step.name} 도달 (여기서 멈춤: 사다리 상호작용은 직접 확인)");
            Stop("마지막 단계 도달");
            return;
        }

        double elapsed = now - _stepStart;
        if (elapsed > StepTimeout)
        {
            Stuck.Add($"[{qm.currentStep}] {step.name}");
            Log.AppendLine($"  ✗ [{qm.currentStep}] {step.name} {StepTimeout:0}초 안에 안 넘어감");
            Stop("막힘");
            return;
        }

        IOrgansEffects_JCY.ResetSharedStamina();

        if (now - _lastAction < 1.0) return;
        _lastAction = now;

        try { Satisfy(step); }
        catch (Exception e) { Log.AppendLine($"  ! [{qm.currentStep}] {step.name} 흉내 중 예외: {e.Message}"); }
    }

    private static void Satisfy(QuestStepData step)
    {
        if (step.requiredItem != null && InventoryManager.instance != null && !InventoryManager.instance.HasItem(step.requiredItem))
        {
            InventoryManager.instance.AddItem(step.requiredItem, 1);
            return;
        }

        PlayerInterecttion_JCY gather = FindGatherOwner(step);
        if (gather != null && InventoryManager.instance != null)
        {
            foreach (string field in new[] { "panjaItem", "ladderItem", "matchItem" })
            {
                ItemSO need = GetField<ItemSO>(gather, field);
                if (need != null && !InventoryManager.instance.HasItem(need))
                    InventoryManager.instance.AddItem(need, 1);
            }
        }

        foreach (QuestStepCompleter_JCY c in UnityEngine.Object.FindObjectsByType<QuestStepCompleter_JCY>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (GetField<QuestStepData>(c, "step") != step) continue;

            switch (GetField<object>(c, "condition")?.ToString())
            {
                case "PlayerEnter": MovePlayerTo(c.transform.position); break;
                case "TargetInactive":
                    GameObject t = GetField<GameObject>(c, "target");
                    if (t != null) t.SetActive(false);
                    break;
                case "TargetActive":
                    GameObject t2 = GetField<GameObject>(c, "target");
                    if (t2 != null) t2.SetActive(true);
                    break;
                case "DoorUnlocked": UnlockDoor(GetField<Door_JCY>(c, "door")); break;
                case "HasItem":
                    ItemSO item = GetField<ItemSO>(c, "item");
                    if (item != null && InventoryManager.instance != null) InventoryManager.instance.AddItem(item, 1);
                    break;
                case "WallApplied":
                    PhenolphthaleinWall_JCY wallObj = GetField<PhenolphthaleinWall_JCY>(c, "wall");
                    if (wallObj != null) SetBool(wallObj, "applied", true);
                    SetBool(c, "waitForTextReveal", false);
                    break;
            }
        }

        foreach (QuestIntroTalk_JCY intro in UnityEngine.Object.FindObjectsByType<QuestIntroTalk_JCY>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (intro.IntroStep == step && intro.TryGetComponent(out Collider2D col) && col.isTrigger)
                MovePlayerTo(col.bounds.center);
    }

    private static PlayerInterecttion_JCY FindGatherOwner(QuestStepData step)
    {
        PlayerInterecttion_JCY player = UnityEngine.Object.FindFirstObjectByType<PlayerInterecttion_JCY>(FindObjectsInactive.Include);
        return player != null && GetField<QuestStepData>(player, "panjaAndLadderQuest") == step ? player : null;
    }

    private static void UnlockDoor(Door_JCY door)
    {
        if (door == null) return;
        door.SetLocked(false);
        SetBool(door, "_keyUnlocked", true);
        SetBool(door, "_passwordUnlocked", true);
    }

    private static void MovePlayerTo(Vector3 pos)
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player == null) return;
        pos.z = player.transform.position.z;
        if (player.TryGetComponent(out Rigidbody2D rb)) rb.position = pos;
        player.transform.position = pos;
    }

    private static T GetField<T>(object obj, string name)
    {
        FieldInfo f = obj.GetType().GetField(name, Any);
        return f != null && f.GetValue(obj) is T v ? v : default;
    }

    private static void SetBool(object obj, string name, bool value)
    {
        obj.GetType().GetField(name, Any)?.SetValue(obj, value);
    }
}

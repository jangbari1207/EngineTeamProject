using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class StrangeWallRestore_JCY
{
    private static readonly Vector3 WallWorld = new Vector3(14.25f, 37.01f, 0f);
    private static readonly Vector3 TextWorld = new Vector3(25.41f, 34.66f, 0f);

    private static readonly Vector2 TextAnchored = new Vector2(-8.98f, 11.83f);
    private static readonly Vector2 TextSize = new Vector2(20f, 5f);

    private static readonly Vector2 TextBoxOffset = new Vector2(-11.095362f, 2.6744614f);
    private static readonly Vector2 TextBoxSize = new Vector2(0.96300507f, 1.7884979f);

    private const string Password = "5745";

    [MenuItem("Tools/JCY/이상한 벽·5745 선반 방으로 되돌리기")]
    private static void Run()
    {
        var report = new StringBuilder();

        PhenolphthaleinWall_JCY[] walls = Object.FindObjectsByType<PhenolphthaleinWall_JCY>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (walls.Length == 0)
        {
            EditorUtility.DisplayDialog("이상한 벽 되돌리기", "열린 씬에 PhenolphthaleinWall_JCY(약품 벽)가 없습니다.", "확인");
            return;
        }
        if (walls.Length > 1)
            report.AppendLine($"⚠ 약품 벽이 {walls.Length}개 있어 첫 번째({walls[0].name})만 옮겼습니다.");
        PhenolphthaleinWall_JCY wall = walls[0];

        EyeWaveRevealable text = FindPasswordText(wall);
        if (text == null)
        {
            EditorUtility.DisplayDialog("이상한 벽 되돌리기", $"글자가 '{Password}' 인 EyeWaveRevealable 을 찾지 못했습니다.", "확인");
            return;
        }

        Undo.SetCurrentGroupName("이상한 벽·5745 되돌리기");
        int group = Undo.GetCurrentGroup();

        Undo.RecordObject(wall.transform, "이상한 벽 되돌리기");
        wall.transform.position = WallWorld;
        report.AppendLine($"· 약품 벽 '{wall.name}' → {WallWorld}");

        Undo.RecordObject(text.transform, "이상한 벽 되돌리기");
        text.transform.position = TextWorld;

        TMP_Text tmp = text.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null)
        {
            RectTransform rt = tmp.rectTransform;
            Undo.RecordObject(rt, "이상한 벽 되돌리기");
            rt.localRotation = Quaternion.Euler(0f, 0f, 90f);
            rt.anchoredPosition = TextAnchored;
            rt.sizeDelta = TextSize;
        }

        if (text.TryGetComponent(out BoxCollider2D box))
        {
            Undo.RecordObject(box, "이상한 벽 되돌리기");
            box.isTrigger = true;
            box.offset = TextBoxOffset;
            box.size = TextBoxSize;
        }
        else report.AppendLine("⚠ 글자 오브젝트에 BoxCollider2D 가 없어 눈 변형 파동이 닿지 않을 수 있습니다.");

        SerializedObject textSo = new SerializedObject(text);
        SerializedProperty requires = textSo.FindProperty("requiresPhenolphthalein");
        if (requires != null && !requires.boolValue)
        {
            requires.boolValue = true;
            textSo.ApplyModifiedProperties();
            report.AppendLine("· 글자에 '페놀프탈레인 뿌린 뒤에만 보임'을 켰습니다.");
        }
        report.AppendLine($"· 글자 '{text.name}' → {TextWorld}");

        SerializedObject wallSo = new SerializedObject(wall);
        SerializedProperty targets = wallSo.FindProperty("revealTargets");
        targets.arraySize = 1;
        targets.GetArrayElementAtIndex(0).objectReferenceValue = text;
        wallSo.ApplyModifiedProperties();
        report.AppendLine("· 약품 벽 Reveal Targets = 5745 글자");

        int linked = 0;
        foreach (QuestStepCompleter_JCY completer in Object.FindObjectsByType<QuestStepCompleter_JCY>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SerializedObject so = new SerializedObject(completer);
            if (so.FindProperty("condition").enumValueIndex != (int)QuestStepCompleter_JCY.Condition.WallApplied) continue;
            so.FindProperty("wall").objectReferenceValue = wall;
            so.FindProperty("waitForTextReveal").boolValue = true;
            so.ApplyModifiedProperties();
            QuestStepData step = so.FindProperty("step").objectReferenceValue as QuestStepData;
            report.AppendLine($"· 퀘스트 '{completer.name}' ({(step != null ? step.name : "단계 없음")}): 벽에 뿌리고 눈 변형으로 글자 확인하면 완료");
            linked++;
        }
        if (linked == 0)
            report.AppendLine("⚠ WallApplied 완료 조건(07_StrangeWall)이 없습니다. Tools > JCY > 2층 퀘스트 씬 연결 을 먼저 눌러 주세요.");

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(wall.gameObject.scene);

        Selection.activeGameObject = wall.gameObject;
        if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();

        Debug.Log("[이상한 벽 되돌리기] 완료 — 확인 후 Ctrl+S\n" + report, wall);
        EditorUtility.DisplayDialog("이상한 벽 되돌리기", report + "\n확인 후 Ctrl+S 로 저장하세요.", "확인");
    }

    private static EyeWaveRevealable FindPasswordText(PhenolphthaleinWall_JCY wall)
    {
        SerializedProperty targets = new SerializedObject(wall).FindProperty("revealTargets");
        for (int i = 0; i < targets.arraySize; i++)
            if (targets.GetArrayElementAtIndex(i).objectReferenceValue is EyeWaveRevealable linked && IsPassword(linked))
                return linked;

        foreach (EyeWaveRevealable r in Object.FindObjectsByType<EyeWaveRevealable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (IsPassword(r)) return r;
        return null;
    }

    private static bool IsPassword(EyeWaveRevealable r)
    {
        TMP_Text tmp = r.GetComponentInChildren<TMP_Text>(true);
        return tmp != null && tmp.text.Trim() == Password;
    }
}

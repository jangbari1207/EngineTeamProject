using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools > JCY > 이상한 벽·5745 선반 방으로 되돌리기
// 브랜치를 합치면서 약품 벽(PhenolphthaleinWall_JCY)과 비밀번호 글자(5745)가 옛 위치(세로로 긴 방)로 돌아갔다.
// 열린 2층 씬에서 둘을 선반 방(Boundery_Guest (1)) 왼쪽 벽으로 다시 옮기고 퀘스트(Q2_07)에 연결한다.
//  1) 약품 벽을 선반 방 왼쪽 벽으로 옮긴다
//  2) 5745 글자 오브젝트를 같은 자리로 옮기고, 세로 글자 모양·조사 콜라이더를 예전 값으로 맞춘다
//  3) 약품 벽의 Reveal Targets 를 그 글자로 맞춘다 (뿌리면 눈 변형에 글자가 보임)
//  4) 07_StrangeWall 완료 조건을 그 벽 + "눈 변형으로 글자 확인"(Wait For Text Reveal)으로 맞춘다
// 값은 커밋 67f0f7a (합치기 전) 의 씬에서 가져왔다. 여러 번 눌러도 안전하고 Ctrl+Z 로 되돌릴 수 있다. 저장은 Ctrl+S.
public static class StrangeWallRestore_JCY
{
    // 월드 좌표 (Obj 부모 (-88.57, -30.51) + 예전 로컬 좌표)
    private static readonly Vector3 WallWorld = new Vector3(14.25f, 37.01f, 0f);
    private static readonly Vector3 TextWorld = new Vector3(25.41f, 34.66f, 0f);

    // 글자(TMP) 자식: 90도 돌린 세로 글자
    private static readonly Vector2 TextAnchored = new Vector2(-8.98f, 11.83f);
    private static readonly Vector2 TextSize = new Vector2(20f, 5f);

    // 글자 오브젝트의 트리거 콜라이더 (눈 변형 파동이 닿는 자리 = 세로 글자 위)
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

        // 1) 약품 벽
        Undo.RecordObject(wall.transform, "이상한 벽 되돌리기");
        wall.transform.position = WallWorld;
        report.AppendLine($"· 약품 벽 '{wall.name}' → {WallWorld}");

        // 2) 5745 글자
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

        // 3) 약품 벽 → 글자 연결
        SerializedObject wallSo = new SerializedObject(wall);
        SerializedProperty targets = wallSo.FindProperty("revealTargets");
        targets.arraySize = 1;
        targets.GetArrayElementAtIndex(0).objectReferenceValue = text;
        wallSo.ApplyModifiedProperties();
        report.AppendLine("· 약품 벽 Reveal Targets = 5745 글자");

        // 4) 퀘스트 완료 조건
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

    // 약품 벽에 연결된 글자를 먼저 쓰고, 없으면 씬에서 글자가 5745 인 것을 찾는다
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

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools > JCY > 2층 퀘스트 목록 적용
// 열린 씬의 QuestManager.steps 를 QuestData_2floor_Flow 폴더의 단계들(Q2_00 ~ Q2_21)로 이름순으로 채운다.
// 단계를 추가·삭제·순서 변경할 때는 파일 이름 앞 번호만 맞추고 이 메뉴를 다시 누르면 된다.
public static class SecondFloorQuestSetup_JCY
{
    private const string StepFolder = "Assets/JCY/01 Script/Quest/QuestData_2floor_Flow";

    [MenuItem("Tools/JCY/2층 퀘스트 목록 적용")]
    private static void Apply()
    {
        QuestManager manager = Object.FindFirstObjectByType<QuestManager>(FindObjectsInactive.Include);
        if (manager == null)
        {
            EditorUtility.DisplayDialog("2층 퀘스트 목록 적용", "열린 씬에 QuestManager 가 없습니다.", "확인");
            return;
        }

        List<QuestStepData> steps = AssetDatabase.FindAssets("t:QuestStepData", new[] { StepFolder })
            .Select(guid => AssetDatabase.GUIDToAssetPath(guid))
            .OrderBy(path => System.IO.Path.GetFileName(path), System.StringComparer.Ordinal)
            .Select(path => AssetDatabase.LoadAssetAtPath<QuestStepData>(path))
            .Where(step => step != null)
            .ToList();

        if (steps.Count == 0)
        {
            EditorUtility.DisplayDialog("2층 퀘스트 목록 적용", $"{StepFolder} 에 단계 에셋이 없습니다.", "확인");
            return;
        }

        Undo.RecordObject(manager, "2층 퀘스트 목록 적용");
        manager.steps = steps;
        manager.currentStep = 0;
        EditorUtility.SetDirty(manager);
        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);

        Selection.activeObject = manager;
        Debug.Log($"[2층 퀘스트] {manager.gameObject.scene.name} 의 QuestManager 에 단계 {steps.Count}개를 넣었습니다.", manager);
    }
}

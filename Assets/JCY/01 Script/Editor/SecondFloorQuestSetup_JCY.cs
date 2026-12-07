using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SecondFloorQuestSetup_JCY
{
    private const string StepFolder = "Assets/JCY/03 SO/QuestData_2floor_Flow";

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

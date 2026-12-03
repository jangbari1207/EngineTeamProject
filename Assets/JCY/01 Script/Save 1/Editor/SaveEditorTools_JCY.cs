using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 세이브 관련 에디터 메뉴 (Tools > Save JCY)
/// - SaveId 중복 정리 : 열린 씬에서 saveId 가 비었거나 겹치는 오브젝트에 새 ID 부여
/// - 아이템 DB 갱신 : 프로젝트의 모든 ItemSO 를 ItemDatabase_JCY 에 등록 (플레이 / 빌드 직전에 자동 실행)
/// </summary>
[InitializeOnLoad]
public static class SaveEditorTools_JCY
{
    private const string SaveIdField = "saveId";

    static SaveEditorTools_JCY()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.ExitingEditMode)
                RefreshItemDatabase(false);
        };
    }

    [MenuItem("Tools/Save JCY/SaveId 중복 정리")]
    public static void FixSaveIds()
    {
        Dictionary<string, MonoBehaviour> used = new Dictionary<string, MonoBehaviour>();
        int fixedCount = 0;

        MonoBehaviour[] behaviours = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (MonoBehaviour behaviour in behaviours)
        {
            if (!(behaviour is ISaveable_JCY))
                continue;

            SerializedObject so = new SerializedObject(behaviour);
            SerializedProperty prop = so.FindProperty(SaveIdField);
            if (prop == null || prop.propertyType != SerializedPropertyType.String)
                continue; // 매니저처럼 ID 가 고정인 스크립트

            string id = prop.stringValue;
            if (!string.IsNullOrEmpty(id) && !used.ContainsKey(id))
            {
                used.Add(id, behaviour);
                continue;
            }

            string newId;
            do { newId = SaveIdUtility_JCY.NewId(behaviour); } while (used.ContainsKey(newId));

            Undo.RecordObject(behaviour, "Fix SaveId");
            prop.stringValue = newId;
            so.ApplyModifiedProperties();
            used.Add(newId, behaviour);
            fixedCount++;

            Debug.Log($"[SaveEditorTools_JCY] '{behaviour.name}' ({behaviour.GetType().Name}) saveId '{id}' → '{newId}'", behaviour);
        }

        if (fixedCount > 0)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                EditorSceneManager.MarkSceneDirty(SceneManager.GetSceneAt(i));
        }

        Debug.Log($"[SaveEditorTools_JCY] SaveId 정리 완료 : {fixedCount}개 수정 (씬 저장 잊지 말기)");
    }

    [MenuItem("Tools/Save JCY/아이템 DB 갱신")]
    public static void RefreshItemDatabaseMenu()
    {
        RefreshItemDatabase(true);
    }

    public static void RefreshItemDatabase(bool log)
    {
        string path = ItemDatabase_JCY.AssetPath;
        ItemDatabase_JCY database = AssetDatabase.LoadAssetAtPath<ItemDatabase_JCY>(path);
        if (database == null)
        {
            string folder = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(folder);
            database = ScriptableObject.CreateInstance<ItemDatabase_JCY>();
            AssetDatabase.CreateAsset(database, path);
        }

        List<ItemSO> items = new List<ItemSO>();
        foreach (string guid in AssetDatabase.FindAssets("t:ItemSO"))
        {
            ItemSO item = AssetDatabase.LoadAssetAtPath<ItemSO>(AssetDatabase.GUIDToAssetPath(guid));
            if (item != null)
                items.Add(item);
        }
        items.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

        if (database.SetItems(items))
        {
            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssetIfDirty(database);
        }

        if (log)
            Debug.Log($"[SaveEditorTools_JCY] 아이템 DB 갱신 : {items.Count}개 → {path}", database);
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder))
            return;

        string parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
    }

    // 빌드 직전에도 DB 갱신
    private class BuildHook : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;
        public void OnPreprocessBuild(BuildReport report) => RefreshItemDatabase(true);
    }
}

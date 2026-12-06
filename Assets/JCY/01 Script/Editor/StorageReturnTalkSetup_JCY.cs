using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools > JCY > 1층 창고 재방문 대사 연결
// 열린 1층 씬에서 촛불을 챙겼던 창고 트리거(퀘스트 7 "창고에서 나오자" 가 붙은 QuestTalkZone_JCY)를 찾아
// 같은 오브젝트에 QuestTalkZone_JCY 를 하나 더 붙인다.
//  - 퀘스트 13 "다시 촛불을 찾는다" 진행 중 창고에 들어오면 Talk_Main_ReturnStorage 대사를 보여 주고 13단계를 완료한다
//  - 이미 붙어 있으면 새로 만들지 않고 값만 다시 맞춘다
public static class StorageReturnTalkSetup_JCY
{
    private const string Title = "1층 창고 재방문 대사 연결";
    // 폴더를 옮겨도 찾을 수 있게 경로 대신 GUID 로 불러온다
    private const string LeaveStorageQuestGuid = "c404f71ae81f42cf81c9ae82ee181975"; // Quest_07
    private const string ReturnQuestGuid = "123b63bb68f8452589fccca8f1dd978d";       // Quest_13
    private const string TalkGuid = "9095a863bd3c4aab956dc664d9ce1a6d";              // Talk_Main_ReturnStorage
    private const string FallbackObjectName = "Lost_butler";

    [MenuItem("Tools/JCY/1층 창고 재방문 대사 연결")]
    private static void Setup()
    {
        QuestStepData leaveQuest = LoadByGuid<QuestStepData>(LeaveStorageQuestGuid);
        QuestStepData returnQuest = LoadByGuid<QuestStepData>(ReturnQuestGuid);
        TalkTextSO talk = LoadByGuid<TalkTextSO>(TalkGuid);

        if (returnQuest == null || talk == null)
        {
            EditorUtility.DisplayDialog(Title,
                $"에셋을 찾지 못했습니다.\nQuest_13: {(returnQuest != null ? "있음" : "없음")}\nTalk_Main_ReturnStorage: {(talk != null ? "있음" : "없음")}",
                "확인");
            return;
        }

        QuestTalkZone_JCY[] zones = Object.FindObjectsByType<QuestTalkZone_JCY>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        // 이미 연결해 둔 것이 있으면 그걸 다시 맞춘다
        QuestTalkZone_JCY target = null;
        foreach (QuestTalkZone_JCY zone in zones)
        {
            if (RequiredQuestOf(zone) == returnQuest)
            {
                target = zone;
                break;
            }
        }

        if (target == null)
        {
            GameObject storage = FindStorageObject(zones, leaveQuest);
            if (storage == null)
            {
                EditorUtility.DisplayDialog(Title,
                    "창고 트리거를 찾지 못했습니다.\n퀘스트 7(Quest_07)이 연결된 QuestTalkZone_JCY 또는 'Lost_butler' 오브젝트가 열린 씬에 있어야 합니다.",
                    "확인");
                return;
            }

            target = Undo.AddComponent<QuestTalkZone_JCY>(storage);
        }

        SerializedObject so = new SerializedObject(target);
        so.FindProperty("requiredQuest").objectReferenceValue = returnQuest;
        so.FindProperty("completeQuest").objectReferenceValue = returnQuest;
        SerializedProperty lines = so.FindProperty("dialogueLines");
        lines.arraySize = 1;
        lines.GetArrayElementAtIndex(0).objectReferenceValue = talk;
        so.FindProperty("delayBetweenLines").floatValue = 3f;
        so.FindProperty("triggerOnExit").boolValue = false;   // 창고 안에 들어오면 바로
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(target.gameObject.scene);
        Selection.activeGameObject = target.gameObject;
        EditorGUIUtility.PingObject(target.gameObject);

        EditorUtility.DisplayDialog(Title,
            $"'{target.gameObject.name}' 에 연결했습니다.\n퀘스트 13 진행 중 창고에 들어오면 대사가 나오고 13단계가 완료됩니다.\n씬을 저장(Ctrl+S)하세요.",
            "확인");
    }

    private static GameObject FindStorageObject(QuestTalkZone_JCY[] zones, QuestStepData leaveQuest)
    {
        if (leaveQuest != null)
        {
            foreach (QuestTalkZone_JCY zone in zones)
            {
                if (RequiredQuestOf(zone) == leaveQuest)
                    return zone.gameObject;
            }
        }

        foreach (QuestTalkZone_JCY zone in zones)
        {
            if (zone.gameObject.name == FallbackObjectName)
                return zone.gameObject;
        }

        return null;
    }

    private static T LoadByGuid<T>(string guid) where T : Object
    {
        string path = AssetDatabase.GUIDToAssetPath(guid);
        return string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<T>(path);
    }

    private static Object RequiredQuestOf(QuestTalkZone_JCY zone)
    {
        return new SerializedObject(zone).FindProperty("requiredQuest").objectReferenceValue;
    }
}

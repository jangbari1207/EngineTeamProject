using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Esc창(설정창)과 세이브 버튼을 Build Settings 에 들어 있는 모든 씬에 똑같이 맞추는 도구.
/// 메뉴 : Tools > Save JCY > 모든 씬 Esc창·세이브 통일
///
/// - 기준 씬의 Esc창(SettingCanvas) 을 다른 모든 빌드 씬에 그대로 복사한다.
///   * 씬에 Esc창이 없으면 (예: Death) 통째로 새로 넣는다.
///   * 이미 있으면 오브젝트 / 컴포넌트 / 값을 기준 씬과 똑같이 고친다 (오브젝트 연결은 그대로 둔다).
/// - [세이브 버튼 넣기] 를 켜면 기준 씬 Esc창에 [세이브] 버튼(SaveMenuOpenButton_JCY)이 없을 때 먼저 만들고 같이 퍼뜨린다.
/// - 세이브창(SaveMenuUI_JCY) 자체는 게임이 시작되면 모든 씬에서 자동으로 만들어지므로 씬에 넣을 게 없다.
///   (SaveManager_JCY 는 건드리지 않는다. 직접 둔 씬에 그대로 둔다)
/// - 값이 이미 같은 씬은 저장하지 않는다 (파일이 괜히 바뀌지 않게).
/// </summary>
public class EscSaveUnify_JCY : EditorWindow
{
    private const string RefPrefKey = "EscSaveUnify_JCY.ReferenceScene";
    private const string SaveButtonObjectName = "SaveButton";
    private const string SaveButtonLabel = "세이브";
    private const float SaveButtonGap = 16f;

    private string[] scenePaths = new string[0];
    private int refIndex;
    private bool addSaveButton = true;
    private bool[] hasEsc = new bool[0];
    private bool[] hasSaveButton = new bool[0];
    private readonly List<string> log = new List<string>();
    private Vector2 scroll;

    [MenuItem("Tools/Save JCY/모든 씬 Esc창·세이브 통일")]
    public static void OpenWindow()
    {
        EscSaveUnify_JCY window = GetWindow<EscSaveUnify_JCY>("Esc창·세이브 통일");
        window.minSize = new Vector2(520f, 420f);
        window.Show();
    }

    private void OnEnable()
    {
        RefreshScenes();
    }

    // ───────── 화면 ─────────

    private void OnGUI()
    {
        EditorGUILayout.HelpBox(
            "기준 씬의 Esc창을 Build Settings 의 모든 씬에 똑같이 복사합니다.\n" +
            "Esc창이 없는 씬(예: Death)에는 새로 넣고, 있는 씬은 기준 씬과 같게 맞춥니다.\n" +
            "세이브창은 게임이 시작되면 모든 씬에서 자동으로 만들어지므로 Esc창의 [세이브] 버튼만 맞춥니다.",
            MessageType.Info);

        if (scenePaths.Length == 0)
        {
            EditorGUILayout.HelpBox("Build Settings 에 켜 둔 씬이 없습니다.", MessageType.Warning);
            if (GUILayout.Button("새로고침"))
                RefreshScenes();
            return;
        }

        string[] names = scenePaths.Select(p => Path.GetFileNameWithoutExtension(p)).ToArray();
        EditorGUI.BeginChangeCheck();
        refIndex = EditorGUILayout.Popup("기준 씬", refIndex, names);
        if (EditorGUI.EndChangeCheck())
            EditorPrefs.SetString(RefPrefKey, scenePaths[refIndex]);

        addSaveButton = EditorGUILayout.ToggleLeft("Esc창에 [세이브] 버튼 넣기 (없을 때만 기준 씬에 만들어서 같이 퍼뜨림)", addSaveButton);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("빌드에 들어가는 씬", EditorStyles.boldLabel);
        for (int i = 0; i < scenePaths.Length; i++)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField((i == refIndex ? "★ " : "   ") + names[i], GUILayout.MinWidth(180f));
                EditorGUILayout.LabelField("Esc창 " + (hasEsc[i] ? "있음" : "없음"), GUILayout.Width(90f));
                EditorGUILayout.LabelField("세이브 버튼 " + (hasSaveButton[i] ? "있음" : "없음"), GUILayout.Width(120f));
            }
        }

        EditorGUILayout.Space();
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("새로고침", GUILayout.Width(90f), GUILayout.Height(28f)))
                RefreshScenes();

            if (GUILayout.Button("모든 씬 통일하기", GUILayout.Height(28f)))
                Run();
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("결과", EditorStyles.boldLabel);
        scroll = EditorGUILayout.BeginScrollView(scroll);
        foreach (string line in log)
            EditorGUILayout.LabelField(line, EditorStyles.wordWrappedLabel);
        EditorGUILayout.EndScrollView();
    }

    private void RefreshScenes()
    {
        scenePaths = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

        string saved = EditorPrefs.GetString(RefPrefKey, "");
        refIndex = Array.IndexOf(scenePaths, saved);
        if (refIndex < 0)
        {
            // 처음에는 2층 씬을 기준으로 (없으면 첫 번째 씬)
            refIndex = Array.FindIndex(scenePaths, p => p.IndexOf("Second_Floor", StringComparison.OrdinalIgnoreCase) >= 0);
            if (refIndex < 0)
                refIndex = 0;
        }

        // 씬 파일 글자만 훑어서 Esc창 / 세이브 버튼이 있는지 확인 (씬을 열지 않는다)
        string escGuid = FindScriptGuid("SettingOnoff");
        string buttonGuid = FindScriptGuid("SaveMenuOpenButton_JCY");
        hasEsc = new bool[scenePaths.Length];
        hasSaveButton = new bool[scenePaths.Length];
        for (int i = 0; i < scenePaths.Length; i++)
        {
            string text = ReadSceneText(scenePaths[i]);
            hasEsc[i] = !string.IsNullOrEmpty(escGuid) && text.Contains("guid: " + escGuid);
            hasSaveButton[i] = !string.IsNullOrEmpty(buttonGuid) && text.Contains("guid: " + buttonGuid);
        }

        Repaint();
    }

    private static string ReadSceneText(string scenePath)
    {
        try
        {
            return File.ReadAllText(scenePath);
        }
        catch (Exception)
        {
            return "";
        }
    }

    private static string FindScriptGuid(string className)
    {
        foreach (string guid in AssetDatabase.FindAssets(className + " t:MonoScript"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == className)
                return guid;
        }
        return null;
    }

    // ───────── 실행 ─────────

    private void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Esc창·세이브 통일", "플레이를 끄고 다시 눌러 주세요.", "확인");
            return;
        }

        string refPath = scenePaths[refIndex];
        if (!EditorUtility.DisplayDialog("Esc창·세이브 통일",
                $"'{Path.GetFileNameWithoutExtension(refPath)}' 씬의 Esc창을 기준으로\nBuild Settings 의 모든 씬을 같게 맞추고 저장합니다.\n\n진행할까요?",
                "진행", "취소"))
            return;

        // 열려 있는 씬에 저장 안 한 변경이 있으면 먼저 물어본다
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        log.Clear();
        SceneSetup[] originalSetup = EditorSceneManager.GetSceneManagerSetup();

        try
        {
            Unify(refPath);
        }
        catch (Exception e)
        {
            AddLog($"오류 : {e.Message}", true);
            Debug.LogException(e);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            if (originalSetup != null && originalSetup.Length > 0)
                EditorSceneManager.RestoreSceneManagerSetup(originalSetup);
            RefreshScenes();
        }
    }

    private void Unify(string refPath)
    {
        // 기준 씬은 Single 로 열어 두고, 나머지 씬을 하나씩 Additive 로 열어 맞춘다
        Scene refScene = EditorSceneManager.OpenScene(refPath, OpenSceneMode.Single);
        SettingOnoff refSetting = FindSetting(refScene);
        if (refSetting == null)
        {
            AddLog($"기준 씬 '{refScene.name}' 에 Esc창(SettingOnoff)이 없습니다. 다른 씬을 기준으로 골라 주세요.", true);
            return;
        }

        GameObject refCanvas = GetCanvasRoot(refSetting);

        if (addSaveButton && EnsureSaveButton(refSetting))
        {
            EditorSceneManager.MarkSceneDirty(refScene);
            EditorSceneManager.SaveScene(refScene);
            AddLog($"[{refScene.name}] 기준 씬 Esc창에 [{SaveButtonLabel}] 버튼을 만들었습니다.");
        }
        else
        {
            AddLog($"[{refScene.name}] 기준 씬 (그대로)");
        }

        for (int i = 0; i < scenePaths.Length; i++)
        {
            string path = scenePaths[i];
            if (path == refPath)
                continue;

            EditorUtility.DisplayProgressBar("Esc창·세이브 통일", Path.GetFileNameWithoutExtension(path), (float)i / scenePaths.Length);

            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                string result;
                bool changed = SyncScene(scene, refCanvas, out result);
                if (changed)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
                AddLog($"[{scene.name}] {result}");

                if (FindFirstEventSystem(scene) == null)
                    AddLog($"[{scene.name}] 주의 : EventSystem 이 없어서 Esc창 버튼이 눌리지 않을 수 있습니다.", true);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        AddLog("끝났습니다.");
    }

    // ───────── 씬 하나 맞추기 ─────────

    private static bool SyncScene(Scene scene, GameObject refCanvas, out string result)
    {
        SettingOnoff setting = FindSetting(scene);
        if (setting == null)
        {
            // Esc창이 없는 씬: 기준 씬 것을 통째로 복사해 넣는다
            GameObject copy = Object.Instantiate(refCanvas);
            copy.name = refCanvas.name;
            SceneManager.MoveGameObjectToScene(copy, scene);
            result = "Esc창이 없어서 새로 넣었습니다.";
            return true;
        }

        GameObject canvas = GetCanvasRoot(setting);
        bool changed = SyncTree(refCanvas, canvas);
        result = changed ? "Esc창을 기준 씬과 같게 고쳤습니다." : "이미 같아서 건드리지 않았습니다.";
        return changed;
    }

    private static SettingOnoff FindSetting(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            SettingOnoff setting = root.GetComponentInChildren<SettingOnoff>(true);
            if (setting != null)
                return setting;
        }
        return null;
    }

    private static Object FindFirstEventSystem(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            UnityEngine.EventSystems.EventSystem eventSystem = root.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(true);
            if (eventSystem != null)
                return eventSystem;
        }
        return null;
    }

    private static GameObject GetCanvasRoot(SettingOnoff setting)
    {
        Canvas canvas = setting.GetComponentInParent<Canvas>(true);
        if (canvas == null && setting.panel != null)
            canvas = setting.panel.GetComponentInParent<Canvas>(true);
        return canvas != null ? canvas.rootCanvas.gameObject : setting.gameObject;
    }

    // ───────── 세이브 버튼 ─────────

    /// <summary>Esc창 패널에 [세이브] 버튼이 없으면 기존 버튼을 복사해서 위쪽에 만든다. 만들었으면 true</summary>
    private static bool EnsureSaveButton(SettingOnoff setting)
    {
        Transform parent = setting.panel != null ? setting.panel.transform : setting.transform;
        if (parent.GetComponentInChildren<SaveMenuOpenButton_JCY>(true) != null)
            return false;

        Button source = parent.GetComponentsInChildren<Button>(true).FirstOrDefault();
        if (source == null)
        {
            Debug.LogWarning("[EscSaveUnify_JCY] Esc창 패널에 버튼이 하나도 없어서 [세이브] 버튼을 만들지 못했습니다.");
            return false;
        }

        GameObject go = Object.Instantiate(source.gameObject, source.transform.parent);
        go.name = SaveButtonObjectName;

        // 복사한 버튼에 남아 있는 클릭 연결(타이틀로 이동 등)은 모두 지운다
        Button button = go.GetComponent<Button>();
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(button.onClick, i);

        // 원래 버튼 바로 위에 놓는다
        RectTransform sourceRect = (RectTransform)source.transform;
        RectTransform rect = (RectTransform)go.transform;
        rect.anchoredPosition = sourceRect.anchoredPosition + new Vector2(0f, sourceRect.sizeDelta.y + SaveButtonGap);

        TMP_Text label = go.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
            label.text = SaveButtonLabel;

        go.AddComponent<SaveMenuOpenButton_JCY>();
        return true;
    }

    // ───────── 오브젝트 트리 맞추기 ─────────

    private static bool SyncTree(GameObject source, GameObject target)
    {
        Dictionary<Object, Object> map = new Dictionary<Object, Object>();
        List<KeyValuePair<Component, Component>> pairs = new List<KeyValuePair<Component, Component>>();

        // 1) 구조 (오브젝트 / 컴포넌트 있고 없고) 맞추기
        bool changed = BuildStructure(source, target, map, pairs);

        // 2) 값 복사 → 같은 트리 안을 가리키던 연결은 target 쪽으로 바꿔 끼우기
        List<string> before = pairs.Select(p => Snapshot(p.Value)).ToList();
        foreach (KeyValuePair<Component, Component> pair in pairs)
            CopyValues(pair.Key, pair.Value);
        foreach (KeyValuePair<Component, Component> pair in pairs)
            Remap(pair.Value, map, source.scene);

        for (int i = 0; i < pairs.Count; i++)
        {
            if (Snapshot(pairs[i].Value) != before[i])
                changed = true;
        }

        return changed;
    }

    private static bool BuildStructure(GameObject source, GameObject target, Dictionary<Object, Object> map,
        List<KeyValuePair<Component, Component>> pairs)
    {
        bool changed = false;
        map[source] = target;

        if (target.name != source.name) { target.name = source.name; changed = true; }
        if (target.activeSelf != source.activeSelf) { target.SetActive(source.activeSelf); changed = true; }
        if (target.layer != source.layer) { target.layer = source.layer; changed = true; }
        if (target.tag != source.tag) { target.tag = source.tag; changed = true; }

        // 컴포넌트: 같은 종류끼리 순서대로 짝을 짓고, 없으면 붙이고, 남으면 뗀다
        HashSet<Component> used = new HashSet<Component>();
        foreach (Component sourceComponent in source.GetComponents<Component>())
        {
            if (sourceComponent == null)
                continue; // 스크립트가 사라진 컴포넌트

            Type type = sourceComponent.GetType();
            Component targetComponent = null;
            foreach (Component candidate in target.GetComponents(type))
            {
                if (candidate != null && candidate.GetType() == type && !used.Contains(candidate))
                {
                    targetComponent = candidate;
                    break;
                }
            }

            if (targetComponent == null)
            {
                targetComponent = target.AddComponent(type);
                changed = true;
            }

            used.Add(targetComponent);
            map[sourceComponent] = targetComponent;
            pairs.Add(new KeyValuePair<Component, Component>(sourceComponent, targetComponent));
        }

        Component[] targetComponents = target.GetComponents<Component>();
        for (int i = targetComponents.Length - 1; i >= 0; i--)
        {
            Component extra = targetComponents[i];
            if (extra == null || extra is Transform || used.Contains(extra))
                continue;
            Object.DestroyImmediate(extra);
            changed = true;
        }

        // 자식: 이름이 같은 것끼리 짝을 짓고, 없으면 만들고, 남으면 지운 뒤 순서를 맞춘다
        List<Transform> targetChildren = new List<Transform>();
        for (int i = 0; i < target.transform.childCount; i++)
            targetChildren.Add(target.transform.GetChild(i));

        HashSet<Transform> usedChildren = new HashSet<Transform>();
        List<KeyValuePair<Transform, Transform>> matched = new List<KeyValuePair<Transform, Transform>>();
        for (int i = 0; i < source.transform.childCount; i++)
        {
            Transform sourceChild = source.transform.GetChild(i);
            Transform targetChild = targetChildren.FirstOrDefault(c => !usedChildren.Contains(c) && c.name == sourceChild.name);
            if (targetChild == null)
            {
                Type transformType = sourceChild is RectTransform ? typeof(RectTransform) : typeof(Transform);
                GameObject created = new GameObject(sourceChild.name, transformType);
                created.transform.SetParent(target.transform, false);
                targetChild = created.transform;
                changed = true;
            }

            usedChildren.Add(targetChild);
            matched.Add(new KeyValuePair<Transform, Transform>(sourceChild, targetChild));
        }

        foreach (Transform extraChild in targetChildren)
        {
            if (usedChildren.Contains(extraChild))
                continue;
            Object.DestroyImmediate(extraChild.gameObject);
            changed = true;
        }

        for (int i = 0; i < matched.Count; i++)
        {
            Transform targetChild = matched[i].Value;
            if (targetChild.GetSiblingIndex() != i)
            {
                targetChild.SetSiblingIndex(i);
                changed = true;
            }

            if (BuildStructure(matched[i].Key.gameObject, targetChild.gameObject, map, pairs))
                changed = true;
        }

        return changed;
    }

    private static void CopyValues(Component source, Component target)
    {
        if (source is RectTransform sourceRect && target is RectTransform targetRect)
        {
            targetRect.anchorMin = sourceRect.anchorMin;
            targetRect.anchorMax = sourceRect.anchorMax;
            targetRect.pivot = sourceRect.pivot;
            targetRect.sizeDelta = sourceRect.sizeDelta;
            targetRect.anchoredPosition = sourceRect.anchoredPosition;
            targetRect.localRotation = sourceRect.localRotation;
            targetRect.localScale = sourceRect.localScale;
        }
        else if (source is Transform sourceTransform && target is Transform targetTransform)
        {
            targetTransform.localPosition = sourceTransform.localPosition;
            targetTransform.localRotation = sourceTransform.localRotation;
            targetTransform.localScale = sourceTransform.localScale;
        }
        else
        {
            EditorUtility.CopySerialized(source, target);
        }
    }

    private static string Snapshot(Component component)
    {
        if (component is RectTransform rect)
        {
            return $"{rect.anchorMin}|{rect.anchorMax}|{rect.pivot}|{rect.sizeDelta}|{rect.anchoredPosition}|{rect.localRotation}|{rect.localScale}";
        }

        if (component is Transform transform)
            return $"{transform.localPosition}|{transform.localRotation}|{transform.localScale}";

        return EditorJsonUtility.ToJson(component);
    }

    /// <summary>복사한 값 중 기준 씬 오브젝트를 가리키는 연결을 target 쪽 짝으로 바꾼다 (짝이 없으면 비운다)</summary>
    private static void Remap(Component component, Dictionary<Object, Object> map, Scene sourceScene)
    {
        if (component is Transform)
            return;

        SerializedObject so = new SerializedObject(component);
        SerializedProperty property = so.GetIterator();
        bool modified = false;
        while (property.Next(true))
        {
            if (property.propertyType != SerializedPropertyType.ObjectReference)
                continue;

            Object value = property.objectReferenceValue;
            if (value == null)
                continue;

            if (map.TryGetValue(value, out Object replacement))
            {
                if (replacement != value)
                {
                    property.objectReferenceValue = replacement;
                    modified = true;
                }
            }
            else if (!EditorUtility.IsPersistent(value) && IsInScene(value, sourceScene))
            {
                Debug.LogWarning($"[EscSaveUnify_JCY] '{component.name}' 의 {component.GetType().Name}.{property.propertyPath} 가 Esc창 밖의 기준 씬 오브젝트 '{value.name}' 를 가리켜 비웠습니다.", component);
                property.objectReferenceValue = null;
                modified = true;
            }
        }

        if (modified)
            so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static bool IsInScene(Object value, Scene scene)
    {
        if (value is GameObject go)
            return go.scene == scene;
        if (value is Component c)
            return c.gameObject.scene == scene;
        return false;
    }

    // ───────── 기록 ─────────

    private void AddLog(string message, bool warning = false)
    {
        log.Add((warning ? "⚠ " : "") + message);
        if (warning)
            Debug.LogWarning("[EscSaveUnify_JCY] " + message);
        else
            Debug.Log("[EscSaveUnify_JCY] " + message);
        Repaint();
    }
}

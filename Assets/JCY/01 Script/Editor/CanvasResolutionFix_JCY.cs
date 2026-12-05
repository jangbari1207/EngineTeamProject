using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Tools > JCY > 캔버스 해상도 1920x1080 맞추기
// 지금 열린 씬의 최상위 Canvas(Screen Space) 중 Canvas Scaler 가
// "Scale With Screen Size + 1920x1080" 이 아닌 것을 찾아 그렇게 맞춘다.
//  - UI Scale Mode 가 Constant Pixel Size 등이면 Scale With Screen Size 로 바꾼다.
//  - Reference Resolution 을 1920x1080 으로 바꾼다.
//  - Screen Match Mode 는 Match Width Or Height, Match 는 원래 Scale With Screen Size 였으면 그대로, 아니면 0.5.
//  - Canvas Scaler 가 아예 없으면 붙인다.
// World Space 캔버스와 다른 Canvas 안에 들어 있는 하위 Canvas 는 Scaler 가 적용되지 않으므로 건너뛴다.
// 실행 전에 바뀔 목록을 보여 주고 확인을 받는다. Ctrl+Z 로 한 번에 되돌릴 수 있다.
public static class CanvasResolutionFix_JCY
{
    private static readonly Vector2 TargetResolution = new Vector2(1920f, 1080f);
    private const float DefaultMatch = 0.5f;
    private const string Title = "캔버스 해상도 1920x1080 맞추기";

    [MenuItem("Tools/JCY/캔버스 해상도 1920x1080 맞추기")]
    private static void Fix()
    {
        var targets = new List<Canvas>();
        foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (EditorUtility.IsPersistent(canvas)) continue;              // 프로젝트 에셋(프리팹 원본)은 제외
            if (!IsRootCanvas(canvas)) continue;                           // 하위 Canvas 는 Scaler 가 안 먹음
            if (canvas.renderMode == RenderMode.WorldSpace) continue;      // 월드 캔버스는 해상도 개념 없음
            if (IsAlreadyOk(canvas.GetComponent<CanvasScaler>())) continue;
            targets.Add(canvas);
        }

        if (targets.Count == 0)
        {
            EditorUtility.DisplayDialog(Title, "모든 캔버스가 이미 1920x1080 (Scale With Screen Size) 입니다.", "확인");
            return;
        }

        var list = new StringBuilder();
        foreach (Canvas canvas in targets)
            list.AppendLine($"{GetPath(canvas.transform)} : {Describe(canvas.GetComponent<CanvasScaler>())}");

        bool ok = EditorUtility.DisplayDialog(Title,
            $"아래 {targets.Count}개 캔버스를 Scale With Screen Size / 1920x1080 으로 바꿉니다.\n\n{list}",
            "바꾸기", "취소");
        if (!ok) return;

        Undo.SetCurrentGroupName(Title);
        int group = Undo.GetCurrentGroup();

        foreach (Canvas canvas in targets)
        {
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            bool wasScaleWithScreen = false;
            if (scaler == null)
                scaler = Undo.AddComponent<CanvasScaler>(canvas.gameObject);
            else
            {
                wasScaleWithScreen = scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize;
                Undo.RecordObject(scaler, Title);
            }

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = TargetResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            if (!wasScaleWithScreen) scaler.matchWidthOrHeight = DefaultMatch;

            PrefabUtility.RecordPrefabInstancePropertyModifications(scaler);
            EditorUtility.SetDirty(scaler);
            EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        }

        Undo.CollapseUndoOperations(group);
        Debug.Log($"[{Title}] {targets.Count}개 캔버스를 바꿨습니다.\n{list}");
    }

    private static bool IsRootCanvas(Canvas canvas)
    {
        Transform parent = canvas.transform.parent;
        return parent == null || parent.GetComponentInParent<Canvas>(true) == null;
    }

    private static bool IsAlreadyOk(CanvasScaler scaler)
    {
        return scaler != null
            && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize
            && scaler.referenceResolution == TargetResolution;
    }

    private static string Describe(CanvasScaler scaler)
    {
        if (scaler == null) return "Canvas Scaler 없음";
        if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize) return scaler.uiScaleMode.ToString();
        return $"{scaler.referenceResolution.x}x{scaler.referenceResolution.y}";
    }

    private static string GetPath(Transform t)
    {
        string path = t.name;
        while (t.parent != null)
        {
            t = t.parent;
            path = t.name + "/" + path;
        }
        return path;
    }
}

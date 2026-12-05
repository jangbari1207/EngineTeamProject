using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Tools > JCY > 노란 라이트 반경 3 줄이기
// 지금 열린 씬에서 색이 노란 계열이고 Outer Radius 가 10 이상인 Spot(Point) Light2D 를 찾아
// Outer Radius 를 3 줄인다. 실행 전에 바뀔 라이트 목록을 보여 주고 확인을 받는다.
// Ctrl+Z 로 한 번에 되돌릴 수 있다. 실행할 때마다 다시 3 씩 줄어드니 한 번만 누를 것.
public static class YellowLightRadiusTrim_JCY
{
    private const float MinOuterRadius = 10f;
    private const float TrimAmount = 3f;

    [MenuItem("Tools/JCY/노란 라이트 반경 3 줄이기")]
    private static void Trim()
    {
        var targets = new List<Light2D>();
        foreach (Light2D light in Object.FindObjectsByType<Light2D>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (EditorUtility.IsPersistent(light)) continue; // 프로젝트 에셋(프리팹 원본)은 제외
            if (light.lightType != Light2D.LightType.Point) continue; // Inspector 의 "Spot"
            if (light.pointLightOuterRadius < MinOuterRadius) continue;
            if (!IsYellow(light.color)) continue;
            targets.Add(light);
        }

        if (targets.Count == 0)
        {
            EditorUtility.DisplayDialog("노란 라이트 반경 줄이기", $"색이 노란 계열이고 Outer 가 {MinOuterRadius} 이상인 라이트가 없습니다.", "확인");
            return;
        }

        var list = new StringBuilder();
        foreach (Light2D light in targets)
        {
            float after = Mathf.Max(0f, light.pointLightOuterRadius - TrimAmount);
            list.AppendLine($"{GetPath(light.transform)} : {light.pointLightOuterRadius} → {after}");
        }

        if (!EditorUtility.DisplayDialog("노란 라이트 반경 줄이기",
                $"아래 {targets.Count}개 라이트의 Outer Radius 를 {TrimAmount} 줄입니다.\n\n{list}",
                "줄이기", "취소"))
            return;

        Undo.SetCurrentGroupName("노란 라이트 반경 3 줄이기");
        int group = Undo.GetCurrentGroup();
        foreach (Light2D light in targets)
        {
            Undo.RecordObject(light, "노란 라이트 반경 3 줄이기");
            float outer = Mathf.Max(0f, light.pointLightOuterRadius - TrimAmount);
            light.pointLightOuterRadius = outer;
            if (light.pointLightInnerRadius > outer)
                light.pointLightInnerRadius = outer;
            PrefabUtility.RecordPrefabInstancePropertyModifications(light);
        }
        Undo.CollapseUndoOperations(group);

        Debug.Log($"[YellowLightRadiusTrim] {targets.Count}개 라이트의 Outer Radius 를 {TrimAmount} 줄였습니다. 씬을 저장하세요.\n{list}");
    }

    // 노란 계열: 색상(Hue) 30°~75°, 채도 0.2 이상, 너무 어둡지 않은 색
    private static bool IsYellow(Color color)
    {
        Color.RGBToHSV(color, out float h, out float s, out float v);
        float hue = h * 360f;
        return hue >= 30f && hue <= 75f && s >= 0.2f && v >= 0.3f;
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

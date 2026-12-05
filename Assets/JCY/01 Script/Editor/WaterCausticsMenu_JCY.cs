using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Tools > JCY > 수조 카스틱 빛 추가
// - Hierarchy 에서 기존 수조 Light2D(또는 아무 오브젝트)를 선택하고 실행하면
//   그 자식으로 "WaterCaustics" 를 만든다. (Light2D Sprite 타입 + WaterCaustics_JCY)
// - 선택한 오브젝트에 Light2D 가 있으면 Target Sorting Layers / Blend Style 을 그대로 따라간다.
// - 기존 Light2D 와 LightShimmer_JCY 는 건드리지 않는다.
public static class WaterCausticsMenu_JCY
{
    private const int PixelsPerUnit = 16;

    [MenuItem("Tools/JCY/수조 카스틱 빛 추가")]
    private static void AddCaustics()
    {
        Transform selected = Selection.activeTransform;

        var go = new GameObject("WaterCaustics");
        Undo.RegisterCreatedObjectUndo(go, "수조 카스틱 빛 추가");

        Vector3 position;
        if (selected != null)
        {
            Undo.SetTransformParent(go.transform, selected, "수조 카스틱 빛 추가");
            position = selected.position;
        }
        else
        {
            SceneView view = SceneView.lastActiveSceneView;
            position = view != null ? view.pivot : Vector3.zero;
        }

        // 도트 격자에 맞춰 위치를 끊는다 (무늬 픽셀이 타일 픽셀과 줄이 맞게)
        position.x = Mathf.Round(position.x * PixelsPerUnit) / PixelsPerUnit;
        position.y = Mathf.Round(position.y * PixelsPerUnit) / PixelsPerUnit;
        position.z = 0f;
        go.transform.position = position;
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        var light = go.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Sprite;
        light.color = new Color(0.5f, 0.92f, 1f, 1f);
        light.intensity = 0.9f;
        light.overlapOperation = Light2D.OverlapOperation.Additive;
        light.shadowsEnabled = false;

        Light2D source = selected != null ? selected.GetComponentInParent<Light2D>() : null;
        if (source != null && source != light)
        {
            light.blendStyleIndex = source.blendStyleIndex;
            if (source.targetSortingLayers != null && source.targetSortingLayers.Length > 0)
                light.targetSortingLayers = source.targetSortingLayers;
            light.lightOrder = source.lightOrder + 1;
        }

        // 따라갈 라이트가 없으면 모든 Sorting Layer 에 빛을 준다
        if (light.targetSortingLayers == null || light.targetSortingLayers.Length == 0)
        {
            SortingLayer[] layers = SortingLayer.layers;
            var ids = new int[layers.Length];
            for (int i = 0; i < layers.Length; i++)
                ids[i] = layers[i].id;
            light.targetSortingLayers = ids;
        }

        go.AddComponent<WaterCaustics_JCY>();

        Selection.activeGameObject = go;
        EditorGUIUtility.PingObject(go);
        Debug.Log("[WaterCaustics] 수조 카스틱 빛을 추가했습니다. WaterCaustics_JCY 의 Area Size 로 영역을, Light2D 의 Color / Intensity 로 색과 세기를 맞추세요.", go);
    }
}

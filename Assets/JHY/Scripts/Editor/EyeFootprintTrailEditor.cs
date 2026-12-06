using UnityEditor;
using UnityEngine;

// EyeFootprintTrail 을 선택하면 Scene 뷰에서 점을 마우스로 끌어 옮길 수 있다.
// 점 옆 숫자는 "구간-점" 번호 (Inspector 의 Segments 순서와 같음).
[CustomEditor(typeof(EyeFootprintTrail))]
public class EyeFootprintTrailEditor : Editor
{
    private void OnSceneGUI()
    {
        serializedObject.Update();
        SerializedProperty segments = serializedObject.FindProperty("segments");
        if (segments == null)
            return;

        Handles.color = Color.yellow;
        for (int i = 0; i < segments.arraySize; i++)
        {
            SerializedProperty points = segments.GetArrayElementAtIndex(i).FindPropertyRelative("points");
            for (int j = 0; j < points.arraySize; j++)
            {
                SerializedProperty point = points.GetArrayElementAtIndex(j);
                Vector3 pos = point.vector2Value;
                float size = HandleUtility.GetHandleSize(pos) * 0.08f;

                EditorGUI.BeginChangeCheck();
                Vector3 moved = Handles.FreeMoveHandle(pos, size, Vector3.zero, Handles.DotHandleCap);
                if (EditorGUI.EndChangeCheck())
                    point.vector2Value = new Vector2(Mathf.Round(moved.x * 10f) / 10f, Mathf.Round(moved.y * 10f) / 10f);

                Handles.Label(pos + Vector3.up * size * 3f, $"{i}-{j}");
            }
        }

        serializedObject.ApplyModifiedProperties();
    }
}

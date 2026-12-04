using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

// Unity 메뉴: Tools > Enemy Route Editor
//
// 씬 뷰에서 마우스로 찍어서 적의 이동 경로(Transform[])를 만드는 툴.
//  - 광란형(FrenzyEnemy.patrolPoints), 투명 적(InvisibleEnemy.routePoints),
//    방(Room.appearPoints / Room.frenzyPoints) 전부 같은 방식으로 편집된다.
//  - 찍은 점은 대상 오브젝트 밑에 자식 GameObject로 생성되고 배열에 순서대로 들어간다.
//    => 기존 런타임 코드는 하나도 안 바꿔도 그대로 동작한다.
//  - 모든 조작은 Ctrl+Z로 되돌릴 수 있다.
//
// 조작법
//  빈 곳 클릭        : 마지막에 점 추가
//  점 클릭           : 그 점 선택
//  Shift + 빈 곳 클릭 : 선택한 점 "다음"에 끼워넣기
//  Alt + 점 클릭      : 그 점 삭제
//  선택된 점은 핸들을 드래그해서 옮길 수 있다
public class EnemyRouteEditor : EditorWindow
{
    private const float PointRadius = 0.18f;   // 점 표시 크기(월드 단위)
    private const float PickRadius = 0.28f;    // 클릭 인식 범위(월드 단위)

    private Component _target;
    private string[] _fieldNames = new string[0];
    private int _fieldIndex;
    private bool _editing;
    private bool _snapToCell = false;   // 기본: 클릭한 위치 그대로 (켜면 칸 중앙 스냅)
    private bool _loopPreview = true;
    private int _selected = -1;
    private Tilemap _snapMap;
    private Vector2 _scroll;

    [MenuItem("Tools/Enemy Route Editor")]
    private static void Open()
    {
        EnemyRouteEditor win = GetWindow<EnemyRouteEditor>();
        win.titleContent = new GUIContent("Route Editor");
        win.minSize = new Vector2(280f, 320f);
        win.Show();
    }

    private void OnEnable()
    {
        SceneView.duringSceneGui += OnSceneGUI;
        Selection.selectionChanged += OnSelectionChanged;
        OnSelectionChanged();
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
        Selection.selectionChanged -= OnSelectionChanged;
    }

    // ───────────────────────────── 대상 찾기 ─────────────────────────────

    private void OnSelectionChanged()
    {
        GameObject go = Selection.activeGameObject;
        if (go == null) return;

        // 선택한 오브젝트(또는 부모)에서 Transform[] 필드를 가진 컴포넌트를 찾는다.
        Component found = FindRouteComponent(go);
        if (found == null && go.transform.parent != null)
            found = FindRouteComponent(go.transform.parent.gameObject);

        if (found != null && found != _target)
        {
            _target = found;
            _fieldNames = GetTransformArrayFields(found);
            _fieldIndex = 0;
            _selected = -1;
            _snapMap = FindSnapMap(found);
        }
        Repaint();
    }

    private static Component FindRouteComponent(GameObject go)
    {
        foreach (Component c in go.GetComponents<Component>())
        {
            if (c == null) continue;
            if (GetTransformArrayFields(c).Length > 0) return c;
        }
        return null;
    }

    private static string[] GetTransformArrayFields(Component c)
    {
        List<string> names = new List<string>();
        SerializedObject so = new SerializedObject(c);
        SerializedProperty it = so.GetIterator();
        bool enter = true;
        while (it.NextVisible(enter))
        {
            enter = false;
            if (!it.isArray || it.propertyType == SerializedPropertyType.String) continue;

            // 배열 요소가 Transform인지 확인 (빈 배열이면 이름으로 추정)
            if (it.arraySize > 0)
            {
                SerializedProperty e = it.GetArrayElementAtIndex(0);
                if (e.propertyType != SerializedPropertyType.ObjectReference) continue;
                if (e.objectReferenceValue != null && !(e.objectReferenceValue is Transform)) continue;
            }
            else
            {
                string lower = it.name.ToLower();
                if (!lower.Contains("point") && !lower.Contains("route") && !lower.Contains("path")) continue;
            }
            names.Add(it.name);
        }
        return names.ToArray();
    }

    private static Tilemap FindSnapMap(Component c)
    {
        // AbstractEnemy.wallMap 을 쓰면 적이 실제로 걷는 격자와 정확히 맞는다.
        SerializedProperty p = new SerializedObject(c).FindProperty("wallMap");
        if (p != null && p.propertyType == SerializedPropertyType.ObjectReference)
        {
            Tilemap map = p.objectReferenceValue as Tilemap;
            if (map != null) return map;
        }
        return Object.FindFirstObjectByType<Tilemap>();
    }

    // ───────────────────────────── 창 UI ─────────────────────────────

    private void OnGUI()
    {
        _scroll = EditorGUILayout.BeginScrollView(_scroll);

        EditorGUILayout.HelpBox(
            "1) 적(또는 방)을 선택\n2) 편집할 배열 고르기\n3) [경로 찍기 시작] 누르고 씬 뷰 클릭",
            MessageType.None);

        _target = (Component)EditorGUILayout.ObjectField("대상", _target, typeof(Component), true);

        if (_target == null)
        {
            EditorGUILayout.LabelField("FrenzyEnemy / InvisibleEnemy / Room 을 선택하세요.");
            EditorGUILayout.EndScrollView();
            return;
        }

        if (_fieldNames.Length == 0) _fieldNames = GetTransformArrayFields(_target);
        if (_fieldNames.Length == 0)
        {
            EditorGUILayout.HelpBox("이 컴포넌트에는 Transform[] 경로 배열이 없습니다.", MessageType.Warning);
            EditorGUILayout.EndScrollView();
            return;
        }

        _fieldIndex = EditorGUILayout.Popup("경로 배열", Mathf.Clamp(_fieldIndex, 0, _fieldNames.Length - 1), _fieldNames);

        EditorGUILayout.Space();
        _snapMap = (Tilemap)EditorGUILayout.ObjectField("격자(스냅용)", _snapMap, typeof(Tilemap), true);
        _snapToCell = EditorGUILayout.Toggle("칸 중앙으로 스냅", _snapToCell);
        _loopPreview = EditorGUILayout.Toggle("마지막→처음 선 보기", _loopPreview);

        EditorGUILayout.Space();
        GUI.backgroundColor = _editing ? new Color(1f, 0.5f, 0.5f) : Color.white;
        if (GUILayout.Button(_editing ? "편집 끝내기" : "경로 찍기 시작", GUILayout.Height(30f)))
        {
            _editing = !_editing;
            SceneView.RepaintAll();
        }
        GUI.backgroundColor = Color.white;

        if (_editing)
        {
            EditorGUILayout.HelpBox(
                "빈 곳 클릭 = 뒤에 추가\n점 클릭 = 선택\nShift+클릭 = 선택한 점 다음에 끼워넣기\nAlt+점 클릭 = 삭제",
                MessageType.Info);
        }

        SerializedObject so = new SerializedObject(_target);
        SerializedProperty arr = so.FindProperty(_fieldNames[Mathf.Clamp(_fieldIndex, 0, _fieldNames.Length - 1)]);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("점 개수: " + (arr != null ? arr.arraySize : 0));

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("순서 뒤집기")) ReverseAll(so, arr);
        if (GUILayout.Button("전부 지우기")) ClearAll(so, arr);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("칸 중앙으로 정렬")) SnapAll(so, arr);
        if (GUILayout.Button("벽 겹침 검사")) CheckWalls(arr);
        EditorGUILayout.EndHorizontal();

        // 점 목록 (선택/삭제/순서 바꾸기)
        if (arr != null)
        {
            EditorGUILayout.Space();
            for (int i = 0; i < arr.arraySize; i++)
            {
                Transform t = arr.GetArrayElementAtIndex(i).objectReferenceValue as Transform;
                EditorGUILayout.BeginHorizontal();
                bool on = GUILayout.Toggle(_selected == i, i.ToString(), "Button", GUILayout.Width(28f));
                if (on && _selected != i)
                {
                    _selected = i;
                    if (t != null) SceneView.lastActiveSceneView?.LookAt(t.position);
                    SceneView.RepaintAll();
                }
                EditorGUILayout.LabelField(t != null ? t.name + "  " + ((Vector2)t.position).ToString("F2") : "<없음>");
                if (GUILayout.Button("▲", GUILayout.Width(24f)) && i > 0) Swap(so, arr, i, i - 1);
                if (GUILayout.Button("▼", GUILayout.Width(24f)) && i < arr.arraySize - 1) Swap(so, arr, i, i + 1);
                if (GUILayout.Button("X", GUILayout.Width(24f))) { RemoveAt(so, arr, i); break; }
                EditorGUILayout.EndHorizontal();
            }
        }

        EditorGUILayout.EndScrollView();
    }

    // ───────────────────────────── 씬 뷰 ─────────────────────────────

    private void OnSceneGUI(SceneView view)
    {
        if (_target == null || _fieldNames.Length == 0) return;

        SerializedObject so = new SerializedObject(_target);
        SerializedProperty arr = so.FindProperty(_fieldNames[Mathf.Clamp(_fieldIndex, 0, _fieldNames.Length - 1)]);
        if (arr == null) return;

        DrawRoute(arr);

        if (!_editing) return;

        // 선택된 점은 드래그로 옮길 수 있다
        if (_selected >= 0 && _selected < arr.arraySize)
        {
            Transform sel = arr.GetArrayElementAtIndex(_selected).objectReferenceValue as Transform;
            if (sel != null)
            {
                EditorGUI.BeginChangeCheck();
                Vector3 moved = Handles.PositionHandle(sel.position, Quaternion.identity);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(sel, "Move Route Point");
                    sel.position = Snap(moved);
                }
            }
        }

        Event e = Event.current;
        if (e.type != EventType.MouseDown || e.button != 0) return;

        Vector3 world = ScreenToWorld(e.mousePosition);
        int hit = FindNearPoint(arr, world);

        if (e.alt)
        {
            if (hit >= 0)
            {
                RemoveAt(so, arr, hit);
                e.Use();
            }
            return;   // Alt 드래그는 카메라 회전이므로 그 외에는 건드리지 않는다
        }

        if (hit >= 0)
        {
            _selected = hit;
            Repaint();
            e.Use();
            return;
        }

        int insertAt = (e.shift && _selected >= 0) ? _selected + 1 : arr.arraySize;
        InsertPoint(so, arr, insertAt, Snap(world));
        _selected = insertAt;
        Repaint();
        e.Use();
    }

    private void DrawRoute(SerializedProperty arr)
    {
        List<Vector3> pts = new List<Vector3>();
        for (int i = 0; i < arr.arraySize; i++)
        {
            Transform t = arr.GetArrayElementAtIndex(i).objectReferenceValue as Transform;
            if (t != null) pts.Add(t.position);
        }
        if (pts.Count == 0) return;

        Handles.color = _editing ? new Color(1f, 0.8f, 0.2f) : new Color(0.3f, 0.9f, 1f);
        for (int i = 0; i < pts.Count - 1; i++)
            Handles.DrawAAPolyLine(4f, pts[i], pts[i + 1]);

        if (_loopPreview && pts.Count > 1)
        {
            Handles.color = new Color(1f, 1f, 1f, 0.35f);
            Handles.DrawDottedLine(pts[pts.Count - 1], pts[0], 4f);
        }

        GUIStyle label = new GUIStyle(EditorStyles.boldLabel);
        label.normal.textColor = Color.white;

        for (int i = 0; i < pts.Count; i++)
        {
            Handles.color = (i == _selected) ? Color.red : (i == 0 ? Color.green : new Color(1f, 0.6f, 0f));
            Handles.DrawSolidDisc(pts[i], Vector3.forward, PointRadius);
            Handles.Label(pts[i] + new Vector3(PointRadius, PointRadius, 0f), i.ToString(), label);
        }
    }

    private static Vector3 ScreenToWorld(Vector2 mouse)
    {
        Ray ray = HandleUtility.GUIPointToWorldRay(mouse);
        // z = 0 평면과의 교점 (2D 게임 기준)
        if (Mathf.Abs(ray.direction.z) > 0.0001f)
        {
            float t = -ray.origin.z / ray.direction.z;
            Vector3 p = ray.origin + ray.direction * t;
            return new Vector3(p.x, p.y, 0f);
        }
        return new Vector3(ray.origin.x, ray.origin.y, 0f);
    }

    private int FindNearPoint(SerializedProperty arr, Vector3 world)
    {
        float best = PickRadius;
        int found = -1;
        for (int i = 0; i < arr.arraySize; i++)
        {
            Transform t = arr.GetArrayElementAtIndex(i).objectReferenceValue as Transform;
            if (t == null) continue;
            float d = Vector2.Distance(t.position, world);
            if (d <= best)
            {
                best = d;
                found = i;
            }
        }
        return found;
    }

    private Vector3 Snap(Vector3 world)
    {
        if (!_snapToCell || _snapMap == null) return new Vector3(world.x, world.y, 0f);
        Vector3Int cell = _snapMap.WorldToCell(world);
        Vector3 c = _snapMap.GetCellCenterWorld(cell);
        return new Vector3(c.x, c.y, 0f);
    }

    // ───────────────────────────── 배열 조작 ─────────────────────────────

    private Transform GetContainer(string fieldName)
    {
        string name = "Route_" + fieldName;
        Transform found = _target.transform.Find(name);
        if (found != null) return found;

        GameObject go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Create Route Container");
        Undo.SetTransformParent(go.transform, _target.transform, "Parent Route Container");
        go.transform.position = _target.transform.position;
        return go.transform;
    }

    private void InsertPoint(SerializedObject so, SerializedProperty arr, int index, Vector3 pos)
    {
        string field = _fieldNames[Mathf.Clamp(_fieldIndex, 0, _fieldNames.Length - 1)];
        Transform parent = GetContainer(field);

        GameObject go = new GameObject(field + "_" + arr.arraySize);
        Undo.RegisterCreatedObjectUndo(go, "Add Route Point");
        Undo.SetTransformParent(go.transform, parent, "Add Route Point");
        go.transform.position = pos;

        arr.InsertArrayElementAtIndex(Mathf.Clamp(index, 0, arr.arraySize));
        arr.GetArrayElementAtIndex(Mathf.Clamp(index, 0, arr.arraySize - 1)).objectReferenceValue = go.transform;
        so.ApplyModifiedProperties();

        Rename(so, arr);
        MarkDirty();
    }

    private void RemoveAt(SerializedObject so, SerializedProperty arr, int index)
    {
        if (index < 0 || index >= arr.arraySize) return;

        Transform t = arr.GetArrayElementAtIndex(index).objectReferenceValue as Transform;
        arr.DeleteArrayElementAtIndex(index);
        if (arr.arraySize > index && arr.GetArrayElementAtIndex(index).objectReferenceValue == (Object)t)
            arr.DeleteArrayElementAtIndex(index);   // 구버전 Unity에서 null만 남는 경우 대비
        so.ApplyModifiedProperties();

        if (t != null) Undo.DestroyObjectImmediate(t.gameObject);
        if (_selected >= arr.arraySize) _selected = arr.arraySize - 1;

        Rename(so, arr);
        MarkDirty();
    }

    private void Swap(SerializedObject so, SerializedProperty arr, int a, int b)
    {
        arr.MoveArrayElement(a, b);
        so.ApplyModifiedProperties();
        _selected = b;
        Rename(so, arr);
        MarkDirty();
    }

    private void ReverseAll(SerializedObject so, SerializedProperty arr)
    {
        List<Object> list = new List<Object>();
        for (int i = 0; i < arr.arraySize; i++)
            list.Add(arr.GetArrayElementAtIndex(i).objectReferenceValue);
        list.Reverse();
        for (int i = 0; i < arr.arraySize; i++)
            arr.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
        so.ApplyModifiedProperties();
        Rename(so, arr);
        MarkDirty();
    }

    private void ClearAll(SerializedObject so, SerializedProperty arr)
    {
        if (!EditorUtility.DisplayDialog("경로 삭제", "이 경로의 점을 모두 지웁니다.", "지우기", "취소")) return;

        List<GameObject> kill = new List<GameObject>();
        for (int i = 0; i < arr.arraySize; i++)
        {
            Transform t = arr.GetArrayElementAtIndex(i).objectReferenceValue as Transform;
            if (t != null) kill.Add(t.gameObject);
        }
        arr.ClearArray();
        so.ApplyModifiedProperties();

        foreach (GameObject g in kill) Undo.DestroyObjectImmediate(g);
        _selected = -1;
        MarkDirty();
    }

    private void SnapAll(SerializedObject so, SerializedProperty arr)
    {
        for (int i = 0; i < arr.arraySize; i++)
        {
            Transform t = arr.GetArrayElementAtIndex(i).objectReferenceValue as Transform;
            if (t == null) continue;
            Undo.RecordObject(t, "Snap Route Points");
            t.position = Snap(t.position);
        }
        MarkDirty();
    }

    private void CheckWalls(SerializedProperty arr)
    {
        if (_snapMap == null)
        {
            Debug.LogWarning("[RouteEditor] 격자(Tilemap)가 비어 있어 검사할 수 없습니다.");
            return;
        }

        int bad = 0;
        for (int i = 0; i < arr.arraySize; i++)
        {
            Transform t = arr.GetArrayElementAtIndex(i).objectReferenceValue as Transform;
            if (t == null)
            {
                Debug.LogWarning("[RouteEditor] " + i + "번 점이 비어 있습니다.");
                bad++;
                continue;
            }
            if (_snapMap.HasTile(_snapMap.WorldToCell(t.position)))
            {
                Debug.LogWarning("[RouteEditor] " + i + "번 점이 벽 위에 있습니다: " + t.name, t.gameObject);
                bad++;
            }
        }
        Debug.Log(bad == 0 ? "[RouteEditor] 문제 없음 (" + arr.arraySize + "개)" : "[RouteEditor] 문제 " + bad + "건");
    }

    private void Rename(SerializedObject so, SerializedProperty arr)
    {
        string field = _fieldNames[Mathf.Clamp(_fieldIndex, 0, _fieldNames.Length - 1)];
        for (int i = 0; i < arr.arraySize; i++)
        {
            Transform t = arr.GetArrayElementAtIndex(i).objectReferenceValue as Transform;
            if (t == null) continue;
            string want = field + "_" + i;
            if (t.name == want) continue;
            Undo.RecordObject(t.gameObject, "Rename Route Point");
            t.gameObject.name = want;
        }
    }

    private void MarkDirty()
    {
        EditorUtility.SetDirty(_target);
        SceneView.RepaintAll();
        Repaint();
    }
}

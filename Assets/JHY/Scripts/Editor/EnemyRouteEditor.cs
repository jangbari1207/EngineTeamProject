using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

// Unity 메뉴: Tools > Enemy Route Editor
//
// 씬 뷰에서 마우스로 찍어서 적의 이동 경로(Transform[])를 만드는 툴.
//  - 광란형(FrenzyEnemy.patrolPoints), 투명 적(InvisibleEnemy.routePoints),
//    방(Room.appearPoints / Room.frenzyPoints) 전부 같은 방식으로 편집된다.
//  - 방에는 투명적 경로와 광란형 경로를 각각 여러 개 둘 수 있다.
//    [+ 투명적 경로 추가] / [+ 광란형 경로 추가] 버튼으로 하나씩 늘린다.
//    경로 #0, #1, #2... 는 routeSlot 이 같은 적이 맡는다. (부족하면 버튼 한 번으로 복제)
//  - 찍은 점은 대상 오브젝트 밑에 자식 GameObject로 생성되고 배열에 순서대로 들어간다.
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

    // 편집 가능한 경로 하나 (어떤 컴포넌트의 어떤 배열인지)
    private enum RouteKind { None, Invisible, Frenzy }

    private class Entry
    {
        public Component comp;
        public string field;
        public string label;
        public RouteKind kind = RouteKind.None;   // 방의 적 경로면 종류
        public int slot = -1;                     // 방의 적 경로면 번호, 아니면 -1
    }

    private static readonly Color[] FrenzyColors =
    {
        new Color(1f, 0.35f, 0.3f), new Color(1f, 0.55f, 0.2f), new Color(0.9f, 0.25f, 0.6f),
        new Color(0.8f, 0.4f, 0.2f), new Color(1f, 0.7f, 0.5f), new Color(0.7f, 0.2f, 0.2f),
    };

    private static bool IsRouteComp(Component c)
    {
        return c is InvisibleRoute || c is FrenzyRoute;
    }

    private static string KindName(RouteKind k)
    {
        return k == RouteKind.Frenzy ? "광란형" : "투명적";
    }

    private static Color KindColor(RouteKind k, int slot)
    {
        Color[] set = k == RouteKind.Frenzy ? FrenzyColors : SlotColors;
        return set[Mathf.Max(slot, 0) % set.Length];
    }

    private static readonly Color[] SlotColors =
    {
        new Color(0.3f, 0.9f, 1f), new Color(1f, 0.4f, 0.8f), new Color(0.5f, 1f, 0.4f),
        new Color(1f, 0.6f, 0.2f), new Color(0.7f, 0.6f, 1f), new Color(1f, 1f, 0.4f),
    };

    private readonly List<Entry> _entries = new List<Entry>();
    private int _entryIndex;
    private Room _room;                 // 선택한 오브젝트가 속한 방 (없으면 null)
    private Component _owner;           // 방이 아닐 때의 대상 컴포넌트
    private bool _editing;
    private bool _snapToCell = false;   // 기본: 클릭한 위치 그대로 (켜면 칸 중앙 스냅)
    private bool _loopPreview = true;
    private bool _showOtherRoutes = true;
    private int _selected = -1;
    private Tilemap _snapMap;
    private Vector2 _scroll;
    private bool _suppressSelection;

    private Entry Cur
    {
        get { return (_entryIndex >= 0 && _entryIndex < _entries.Count) ? _entries[_entryIndex] : null; }
    }
    private Component Target { get { return Cur != null ? Cur.comp : null; } }
    private string CurField { get { return Cur != null ? Cur.field : null; } }

    [MenuItem("Tools/Enemy Route Editor")]
    private static void Open()
    {
        EnemyRouteEditor win = GetWindow<EnemyRouteEditor>();
        win.titleContent = new GUIContent("Route Editor");
        win.minSize = new Vector2(300f, 360f);
        win.Show();
    }

    private void OnEnable()
    {
        SceneView.duringSceneGui += OnSceneGUI;
        Selection.selectionChanged += OnSelectionChanged;
        Undo.undoRedoPerformed += OnUndoRedo;
        OnSelectionChanged();
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
        Selection.selectionChanged -= OnSelectionChanged;
        Undo.undoRedoPerformed -= OnUndoRedo;
    }

    private void OnUndoRedo()
    {
        // 경로 추가/삭제를 되돌리면 목록을 다시 만든다
        Rebuild(_room, Target);
        Repaint();
        SceneView.RepaintAll();
    }

    // ───────────────────────────── 대상 찾기 ─────────────────────────────

    private void OnSelectionChanged()
    {
        if (_suppressSelection) return;

        GameObject go = Selection.activeGameObject;
        if (go == null) return;

        // 위로 올라가며 경로 배열을 가진 가장 가까운 컴포넌트를 찾는다 (점, 컨테이너를 선택해도 OK)
        Component direct = null;
        for (Transform t = go.transform; t != null && direct == null; t = t.parent)
            direct = FindRouteComponent(t.gameObject);

        Room room = go.GetComponentInParent<Room>();

        // 적 오브젝트는 방 안에 있더라도 자기 경로를 편집한다
        if (direct != null && !(direct is Room) && !IsRouteComp(direct)) room = null;

        if (room == null && direct == null) return;
        if (room == _room && room != null && (direct == null || direct == Target || direct is Room))
        {
            Repaint();
            return;   // 같은 방 안에서 점만 바꿔 선택한 경우: 현재 편집 대상을 유지
        }
        if (room == null && direct == Target)
        {
            Repaint();
            return;
        }

        Rebuild(room, direct);
        Repaint();
    }

    // 방의 투명적/광란형 경로를 번호 순서대로 목록에 넣는다 (기존 배열이 있으면 #0)
    private void AddEnemyEntries(Room room, RouteKind kind)
    {
        string legacy = kind == RouteKind.Frenzy ? "frenzyPoints" : "invisiblePoints";
        string name = KindName(kind);
        Transform[] old = kind == RouteKind.Frenzy ? room.frenzyPoints : room.invisiblePoints;

        int slot = 0;
        if (old != null && old.Length > 0)
        {
            _entries.Add(new Entry { comp = room, field = legacy, label = name + " 경로 #0 (기존 " + legacy + ")", kind = kind, slot = 0 });
            slot = 1;
        }

        if (kind == RouteKind.Frenzy)
        {
            foreach (FrenzyRoute r in room.GetComponentsInChildren<FrenzyRoute>())
            {
                _entries.Add(new Entry { comp = r, field = "routePoints", label = name + " 경로 #" + slot + "  (" + r.name + ")", kind = kind, slot = slot });
                slot++;
            }
        }
        else
        {
            foreach (InvisibleRoute r in room.GetComponentsInChildren<InvisibleRoute>())
            {
                _entries.Add(new Entry { comp = r, field = "routePoints", label = name + " 경로 #" + slot + "  (" + r.name + ")", kind = kind, slot = slot });
                slot++;
            }
        }
    }

    private void Rebuild(Room room, Component prefer)
    {
        Entry prev = Cur;
        _entries.Clear();
        _room = room;
        _owner = room != null ? null : prefer;

        if (room != null)
        {
            foreach (string f in GetTransformArrayFields(room))
            {
                if (f == "invisiblePoints" || f == "frenzyPoints") continue;   // 아래에서 적 경로로 따로 넣는다
                _entries.Add(new Entry { comp = room, field = f, label = f });
            }

            AddEnemyEntries(room, RouteKind.Invisible);
            AddEnemyEntries(room, RouteKind.Frenzy);
        }
        else if (prefer != null)
        {
            foreach (string f in GetTransformArrayFields(prefer))
                _entries.Add(new Entry { comp = prefer, field = f, label = f });
        }

        // 어느 경로를 열지 고른다: 직접 선택한 것 > 직전에 보던 것 > 0번
        int idx = -1;
        if (prefer != null && !(prefer is Room)) idx = _entries.FindIndex(e => e.comp == prefer);
        if (idx < 0 && prev != null) idx = _entries.FindIndex(e => e.comp == prev.comp && e.field == prev.field);
        int newIndex = Mathf.Max(idx, 0);

        if (prev == null || Cur == null || newIndex != _entryIndex || _entries.Count == 0 || _entries[newIndex].comp != prev.comp)
            _selected = -1;
        _entryIndex = newIndex;

        if (Target != null) _snapMap = FindSnapMap(Target);
        SceneView.RepaintAll();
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
        // 방/경로처럼 wallMap이 없으면 씬의 적이 쓰는 격자를 빌려 온다.
        AbstractEnemy anyEnemy = Object.FindFirstObjectByType<AbstractEnemy>(FindObjectsInactive.Include);
        if (anyEnemy != null && anyEnemy.wallMap != null) return anyEnemy.wallMap;
        return Object.FindFirstObjectByType<Tilemap>();
    }

    // ───────────────────────────── 창 UI ─────────────────────────────

    private void OnGUI()
    {
        _scroll = EditorGUILayout.BeginScrollView(_scroll);

        EditorGUILayout.HelpBox(
            "1) 적 또는 방을 선택\n2) 편집할 경로 고르기 (방은 [+ 투명적 경로 추가]로 여러 개)\n3) [경로 찍기 시작] 누르고 씬 뷰 클릭",
            MessageType.None);

        // 대상 직접 지정
        Component shown = _room != null ? (Component)_room : _owner;
        Component picked = (Component)EditorGUILayout.ObjectField("대상", shown, typeof(Component), true);
        if (picked != shown)
        {
            // GameObject를 끌어다 놓으면 Transform이 들어오므로, 경로 배열을 가진 컴포넌트로 바꿔 준다
            Component comp = picked;
            if (picked != null)
            {
                Component found = FindRouteComponent(picked.gameObject);
                if (found != null) comp = found;
            }
            Room r = null;
            if (comp is Room) r = (Room)comp;
            else if (IsRouteComp(comp)) r = comp.GetComponentInParent<Room>();
            Rebuild(r, comp);
            if (comp == null) _owner = null;
        }

        // 목록이 깨졌으면(Undo, 삭제 등) 다시 만든다
        if (_entries.Exists(e => e.comp == null)) Rebuild(_room, null);

        if (_room == null && _owner == null)
        {
            EditorGUILayout.LabelField("FrenzyEnemy / InvisibleEnemy / Room 을 선택하세요.");
            EditorGUILayout.EndScrollView();
            return;
        }

        if (_room != null)
        {
            DrawEnemySection(RouteKind.Invisible);
            DrawEnemySection(RouteKind.Frenzy);
        }

        if (_entries.Count == 0)
        {
            EditorGUILayout.HelpBox("이 대상에는 Transform[] 경로 배열이 없습니다.", MessageType.Warning);
            EditorGUILayout.EndScrollView();
            return;
        }

        EditorGUILayout.Space();
        string[] labels = _entries.ConvertAll(e => e.label).ToArray();
        int newIdx = EditorGUILayout.Popup("편집할 경로", Mathf.Clamp(_entryIndex, 0, labels.Length - 1), labels);
        if (newIdx != _entryIndex)
        {
            _entryIndex = newIdx;
            _selected = -1;
            _snapMap = FindSnapMap(Target);
            SceneView.RepaintAll();
        }

        if (IsRouteComp(Cur.comp))
        {
            if (GUILayout.Button("이 " + KindName(Cur.kind) + " 경로 삭제"))
            {
                DeleteRoute(Cur.comp);
                GUIUtility.ExitGUI();
            }
        }

        EditorGUILayout.Space();
        _snapMap = (Tilemap)EditorGUILayout.ObjectField("격자(스냅용)", _snapMap, typeof(Tilemap), true);
        _snapToCell = EditorGUILayout.Toggle("칸 중앙으로 스냅", _snapToCell);
        _loopPreview = EditorGUILayout.Toggle("마지막→처음 선 보기", _loopPreview);
        if (_room != null) _showOtherRoutes = EditorGUILayout.Toggle("다른 적 경로도 보기", _showOtherRoutes);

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

        SerializedObject so = new SerializedObject(Target);
        SerializedProperty arr = so.FindProperty(CurField);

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

    // 방을 골랐을 때: 적 종류별 경로 개수 / 추가 버튼 / 마리 수 검사
    private void DrawEnemySection(RouteKind kind)
    {
        string name = KindName(kind);
        EditorGUILayout.Space();
        EditorGUILayout.LabelField(name, EditorStyles.boldLabel);

        int routeCount = _entries.FindAll(e => e.kind == kind).Count;
        EditorGUILayout.LabelField("이 방의 " + name + " 경로: " + routeCount + "개");

        GUI.backgroundColor = kind == RouteKind.Frenzy ? new Color(1f, 0.7f, 0.6f) : new Color(0.6f, 1f, 0.6f);
        if (GUILayout.Button("+ " + name + " 경로 추가", GUILayout.Height(26f)))
        {
            AddRoute(kind);
            GUIUtility.ExitGUI();
        }
        GUI.backgroundColor = Color.white;

        if (routeCount == 0) return;

        // 경로 #0..#(n-1)을 맡을 적이 씬에 있는지 검사
        List<MonoBehaviour> all = FindAppearers(kind);
        HashSet<int> have = new HashSet<int>();
        foreach (MonoBehaviour a in all) have.Add(GetSlot(a));

        List<int> missing = new List<int>();
        for (int s = 0; s < routeCount; s++)
            if (!have.Contains(s)) missing.Add(s);

        string scriptName = kind == RouteKind.Frenzy ? "RoomAppear" : "InvisibleRoomAppear";

        if (missing.Count == 0)
        {
            EditorGUILayout.HelpBox(name + " " + routeCount + "마리가 이 방에 나옵니다.", MessageType.Info);
            return;
        }

        if (all.Count == 0)
        {
            EditorGUILayout.HelpBox("씬에 " + scriptName + "가 붙은 " + name + "가 없습니다. 먼저 하나 배치하세요.", MessageType.Warning);
            return;
        }

        EditorGUILayout.HelpBox("경로 #" + string.Join(", #", missing) + " 를 맡을 " + name + "가 없어서 그 경로는 비어 있게 됩니다.", MessageType.Warning);
        if (GUILayout.Button(name + " 복제해서 채우기 (" + missing.Count + "마리)", GUILayout.Height(24f)))
        {
            FillMissingEnemies(all[0], kind, missing);
            GUIUtility.ExitGUI();
        }
    }

    private static List<MonoBehaviour> FindAppearers(RouteKind kind)
    {
        List<MonoBehaviour> list = new List<MonoBehaviour>();
        if (kind == RouteKind.Frenzy)
        {
            foreach (RoomAppear a in Object.FindObjectsByType<RoomAppear>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                list.Add(a);
        }
        else
        {
            foreach (InvisibleRoomAppear a in Object.FindObjectsByType<InvisibleRoomAppear>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                list.Add(a);
        }
        return list;
    }

    private static int GetSlot(MonoBehaviour m)
    {
        if (m is RoomAppear) return ((RoomAppear)m).routeSlot;
        return ((InvisibleRoomAppear)m).routeSlot;
    }

    private static void SetSlot(MonoBehaviour m, int slot)
    {
        if (m is RoomAppear) ((RoomAppear)m).routeSlot = slot;
        else ((InvisibleRoomAppear)m).routeSlot = slot;
    }

    private void AddRoute(RouteKind kind)
    {
        if (_room == null) return;

        Component route;
        GameObject go;
        if (kind == RouteKind.Frenzy)
        {
            int n = _room.GetComponentsInChildren<FrenzyRoute>(true).Length;
            go = new GameObject("FrenzyRoute_" + n);
            Undo.RegisterCreatedObjectUndo(go, "Add Frenzy Route");
            Undo.SetTransformParent(go.transform, _room.transform, "Add Frenzy Route");
            route = Undo.AddComponent<FrenzyRoute>(go);
        }
        else
        {
            int n = _room.GetComponentsInChildren<InvisibleRoute>(true).Length;
            go = new GameObject("InvisibleRoute_" + n);
            Undo.RegisterCreatedObjectUndo(go, "Add Invisible Route");
            Undo.SetTransformParent(go.transform, _room.transform, "Add Invisible Route");
            route = Undo.AddComponent<InvisibleRoute>(go);
        }
        go.transform.localPosition = Vector3.zero;

        Rebuild(_room, route);
        _editing = true;   // 바로 찍을 수 있게
        EditorUtility.SetDirty(_room);
        Repaint();
    }

    private void DeleteRoute(Component route)
    {
        if (!EditorUtility.DisplayDialog("경로 삭제", route.name + " 와 그 점들을 모두 지웁니다.", "지우기", "취소")) return;

        Undo.DestroyObjectImmediate(route.gameObject);
        Rebuild(_room, null);
        if (_room != null) EditorUtility.SetDirty(_room);
        Repaint();
    }

    private void FillMissingEnemies(MonoBehaviour source, RouteKind kind, List<int> missing)
    {
        Object[] prevSelection = Selection.objects;
        Room keepRoom = _room;
        Component keepTarget = Target;

        _suppressSelection = true;
        try
        {
            foreach (int slot in missing)
            {
                // Ctrl+D 와 같은 복제 (프리팹 연결, 씬 참조 그대로 유지)
                Selection.activeGameObject = source.gameObject;
                Unsupported.DuplicateGameObjectsUsingPasteboard();
                GameObject dup = Selection.activeGameObject;

                if (dup == null || dup == source.gameObject)
                {
                    dup = Instantiate(source.gameObject, source.transform.parent);
                    Undo.RegisterCreatedObjectUndo(dup, "Duplicate Enemy");
                }

                MonoBehaviour a = kind == RouteKind.Frenzy
                    ? (MonoBehaviour)dup.GetComponent<RoomAppear>()
                    : dup.GetComponent<InvisibleRoomAppear>();
                Undo.RecordObject(a, "Set Route Slot");
                SetSlot(a, slot);
                PrefabUtility.RecordPrefabInstancePropertyModifications(a);

                Undo.RecordObject(dup, "Rename Enemy");
                dup.name = source.gameObject.name + "_Slot" + slot;
                EditorUtility.SetDirty(dup);
            }
        }
        finally
        {
            Selection.objects = prevSelection;
            _suppressSelection = false;
        }

        Rebuild(keepRoom, keepTarget);
        Debug.Log("[RouteEditor] " + KindName(kind) + " " + missing.Count + "마리를 복제했습니다. (routeSlot: " + string.Join(", ", missing) + ")");
        Repaint();
    }

    // ───────────────────────────── 씬 뷰 ─────────────────────────────

    private void OnSceneGUI(SceneView view)
    {
        if (Target == null || CurField == null) return;

        if (_room != null && _showOtherRoutes) DrawOtherRoutes();

        SerializedObject so = new SerializedObject(Target);
        SerializedProperty arr = so.FindProperty(CurField);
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

    // 지금 편집 중이 아닌 적 경로들을 흐리게 그린다 (겹치는지 보기 쉽게)
    private void DrawOtherRoutes()
    {
        GUIStyle label = new GUIStyle(EditorStyles.boldLabel);

        for (int k = 0; k < _entries.Count; k++)
        {
            Entry en = _entries[k];
            if (en.kind == RouteKind.None || k == _entryIndex || en.comp == null) continue;

            SerializedProperty arr = new SerializedObject(en.comp).FindProperty(en.field);
            if (arr == null) continue;

            List<Vector3> pts = new List<Vector3>();
            for (int i = 0; i < arr.arraySize; i++)
            {
                Transform t = arr.GetArrayElementAtIndex(i).objectReferenceValue as Transform;
                if (t != null) pts.Add(t.position);
            }
            if (pts.Count == 0) continue;

            Color c = KindColor(en.kind, en.slot);
            c.a = 0.4f;
            Handles.color = c;
            for (int i = 0; i < pts.Count - 1; i++)
                Handles.DrawAAPolyLine(3f, pts[i], pts[i + 1]);
            if (pts.Count > 1) Handles.DrawDottedLine(pts[pts.Count - 1], pts[0], 4f);
            foreach (Vector3 p in pts) Handles.DrawSolidDisc(p, Vector3.forward, PointRadius * 0.6f);

            label.normal.textColor = c;
            Handles.Label(pts[0] + new Vector3(0f, PointRadius * 2f, 0f), (en.kind == RouteKind.Frenzy ? "광란 #" : "투명 #") + en.slot, label);
        }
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

        Color baseColor = (Cur != null && Cur.kind != RouteKind.None) ? KindColor(Cur.kind, Cur.slot) : new Color(0.3f, 0.9f, 1f);
        Handles.color = _editing ? new Color(1f, 0.8f, 0.2f) : baseColor;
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
        Transform found = Target.transform.Find(name);
        if (found != null) return found;

        GameObject go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Create Route Container");
        Undo.SetTransformParent(go.transform, Target.transform, "Parent Route Container");
        go.transform.position = Target.transform.position;
        return go.transform;
    }

    private void InsertPoint(SerializedObject so, SerializedProperty arr, int index, Vector3 pos)
    {
        string field = CurField;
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

        // 기존 invisiblePoints를 비우면 번호가 당겨지므로 목록을 다시 만든다
        if (_room != null) Rebuild(_room, Target);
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
        string field = CurField;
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
        EditorUtility.SetDirty(Target);
        SceneView.RepaintAll();
        Repaint();
    }
}

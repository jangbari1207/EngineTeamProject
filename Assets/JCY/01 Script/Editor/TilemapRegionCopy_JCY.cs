using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Tools > JCY > 다른 씬 타일 영역 복사
// 다른 씬(기본: KHM 의 Second_Floor_tileArt)에 찍힌 타일 중 지정한 사각 영역만
// 지금 열린 씬의 같은 이름 타일맵(Back, Wall, WallTile (1), ObjTile 등)에 그대로 덮어쓴다.
// 영역은 Tile Palette 의 Select 도구로 씬에서 드래그한 범위를 가져오거나 숫자로 직접 넣는다.
// 원본 씬은 잠깐 추가로 열었다가 저장하지 않고 닫는다. 대상 씬은 저장하지 않으니 확인 후 Ctrl+S.
// Ctrl+Z 로 한 번에 되돌릴 수 있다.
public class TilemapRegionCopy_JCY : EditorWindow
{
    private const string DefaultSourcePath = "Assets/KHM/Scene/Second_Floor_tileArt.unity";

    [SerializeField] private SceneAsset sourceScene;
    // 칸 좌표, 양 끝 포함. 기본값은 2층 서재·파란 복도·중앙 홀 묶음
    // (아래쪽 x 68~83, y -25~-13 의 JCY 방과 위쪽 좁은 방은 건드리지 않는 범위)
    [SerializeField] private Vector2Int min = new Vector2Int(22, -12);
    [SerializeField] private Vector2Int max = new Vector2Int(81, 18);
    [SerializeField] private bool clearEmptyCells = true;
    [SerializeField] private List<string> excludedTilemaps = new List<string>();

    [MenuItem("Tools/JCY/다른 씬 타일 영역 복사")]
    private static void Open()
    {
        var window = GetWindow<TilemapRegionCopy_JCY>("타일 영역 복사");
        window.minSize = new Vector2(360, 330);
        window.TryTakeGridSelection(false);
    }

    private void OnEnable()
    {
        if (sourceScene == null) sourceScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(DefaultSourcePath);
        SceneView.duringSceneGui += DrawRegion;
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= DrawRegion;
    }

    private void OnGUI()
    {
        Scene target = SceneManager.GetActiveScene();
        EditorGUILayout.LabelField("대상 씬 (지금 열린 씬)", target.name, EditorStyles.boldLabel);
        sourceScene = (SceneAsset)EditorGUILayout.ObjectField("가져올 원본 씬", sourceScene, typeof(SceneAsset), false);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("복사할 영역 (칸 좌표, 양 끝 포함)", EditorStyles.boldLabel);
        min = EditorGUILayout.Vector2IntField("왼쪽 아래", min);
        max = EditorGUILayout.Vector2IntField("오른쪽 위", max);
        EditorGUILayout.LabelField($"크기: {max.x - min.x + 1} x {max.y - min.y + 1} 칸");
        if (GUILayout.Button("Tile Palette 선택 영역 가져오기")) TryTakeGridSelection(true);
        EditorGUILayout.HelpBox("Tile Palette 의 Select 도구(화살표)로 씬에서 영역을 드래그한 뒤 위 버튼을 누르면 그 범위가 들어갑니다. 씬 뷰에 노란 사각형으로 표시됩니다.", MessageType.None);

        EditorGUILayout.Space();
        clearEmptyCells = EditorGUILayout.ToggleLeft("원본에서 빈 칸은 대상에서도 지우기 (완전히 똑같이 덮어쓰기)", clearEmptyCells);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("덮어쓸 타일맵", EditorStyles.boldLabel);
        foreach (Tilemap map in FindTilemaps(target).Values)
        {
            string mapName = map.gameObject.name;
            bool on = !excludedTilemaps.Contains(mapName);
            bool next = EditorGUILayout.ToggleLeft(mapName, on);
            if (next != on)
            {
                if (next) excludedTilemaps.Remove(mapName);
                else excludedTilemaps.Add(mapName);
            }
        }

        EditorGUILayout.Space();
        using (new EditorGUI.DisabledScope(sourceScene == null || max.x < min.x || max.y < min.y))
        {
            if (GUILayout.Button("덮어쓰기", GUILayout.Height(30))) Run();
        }
    }

    private void TryTakeGridSelection(bool showMessage)
    {
        if (GridSelection.active)
        {
            BoundsInt b = GridSelection.position;
            min = new Vector2Int(b.xMin, b.yMin);
            max = new Vector2Int(b.xMax - 1, b.yMax - 1);
            Repaint();
            SceneView.RepaintAll();
        }
        else if (showMessage)
        {
            EditorUtility.DisplayDialog("타일 영역 복사", "Tile Palette 선택 영역이 없습니다.\nTile Palette 의 Select 도구로 씬에서 영역을 먼저 드래그해 주세요.", "확인");
        }
    }

    private void Run()
    {
        Scene target = SceneManager.GetActiveScene();
        string sourcePath = AssetDatabase.GetAssetPath(sourceScene);
        if (target.path == sourcePath)
        {
            EditorUtility.DisplayDialog("타일 영역 복사", "원본 씬과 대상 씬이 같습니다. 덮어쓸 씬을 열어 둔 상태에서 실행해 주세요.", "확인");
            return;
        }

        Scene source = SceneManager.GetSceneByPath(sourcePath);
        bool openedHere = !source.isLoaded;
        if (openedHere) source = EditorSceneManager.OpenScene(sourcePath, OpenSceneMode.Additive);
        SceneManager.SetActiveScene(target);

        try
        {
            Dictionary<string, Tilemap> srcMaps = FindTilemaps(source);
            Dictionary<string, Tilemap> dstMaps = FindTilemaps(target);

            var pairs = new List<(Tilemap src, Tilemap dst)>();
            var summary = new StringBuilder();
            foreach (var kv in dstMaps)
            {
                if (excludedTilemaps.Contains(kv.Key)) continue;
                if (!srcMaps.TryGetValue(kv.Key, out Tilemap src))
                {
                    summary.AppendLine($"{kv.Key} : 원본 씬에 같은 이름이 없어 건너뜀");
                    continue;
                }
                int changed = CountChanges(src, kv.Value);
                summary.AppendLine($"{kv.Key} : {changed}칸 바뀜");
                if (src.transform.position != kv.Value.transform.position)
                    summary.AppendLine($"   ※ 두 씬의 {kv.Key} 위치가 다릅니다 (원본 {src.transform.position}, 대상 {kv.Value.transform.position})");
                pairs.Add((src, kv.Value));
            }

            if (pairs.Count == 0)
            {
                EditorUtility.DisplayDialog("타일 영역 복사", "덮어쓸 타일맵이 없습니다.\n\n" + summary, "확인");
                return;
            }

            string message = $"{source.name} → {target.name}\n영역: ({min.x}, {min.y}) ~ ({max.x}, {max.y})\n" +
                             (clearEmptyCells ? "원본의 빈 칸은 지웁니다.\n\n" : "원본의 빈 칸은 그대로 둡니다.\n\n") + summary;
            if (!EditorUtility.DisplayDialog("타일 영역 복사", message, "덮어쓰기", "취소")) return;

            Undo.SetCurrentGroupName("다른 씬 타일 영역 복사");
            int group = Undo.GetCurrentGroup();
            foreach (var (src, dst) in pairs) CopyRegion(src, dst);
            Undo.CollapseUndoOperations(group);

            EditorSceneManager.MarkSceneDirty(target);
            Debug.Log($"[타일 영역 복사] {source.name} → {target.name}, 영역 ({min.x}, {min.y}) ~ ({max.x}, {max.y})\n{summary}");
        }
        finally
        {
            if (openedHere && source.IsValid()) EditorSceneManager.CloseScene(source, true);
            SceneManager.SetActiveScene(target);
        }
    }

    private IEnumerable<Vector3Int> Cells()
    {
        for (int y = min.y; y <= max.y; y++)
            for (int x = min.x; x <= max.x; x++)
                yield return new Vector3Int(x, y, 0);
    }

    private int CountChanges(Tilemap src, Tilemap dst)
    {
        int count = 0;
        foreach (Vector3Int p in Cells())
        {
            TileBase s = src.GetTile(p);
            if (s == null && !clearEmptyCells) continue;
            TileBase d = dst.GetTile(p);
            if (s != d || (s != null && (src.GetTransformMatrix(p) != dst.GetTransformMatrix(p) || src.GetColor(p) != dst.GetColor(p)))) count++;
        }
        return count;
    }

    private void CopyRegion(Tilemap src, Tilemap dst)
    {
        Undo.RegisterCompleteObjectUndo(dst, "다른 씬 타일 영역 복사");

        var changes = new List<TileChangeData>();
        var flags = new List<(Vector3Int pos, TileFlags flags)>();
        foreach (Vector3Int p in Cells())
        {
            TileBase tile = src.GetTile(p);
            if (tile == null)
            {
                if (clearEmptyCells) changes.Add(new TileChangeData(p, null, Color.white, Matrix4x4.identity));
                continue;
            }
            changes.Add(new TileChangeData(p, tile, src.GetColor(p), src.GetTransformMatrix(p)));
            flags.Add((p, src.GetTileFlags(p)));
        }

        dst.SetTiles(changes.ToArray(), true);
        foreach (var (pos, f) in flags) dst.SetTileFlags(pos, f);
        dst.CompressBounds();
        EditorUtility.SetDirty(dst);
    }

    private static Dictionary<string, Tilemap> FindTilemaps(Scene scene)
    {
        var result = new Dictionary<string, Tilemap>();
        if (!scene.IsValid() || !scene.isLoaded) return result;
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Tilemap map in root.GetComponentsInChildren<Tilemap>(true))
                if (!result.ContainsKey(map.gameObject.name)) result.Add(map.gameObject.name, map);
        return result;
    }

    private void DrawRegion(SceneView view)
    {
        Tilemap any = null;
        foreach (Tilemap map in FindTilemaps(SceneManager.GetActiveScene()).Values) { any = map; break; }
        if (any == null) return;

        Vector3 a = any.CellToWorld(new Vector3Int(min.x, min.y, 0));
        Vector3 b = any.CellToWorld(new Vector3Int(max.x + 1, max.y + 1, 0));
        var rect = new[] { new Vector3(a.x, a.y), new Vector3(b.x, a.y), new Vector3(b.x, b.y), new Vector3(a.x, b.y) };
        Handles.DrawSolidRectangleWithOutline(rect, new Color(1f, 0.9f, 0.1f, 0.08f), new Color(1f, 0.9f, 0.1f, 1f));
    }
}

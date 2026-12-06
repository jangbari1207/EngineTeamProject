using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Tools > JCY > 2층 맵 빈 칸 KHM 에서 채우기
// 지금 열린 씬(Second_Floor_tileArt_JCY)의 타일맵 중 "비어 있는 칸만" KHM 의 Second_Floor_tileArt 타일로 채운다.
//  - 이미 타일이 있는 칸은 절대 덮어쓰지 않고, 지우지도 않는다 (JCY 에서 고친 벽·통로는 그대로)
//  - 기본으로 바닥(Back)과 장식(ObjTile)만 채운다. 벽(Wall, WallTile (1))은 JCY 에서 뚫어 둔 통로를 막을 수 있어 뺀다
// 원본 씬은 잠깐 추가로 열었다가 저장하지 않고 닫는다. 대상 씬은 저장하지 않으니 확인 후 Ctrl+S.
// Ctrl+Z 로 한 번에 되돌릴 수 있다.
public static class TilemapFillEmptyFromScene_JCY
{
    private const string SourcePath = "Assets/KHM/Scene/Second_Floor_tileArt.unity";
    private static readonly string[] FillMaps = { "Back", "ObjTile" };

    [MenuItem("Tools/JCY/2층 맵 빈 칸 KHM 에서 채우기")]
    private static void Run()
    {
        Scene target = SceneManager.GetActiveScene();
        if (target.path == SourcePath)
        {
            EditorUtility.DisplayDialog("빈 칸 채우기", "지금 열린 씬이 원본(KHM)입니다. Second_Floor_tileArt_JCY 를 열어 둔 상태에서 실행해 주세요.", "확인");
            return;
        }
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SourcePath) == null)
        {
            EditorUtility.DisplayDialog("빈 칸 채우기", $"원본 씬이 없습니다.\n{SourcePath}", "확인");
            return;
        }

        Scene source = SceneManager.GetSceneByPath(SourcePath);
        bool openedHere = !source.isLoaded;
        if (openedHere) source = EditorSceneManager.OpenScene(SourcePath, OpenSceneMode.Additive);
        SceneManager.SetActiveScene(target);

        try
        {
            Dictionary<string, Tilemap> srcMaps = FindTilemaps(source);
            Dictionary<string, Tilemap> dstMaps = FindTilemaps(target);

            var pairs = new List<(Tilemap src, Tilemap dst, List<Vector3Int> cells)>();
            var summary = new StringBuilder();
            int total = 0;
            foreach (string mapName in FillMaps)
            {
                if (!srcMaps.TryGetValue(mapName, out Tilemap src) || !dstMaps.TryGetValue(mapName, out Tilemap dst))
                {
                    summary.AppendLine($"{mapName} : 두 씬 중 한쪽에 없어 건너뜀");
                    continue;
                }

                List<Vector3Int> cells = EmptyCellsToFill(src, dst);
                summary.AppendLine($"{mapName} : 빈 칸 {cells.Count}개 채움");
                if (src.transform.position != dst.transform.position)
                    summary.AppendLine($"   ※ 두 씬의 {mapName} 위치가 다릅니다 (원본 {src.transform.position}, 대상 {dst.transform.position})");
                total += cells.Count;
                if (cells.Count > 0) pairs.Add((src, dst, cells));
            }

            if (total == 0)
            {
                EditorUtility.DisplayDialog("빈 칸 채우기", "채울 빈 칸이 없습니다.\n\n" + summary, "확인");
                return;
            }

            string message = $"{source.name} → {target.name}\n이미 타일이 있는 칸은 그대로 두고, 빈 칸만 채웁니다.\n벽(Wall, WallTile)은 건드리지 않습니다.\n\n" + summary;
            if (!EditorUtility.DisplayDialog("빈 칸 채우기", message, "채우기", "취소")) return;

            Undo.SetCurrentGroupName("2층 맵 빈 칸 채우기");
            int group = Undo.GetCurrentGroup();
            foreach (var (src, dst, cells) in pairs) Fill(src, dst, cells);
            Undo.CollapseUndoOperations(group);

            EditorSceneManager.MarkSceneDirty(target);
            Debug.Log($"[2층 맵 빈 칸 채우기] {source.name} → {target.name}\n{summary}확인 후 Ctrl+S 로 저장하세요.");
        }
        finally
        {
            if (openedHere && source.IsValid()) EditorSceneManager.CloseScene(source, true);
            SceneManager.SetActiveScene(target);
        }
    }

    // 원본에는 타일이 있고 대상은 비어 있는 칸
    private static List<Vector3Int> EmptyCellsToFill(Tilemap src, Tilemap dst)
    {
        var cells = new List<Vector3Int>();
        foreach (Vector3Int p in src.cellBounds.allPositionsWithin)
            if (src.HasTile(p) && !dst.HasTile(p))
                cells.Add(p);
        return cells;
    }

    private static void Fill(Tilemap src, Tilemap dst, List<Vector3Int> cells)
    {
        Undo.RegisterCompleteObjectUndo(dst, "2층 맵 빈 칸 채우기");

        var changes = new TileChangeData[cells.Count];
        for (int i = 0; i < cells.Count; i++)
        {
            Vector3Int p = cells[i];
            changes[i] = new TileChangeData(p, src.GetTile(p), src.GetColor(p), src.GetTransformMatrix(p));
        }

        dst.SetTiles(changes, true);
        foreach (Vector3Int p in cells) dst.SetTileFlags(p, src.GetTileFlags(p));
        EditorUtility.SetDirty(dst);
        PrefabUtility.RecordPrefabInstancePropertyModifications(dst);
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
}

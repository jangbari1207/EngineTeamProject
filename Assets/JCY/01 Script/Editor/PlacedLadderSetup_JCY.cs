using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PlacedLadderSetup_JCY
{
    private const string SpritePath = "Assets/JCY/02 Sprite/Item/Ladder_Placed.png";
    private const string RootName = "PlacedLadder";
    private const string VisualName = "Sprite";
    private const float PixelsPerUnit = 50f;

    [MenuItem("Tools/JCY/설치 사다리 적용")]
    private static void Setup()
    {
        Sprite sprite = ImportSprite();
        if (sprite == null)
        {
            Debug.LogError($"스프라이트를 불러오지 못했습니다: {SpritePath}");
            return;
        }

        CutRoadForLadder[] spots = Object.FindObjectsByType<CutRoadForLadder>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (spots.Length == 0)
        {
            Debug.LogError("열린 씬에서 CutRoadForLadder(사다리 설치 지점)를 찾지 못했습니다.");
            return;
        }

        GameObject lastCreated = null;
        foreach (CutRoadForLadder spot in spots)
        {
            SerializedObject so = new SerializedObject(spot);
            SerializedProperty ladderProp = so.FindProperty("ladder");
            if (ladderProp == null)
            {
                Debug.LogError("CutRoadForLadder 에 'ladder' 칸이 없습니다. 스크립트가 바뀌었는지 확인해 주세요.", spot);
                continue;
            }

            GameObject oldLadder = ladderProp.objectReferenceValue as GameObject;

            if (oldLadder != null && oldLadder.name == RootName)
            {
                SpriteRenderer existing = oldLadder.GetComponentInChildren<SpriteRenderer>(true);
                if (existing != null)
                {
                    Undo.RecordObject(existing, "설치 사다리 그림 갱신");
                    existing.sprite = sprite;
                }
                Debug.Log($"'{spot.name}' 은 이미 설치 사다리가 연결되어 있어 그림만 갱신했습니다.", oldLadder);
                lastCreated = oldLadder;
                continue;
            }

            GameObject placed = CreatePlacedLadder(spot, oldLadder, sprite);

            Undo.RecordObject(spot, "설치 사다리 연결");
            ladderProp.objectReferenceValue = placed;
            so.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(spot.gameObject.scene);
            Debug.Log($"'{spot.name}' 에 설치 사다리를 연결했습니다. 씬을 저장해 주세요.", placed);
            lastCreated = placed;
        }

        if (lastCreated != null)
        {
            Selection.activeGameObject = lastCreated;
            EditorGUIUtility.PingObject(lastCreated);
        }
    }

    private static GameObject CreatePlacedLadder(CutRoadForLadder spot, GameObject oldLadder, Sprite sprite)
    {
        GameObject root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "설치 사다리 생성");
        root.layer = spot.gameObject.layer;
        root.transform.SetParent(spot.transform.parent, false);
        root.transform.position = spot.transform.position;
        root.transform.SetSiblingIndex(spot.transform.GetSiblingIndex() + 1);

        GameObject visual = new GameObject(VisualName);
        visual.layer = root.layer;
        visual.transform.SetParent(root.transform, false);

        SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;

        SpriteRenderer oldRenderer = oldLadder != null ? oldLadder.GetComponentInChildren<SpriteRenderer>(true) : null;
        if (oldRenderer != null)
        {
            sr.sharedMaterial = oldRenderer.sharedMaterial;
            sr.sortingLayerID = oldRenderer.sortingLayerID;
            sr.sortingOrder = oldRenderer.sortingOrder;
            sr.color = oldRenderer.color;
        }

        root.SetActive(false);
        return root;
    }

    private static Sprite ImportSprite()
    {
        TextureImporter importer = AssetImporter.GetAtPath(SpritePath) as TextureImporter;
        if (importer == null)
        {
            AssetDatabase.ImportAsset(SpritePath, ImportAssetOptions.ForceSynchronousImport);
            importer = AssetImporter.GetAtPath(SpritePath) as TextureImporter;
            if (importer == null)
                return null;
        }

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);

        bool changed =
            importer.textureType != TextureImporterType.Sprite ||
            importer.spriteImportMode != SpriteImportMode.Single ||
            !Mathf.Approximately(importer.spritePixelsPerUnit, PixelsPerUnit) ||
            importer.filterMode != FilterMode.Point ||
            importer.textureCompression != TextureImporterCompression.Uncompressed ||
            settings.spriteAlignment != (int)SpriteAlignment.LeftCenter;

        if (changed)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;

            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.LeftCenter;
            settings.spritePivot = new Vector2(0f, 0.5f);
            importer.SetTextureSettings(settings);

            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
    }
}

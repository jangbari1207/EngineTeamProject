using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools > JCY > 설치 사다리 적용
// 열린 씬의 CutRoadForLadder(사다리 설치 지점)마다 "이어진 긴 사다리" 오브젝트를 만들고,
// 설치할 때 켜지는 사다리(ladder 칸)를 그 오브젝트로 바꾼다.
// → 설치하면 작은 사다리 하나가 툭 나타나는 대신, 구멍을 가로지르는 긴 사다리가 놓인다.
// CutRoadForLadder 는 ladder 위치를 설치 지점으로 옮기므로, 그림 위치는 자식 "Sprite" 의 위치로 조절한다.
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

            // 이미 적용했으면 그림만 새로 넣는다 (중복 생성 방지)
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
        // 설치 지점과 같은 부모 아래에 둔다 (Hierarchy 정리용, 위치는 설치할 때 설치 지점으로 옮겨진다)
        GameObject root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "설치 사다리 생성");
        root.layer = spot.gameObject.layer;
        root.transform.SetParent(spot.transform.parent, false);
        root.transform.position = spot.transform.position;
        root.transform.SetSiblingIndex(spot.transform.GetSiblingIndex() + 1);

        GameObject visual = new GameObject(VisualName);
        visual.layer = root.layer;
        visual.transform.SetParent(root.transform, false);
        // 그림 기준점이 왼쪽 가운데라서, 설치 지점(구멍 왼쪽)에서 오른쪽으로 뻗는다

        SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;

        // 원래 사다리와 같은 머티리얼·정렬 순서를 쓴다 (조명, 앞뒤 순서를 맞추기 위해)
        SpriteRenderer oldRenderer = oldLadder != null ? oldLadder.GetComponentInChildren<SpriteRenderer>(true) : null;
        if (oldRenderer != null)
        {
            sr.sharedMaterial = oldRenderer.sharedMaterial;
            sr.sortingLayerID = oldRenderer.sortingLayerID;
            sr.sortingOrder = oldRenderer.sortingOrder;
            sr.color = oldRenderer.color;
        }

        // 설치 전에는 보이지 않는다 (CutRoadForLadder 가 설치할 때 켠다)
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

        // 픽셀 아트가 흐려지지 않도록 가져오기 설정을 맞춘다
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

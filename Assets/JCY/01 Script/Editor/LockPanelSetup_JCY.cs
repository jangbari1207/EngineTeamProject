using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Tools > JCY > 자물쇠 패널 세팅
// 열린 씬의 "LockButtons"에 자물쇠 스프라이트를 넣고, Grid Layout Group으로 버튼을 스프라이트의 버튼 칸에 맞춘다.
public static class LockPanelSetup_JCY
{
    private const string SpritePath = "Assets/JCY/02 Sprite/UI_Setting/Padlock_64.png";
    private const string TargetName = "LockButtons";

    // 화면 크기 배율 (64px → 512px)
    private const int Scale = 8;

    // Padlock_64.png 안의 버튼 칸 위치(픽셀, 왼쪽 위 기준)
    private const int ButtonLeftX = 23;
    private const int ButtonTopY = 26;
    private const int ButtonWidth = 8;
    private const int ButtonHeight = 6;
    private const int ButtonGapX = 2;
    private const int ButtonGapY = 3;

    [MenuItem("Tools/JCY/자물쇠 패널 세팅")]
    private static void Setup()
    {
        Sprite sprite = ImportSprite();
        if (sprite == null)
        {
            Debug.LogError($"스프라이트를 불러오지 못했습니다: {SpritePath}");
            return;
        }

        GameObject target = FindInOpenScenes(TargetName);
        if (target == null)
        {
            Debug.LogError($"열린 씬에서 '{TargetName}' 오브젝트를 찾지 못했습니다.");
            return;
        }

        RectTransform rect = target.GetComponent<RectTransform>();
        Undo.RecordObject(rect, "자물쇠 패널 세팅");
        rect.sizeDelta = new Vector2(64 * Scale, 64 * Scale);

        Image image = target.GetComponent<Image>();
        if (image == null)
            image = Undo.AddComponent<Image>(target);
        Undo.RecordObject(image, "자물쇠 패널 세팅");
        image.sprite = sprite;
        image.color = Color.white;
        image.type = Image.Type.Simple;
        image.preserveAspect = true;

        GridLayoutGroup grid = target.GetComponent<GridLayoutGroup>();
        if (grid == null)
            grid = Undo.AddComponent<GridLayoutGroup>(target);
        Undo.RecordObject(grid, "자물쇠 패널 세팅");
        grid.padding = new RectOffset(ButtonLeftX * Scale, 0, ButtonTopY * Scale, 0);
        grid.cellSize = new Vector2(ButtonWidth * Scale, ButtonHeight * Scale);
        grid.spacing = new Vector2(ButtonGapX * Scale, ButtonGapY * Scale);
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.startAxis = GridLayoutGroup.Axis.Vertical;   // 1~4 왼쪽 열, 5~8 오른쪽 열
        grid.childAlignment = TextAnchor.UpperLeft;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 2;

        SortChildrenByNumber(target.transform);

        foreach (Button button in target.GetComponentsInChildren<Button>(true))
            MakeButtonOverlay(button);

        EditorSceneManager.MarkSceneDirty(target.scene);
        Selection.activeGameObject = target;
        Debug.Log("자물쇠 패널 세팅 완료", target);
    }

    private static Sprite ImportSprite()
    {
        AssetDatabase.ImportAsset(SpritePath, ImportAssetOptions.ForceSynchronousImport);
        if (AssetImporter.GetAtPath(SpritePath) is TextureImporter importer)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 64;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
    }

    private static GameObject FindInOpenScenes(string objectName)
    {
        GameObject fallback = null;
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded)
                continue;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name != objectName)
                        continue;
                    if (t.GetComponent<GridLayoutGroup>() != null)
                        return t.gameObject;
                    fallback ??= t.gameObject;
                }
            }
        }
        return fallback;
    }

    // 이름 속 숫자 순서(1,2,...,8)로 자식 순서를 맞춘다
    private static void SortChildrenByNumber(Transform parent)
    {
        var children = new List<Transform>();
        foreach (Transform child in parent)
            children.Add(child);

        children.Sort((a, b) => NumberOf(a.name).CompareTo(NumberOf(b.name)));
        Undo.RegisterChildrenOrderUndo(parent, "자물쇠 버튼 정렬");
        for (int i = 0; i < children.Count; i++)
            children[i].SetSiblingIndex(i);
    }

    private static int NumberOf(string value)
    {
        for (int i = value.Length - 1; i >= 0; i--)
        {
            if (char.IsDigit(value[i]))
                return value[i] - '0';
        }
        return int.MaxValue;
    }

    // 버튼은 투명하게 두고 마우스 올림/누름 때만 살짝 보이게 한다 (숫자·버튼 그림은 스프라이트에 있음)
    private static void MakeButtonOverlay(Button button)
    {
        Undo.RecordObject(button, "자물쇠 버튼 세팅");
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(1f, 1f, 1f, 0f);
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.25f);
        colors.pressedColor = new Color(0f, 0f, 0f, 0.35f);
        colors.selectedColor = new Color(1f, 1f, 1f, 0f);
        colors.disabledColor = new Color(1f, 1f, 1f, 0f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.05f;
        button.colors = colors;

        if (button.targetGraphic is Image buttonImage)
        {
            Undo.RecordObject(buttonImage, "자물쇠 버튼 세팅");
            buttonImage.sprite = null;
            buttonImage.color = Color.white;
            buttonImage.raycastTarget = true;
        }

        foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
        {
            Undo.RecordObject(label.gameObject, "자물쇠 버튼 세팅");
            label.gameObject.SetActive(false);
        }
    }
}

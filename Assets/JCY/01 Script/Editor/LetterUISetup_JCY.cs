using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Tools > JCY > 편지 화면 만들기
// 열린 씬에서 인벤토리가 있는 Canvas 를 찾아 맨 위(마지막 자식)에 편지 읽기 화면(LetterUI_JCY)을 만든다.
// 이미 있으면 새로 만들지 않고 기본 편지지 그림만 다시 넣는다.
public static class LetterUISetup_JCY
{
    private const string PaperPath = "Assets/JCY/02 Sprite/UI_Setting/Letter_Paper.aseprite";
    private const string FontPath = "Assets/JCY/10 Font/NanumSquareRoundOTFR SDF.asset";
    private const string RootName = "LetterUI_JCY";

    // 편지지 그림(192x240) 기준 글자 영역 비율
    private const float PaperAspect = 192f / 240f;
    private static readonly Color InkColor = new Color32(0x3a, 0x2a, 0x20, 0xff);

    [MenuItem("Tools/JCY/편지 화면 만들기")]
    private static void Setup()
    {
        Sprite paper = AssetDatabase.LoadAllAssetsAtPath(PaperPath).OfType<Sprite>().FirstOrDefault();
        if (paper == null)
            Debug.LogWarning($"편지지 그림을 찾지 못했습니다: {PaperPath} (Aseprite 임포트가 끝났는지 확인해 주세요)");

        LetterUI_JCY existing = Object.FindFirstObjectByType<LetterUI_JCY>(FindObjectsInactive.Include);
        if (existing != null)
        {
            SerializedObject eso = new SerializedObject(existing);
            if (paper != null) eso.FindProperty("defaultPaper").objectReferenceValue = paper;

            // 예전에 만든 편지 화면에는 장 넘기기 버튼이 없으므로 붙여 준다
            bool addedPageButton = false;
            if (eso.FindProperty("pageButton").objectReferenceValue == null)
            {
                Image existingPaper = eso.FindProperty("paperImage").objectReferenceValue as Image;
                TMP_Text existingBody = eso.FindProperty("bodyText").objectReferenceValue as TMP_Text;
                if (existingPaper != null)
                {
                    Button pageButton = LetterUI_JCY.CreatePageButton(existingPaper.transform,
                        existingBody != null ? existingBody.font : AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath),
                        existingBody != null ? existingBody.color : InkColor, out TMP_Text pageLabel);
                    Undo.RegisterCreatedObjectUndo(pageButton.gameObject, "장 넘기기 버튼 만들기");
                    eso.FindProperty("pageButton").objectReferenceValue = pageButton;
                    eso.FindProperty("pageButtonText").objectReferenceValue = pageLabel;
                    addedPageButton = true;
                }
            }

            eso.ApplyModifiedProperties();
            Selection.activeGameObject = existing.gameObject;
            EditorSceneManager.MarkSceneDirty(existing.gameObject.scene);
            Debug.Log(addedPageButton
                ? "이미 편지 화면이 있어서 기본 편지지를 다시 넣고 장 넘기기 버튼을 붙였습니다."
                : "이미 편지 화면이 있어서 기본 편지지만 다시 넣었습니다.", existing);
            return;
        }

        Canvas canvas = FindInventoryCanvas();
        if (canvas == null)
        {
            Debug.LogError("열린 씬에서 Canvas 를 찾지 못했습니다.");
            return;
        }

        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

        // 루트 : 항상 켜져 있음 (LetterUI_JCY 가 여기서 Awake/Update)
        GameObject root = NewUI(RootName, canvas.transform);
        Stretch(root.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
        LetterUI_JCY ui = root.AddComponent<LetterUI_JCY>();

        // 어두운 배경 + 닫기 버튼 (화면 아무 곳이나 누르면 닫힘)
        GameObject panel = NewUI("Panel", root.transform);
        Stretch(panel.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
        Image dim = panel.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.75f);
        Button closeButton = panel.AddComponent<Button>();
        closeButton.transition = Selectable.Transition.None;
        Navigation nav = closeButton.navigation;
        nav.mode = Navigation.Mode.None;
        closeButton.navigation = nav;

        // 편지지 : 화면 높이의 88%, 가로는 그림 비율대로
        GameObject paperGo = NewUI("Paper", panel.transform);
        RectTransform paperRt = paperGo.GetComponent<RectTransform>();
        Stretch(paperRt, new Vector2(0.5f, 0.06f), new Vector2(0.5f, 0.94f));
        Image paperImage = paperGo.AddComponent<Image>();
        paperImage.sprite = paper;
        paperImage.preserveAspect = true;
        paperImage.raycastTarget = false;   // 편지지를 눌러도 닫히게
        AspectRatioFitter fitter = paperGo.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
        fitter.aspectRatio = PaperAspect;

        // 제목
        TextMeshProUGUI title = NewText("Title", paperGo.transform, font,
            new Vector2(0.12f, 0.83f), new Vector2(0.88f, 0.93f), TextAlignmentOptions.Center, 20, 46);
        title.fontStyle = FontStyles.Bold;
        title.text = "제목";

        // 본문
        TextMeshProUGUI body = NewText("Body", paperGo.transform, font,
            new Vector2(0.12f, 0.11f), new Vector2(0.88f, 0.81f), TextAlignmentOptions.TopLeft, 16, 34);
        body.lineSpacing = 20f;
        body.text = "편지 내용";

        // 장 넘기기 버튼 (여러 장인 편지에서만 보임)
        Button pageBtn = LetterUI_JCY.CreatePageButton(paperGo.transform, font, InkColor, out TMP_Text pageBtnLabel);

        // 닫기 안내
        TextMeshProUGUI hint = NewText("Hint", panel.transform, font,
            new Vector2(0f, 0.005f), new Vector2(1f, 0.05f), TextAlignmentOptions.Center, 12, 22);
        hint.color = new Color(1f, 1f, 1f, 0.6f);
        hint.text = "클릭하거나 Tab 키를 누르면 닫힙니다";

        // 인스펙터 칸 연결
        SerializedObject so = new SerializedObject(ui);
        so.FindProperty("panel").objectReferenceValue = panel;
        so.FindProperty("paperImage").objectReferenceValue = paperImage;
        so.FindProperty("titleText").objectReferenceValue = title;
        so.FindProperty("bodyText").objectReferenceValue = body;
        so.FindProperty("closeButton").objectReferenceValue = closeButton;
        so.FindProperty("defaultPaper").objectReferenceValue = paper;
        so.FindProperty("pageButton").objectReferenceValue = pageBtn;
        so.FindProperty("pageButtonText").objectReferenceValue = pageBtnLabel;
        so.FindProperty("hintText").objectReferenceValue = hint;
        so.ApplyModifiedPropertiesWithoutUndo();

        root.transform.SetAsLastSibling();   // 인벤토리보다 위에 그려지게
        panel.SetActive(false);

        Undo.RegisterCreatedObjectUndo(root, "편지 화면 만들기");
        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        Debug.Log($"편지 화면을 '{canvas.name}' 아래에 만들었습니다. 미리 보려면 Panel 을 켜 보세요.", root);
    }

    private static Canvas FindInventoryCanvas()
    {
        InventoryManager inv = Object.FindFirstObjectByType<InventoryManager>(FindObjectsInactive.Include);
        if (inv != null && inv.InventoryMenu != null)
        {
            Canvas c = inv.InventoryMenu.GetComponentInParent<Canvas>(true);
            if (c != null) return c.rootCanvas;
        }

        Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        return canvases.FirstOrDefault(c => c.isRootCanvas && c.renderMode != RenderMode.WorldSpace)
               ?? canvases.FirstOrDefault();
    }

    private static GameObject NewUI(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void Stretch(RectTransform rt, Vector2 min, Vector2 max)
    {
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
    }

    private static TextMeshProUGUI NewText(string name, Transform parent, TMP_FontAsset font,
        Vector2 min, Vector2 max, TextAlignmentOptions align, float minSize, float maxSize)
    {
        GameObject go = NewUI(name, parent);
        Stretch(go.GetComponent<RectTransform>(), min, max);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.color = InkColor;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.enableAutoSizing = true;
        t.fontSizeMin = minSize;
        t.fontSizeMax = maxSize;
        t.raycastTarget = false;
        return t;
    }
}

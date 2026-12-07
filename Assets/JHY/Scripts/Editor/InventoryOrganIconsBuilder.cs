using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class InventoryOrganIconsBuilder
{
    private const string IconRoot = "Assets/JHY/Icon/Icon";
    private const string RootName = "OrganIcons";

    private const float SlotSize = 110f;
    private const float Border = 4f;
    private const float Gap = 24f;
    private static readonly Vector2 TopLeft = new Vector2(40f, -40f);

    [MenuItem("Tools/JHY/인벤토리 변형 아이콘 만들기")]
    private static void Build()
    {
        InventoryManager inv = Object.FindFirstObjectByType<InventoryManager>(FindObjectsInactive.Include);
        if (inv == null || inv.InventoryMenu == null)
        {
            EditorUtility.DisplayDialog("인벤토리 변형 아이콘", "열린 씬에서 InventoryManager 또는 InventoryMenu 를 찾지 못했습니다.", "확인");
            return;
        }

        Sprite[] eye = LoadSprites("Eye/Eye_Lv");
        Sprite[] leg = LoadSprites("Foot/Foot_Lv");
        if (eye.Any(s => s == null) || leg.Any(s => s == null))
        {
            EditorUtility.DisplayDialog("인벤토리 변형 아이콘",
                "아이콘 그림을 일부 찾지 못했습니다.\n" + IconRoot + "/Eye/Eye_Lv1~3, Foot/Foot_Lv1~3 를 확인하세요.", "확인");
            return;
        }

        Transform menu = inv.InventoryMenu.transform;
        Transform old = menu.Find(RootName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        GameObject root = new GameObject(RootName, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(root, "인벤토리 변형 아이콘");
        root.transform.SetParent(menu, false);
        RectTransform rootRt = (RectTransform)root.transform;
        rootRt.anchorMin = rootRt.anchorMax = new Vector2(0f, 1f);
        rootRt.pivot = new Vector2(0f, 1f);
        rootRt.anchoredPosition = TopLeft;
        rootRt.sizeDelta = new Vector2(SlotSize, SlotSize * 2f + Gap);

        Image eyeImage;
        Image legImage;
        GameObject eyeSlot = CreateSlot(rootRt, "EyeSlot", 0f, eye[0], out eyeImage);
        GameObject legSlot = CreateSlot(rootRt, "LegSlot", -(SlotSize + Gap), leg[0], out legImage);

        InventoryOrganIcons icons = Undo.AddComponent<InventoryOrganIcons>(root);
        SerializedObject so = new SerializedObject(icons);
        so.FindProperty("eyeSlot").objectReferenceValue = eyeSlot;
        so.FindProperty("eyeImage").objectReferenceValue = eyeImage;
        so.FindProperty("legSlot").objectReferenceValue = legSlot;
        so.FindProperty("legImage").objectReferenceValue = legImage;
        SetSprites(so.FindProperty("eyeSprites"), eye);
        SetSprites(so.FindProperty("legSprites"), leg);
        so.ApplyModifiedProperties();

        eyeSlot.SetActive(false);
        legSlot.SetActive(false);

        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        Debug.Log("[인벤토리 변형 아이콘] 만들었습니다. 위치/크기는 OrganIcons 의 RectTransform 에서 조정하세요. (씬 저장은 직접)", root);
    }

    private static GameObject CreateSlot(RectTransform parent, string name, float y, Sprite sprite, out Image icon)
    {
        GameObject frame = new GameObject(name, typeof(RectTransform), typeof(Image));
        frame.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)frame.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(0f, y);
        rt.sizeDelta = new Vector2(SlotSize, SlotSize);
        Image frameImage = frame.GetComponent<Image>();
        frameImage.color = Color.white;
        frameImage.raycastTarget = false;

        GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        iconGo.transform.SetParent(frame.transform, false);
        RectTransform irt = (RectTransform)iconGo.transform;
        irt.anchorMin = Vector2.zero;
        irt.anchorMax = Vector2.one;
        irt.offsetMin = new Vector2(Border, Border);
        irt.offsetMax = new Vector2(-Border, -Border);
        icon = iconGo.GetComponent<Image>();
        icon.sprite = sprite;
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        return frame;
    }

    private static Sprite[] LoadSprites(string prefix)
    {
        Sprite[] result = new Sprite[3];
        for (int i = 0; i < 3; i++)
        {
            string path = IconRoot + "/" + prefix + (i + 1) + ".png";
            result[i] = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        }
        return result;
    }

    private static void SetSprites(SerializedProperty arr, Sprite[] sprites)
    {
        arr.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
            arr.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
    }
}

using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 오른쪽 위 장기 HUD (틀 + 눈 애니메이션 + 변형 단계 루비 + 기력 바).
/// 캔버스 아래 빈 오브젝트에 붙이면 layers/layout.json 배치대로 자식 UI를 만든다.
/// 루비: 0단계 = 모두 꺼짐, 1단계 = 1개, 2단계 = 2개 ...
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class OrganHudPanel_JCY : MonoBehaviour
{
    private const string LayerFolder = "Assets/JCY/02 Sprite/pixel-hud (1)/layers/";

    // layout.json (원점: 왼쪽 위, 단위: 픽셀)
    private static readonly Vector2 CanvasSize = new Vector2(160, 216);
    private static readonly Rect EyeRect = new Rect(20, 23, 120, 120);
    private static readonly Vector2 StatusPos = new Vector2(12, 170);
    private static readonly Vector2[] DiamondPos = { new Vector2(52, 175), new Vector2(88, 175) };
    private static readonly Vector2 StaminaPos = new Vector2(28, 203);

    [Header("대상 장기 (비우면 씬의 Eye_JCY를 찾음)")]
    [SerializeField] private IOrgansEffects_JCY organ;

    [Header("배치")]
    [Tooltip("픽셀 1칸 = UI 몇 칸 (캔버스 기준 해상도 1920x1080일 때 1이면 예시와 같은 크기)")]
    [SerializeField, Min(0.1f)] private float pixelScale = 1f;
    [Tooltip("화면 오른쪽 위에서 떨어진 거리")]
    [SerializeField] private Vector2 margin = new Vector2(44f, 50f);

    [Header("스프라이트 (자동으로 채워짐)")]
    [SerializeField] private Sprite frameSprite;
    [SerializeField] private Sprite statusBaseSprite;
    [SerializeField] private Sprite diamondFilledSprite;
    [SerializeField] private Sprite diamondEmptySprite;
    [SerializeField] private Sprite staminaFillSprite;

    [Header("생성된 UI (자동으로 채워짐)")]
    [SerializeField] private OrganHudIcon_JCY eyeIcon;
    [SerializeField] private Image[] diamonds;
    [SerializeField] private Image staminaFill;

    private int shownDegree = -1;

    private void Awake()
    {
        if (organ == null)
            organ = FindFirstObjectByType<Eye_JCY>();

        if (eyeIcon == null)
            Debug.LogWarning($"{name}: HUD가 아직 만들어지지 않았습니다. 컴포넌트 ⋮ 메뉴의 'HUD 만들기'를 눌러주세요.", this);
        else
            eyeIcon.SetOrgan(organ);
    }

    private void Update()
    {
        if (organ == null)
            return;

        int degree = organ.CurrentDegree;
        if (degree != shownDegree)
        {
            shownDegree = degree;
            RefreshDiamonds(degree);
        }

        if (staminaFill != null && organ.MaxStamina > 0f)
            staminaFill.fillAmount = organ.Stamina / organ.MaxStamina;
    }

    private void RefreshDiamonds(int degree)
    {
        if (diamonds == null)
            return;

        for (int i = 0; i < diamonds.Length; i++)
        {
            if (diamonds[i] != null)
                diamonds[i].sprite = i < degree ? diamondFilledSprite : diamondEmptySprite;
        }
    }

#if UNITY_EDITOR
    // 컴포넌트를 처음 붙이면 스프라이트를 채우고 HUD를 만든다
    private void Reset()
    {
        LoadSprites();
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null)
                BuildHud();
        };
    }

    private void LoadSprites()
    {
        frameSprite = LoadSprite("eye-frame.png");
        statusBaseSprite = LoadSprite("status-base.png");
        diamondFilledSprite = LoadSprite("filled.png");
        diamondEmptySprite = LoadSprite("empty.png");
        staminaFillSprite = LoadSprite("stamina-fill.png");
    }

    private Sprite LoadSprite(string fileName)
    {
        Sprite sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(LayerFolder + fileName);
        if (sprite == null)
            Debug.LogWarning($"[OrganHudPanel_JCY] 스프라이트를 찾지 못했습니다: {LayerFolder + fileName}", this);
        return sprite;
    }

    [ContextMenu("HUD 만들기 (다시 만들기)")]
    private void BuildHud()
    {
        if (frameSprite == null)
            LoadSprites();

        UnityEditor.Undo.RegisterFullObjectHierarchyUndo(gameObject, "Build Organ HUD");

        // 이전에 만든 자식 정리
        for (int i = transform.childCount - 1; i >= 0; i--)
            UnityEditor.Undo.DestroyObjectImmediate(transform.GetChild(i).gameObject);

        // 루트: 화면 오른쪽 위 고정
        RectTransform root = (RectTransform)transform;
        root.anchorMin = root.anchorMax = new Vector2(1f, 1f);
        root.pivot = new Vector2(1f, 1f);
        root.anchoredPosition = new Vector2(-margin.x, -margin.y);
        root.sizeDelta = CanvasSize * pixelScale;
        root.localScale = Vector3.one;

        CreateImage("Frame", frameSprite, Vector2.zero, SpriteSize(frameSprite));

        Image eyeImage = CreateImage("Eye", null, EyeRect.position, EyeRect.size);
        eyeIcon = eyeImage.gameObject.AddComponent<OrganHudIcon_JCY>();
        eyeIcon.AutoFillSprites();

        CreateImage("StatusBase", statusBaseSprite, StatusPos, SpriteSize(statusBaseSprite));

        diamonds = new Image[DiamondPos.Length];
        for (int i = 0; i < DiamondPos.Length; i++)
            diamonds[i] = CreateImage($"Diamond_{i}", diamondEmptySprite, DiamondPos[i], SpriteSize(diamondEmptySprite));

        staminaFill = CreateImage("StaminaFill", staminaFillSprite, StaminaPos, SpriteSize(staminaFillSprite));
        staminaFill.type = Image.Type.Filled;
        staminaFill.fillMethod = Image.FillMethod.Horizontal;
        staminaFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        staminaFill.fillAmount = 1f;

        UnityEditor.EditorUtility.SetDirty(this);
    }

    private static Vector2 SpriteSize(Sprite sprite)
    {
        return sprite != null ? sprite.rect.size : new Vector2(20, 20);
    }

    // pos: layout.json 기준 왼쪽 위 좌표(픽셀)
    private Image CreateImage(string objectName, Sprite sprite, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        UnityEditor.Undo.RegisterCreatedObjectUndo(go, "Build Organ HUD");
        go.layer = gameObject.layer;
        go.transform.SetParent(transform, false);

        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(pos.x, -pos.y) * pixelScale;
        rect.sizeDelta = size * pixelScale;

        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }
#endif
}

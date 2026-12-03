using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 오른쪽 위 눈 HUD (eye-hud-compact.aseprite 사용).
/// 레이어: 눈 프레임 / 눈 사진(깜빡임 애니메이션) / 기력(빨간 십자가) / 덩굴
/// - 기력 : 현재 기력 비율만큼 십자가의 빨간색이 아래에서부터 차 있다 (줄어들면 위에서부터 빠짐)
/// - 다이아 : 변형 단계만큼 채워짐 (0단계 = 모두 빈 칸)
/// 캔버스 아래 빈 오브젝트에 붙이고 컴포넌트 ⋮ 메뉴의 "HUD 만들기 (다시 만들기)" 를 누르면 자식 UI를 만든다.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class OrganHudPanel_JCY : MonoBehaviour
{
    private const string AsepritePath = "Assets/JCY/02 Sprite/eye-hud-compact.aseprite";
    private const string FrameLayer = "눈 프레임";
    private const string EyeLayer = "눈 사진";
    private const string StaminaLayer = "기력";
    private const string VineLayer = "덩굴";

    // 다이아 안쪽 빈칸(5x5)의 왼쪽 위 좌표 (aseprite 캔버스 기준, 원점 왼쪽 위, 단위 픽셀)
    private static readonly Vector2Int[] DiamondInnerPos = { new Vector2Int(64, 48), new Vector2Int(73, 48) };
    private const int DiamondInnerSize = 5;

    [Header("대상 장기 (비우면 씬의 Eye_JCY를 찾음)")]
    [SerializeField] private IOrgansEffects_JCY organ;

    [Header("배치 (바꾸면 HUD 다시 만들기)")]
    [Tooltip("aseprite 픽셀 1칸 = UI 몇 칸 (캔버스 기준 해상도 1920x1080 기준). 픽셀이 고르게 보이려면 정수 권장")]
    [SerializeField, Min(0.1f)] private float pixelScale = 4f;
    [Tooltip("화면 오른쪽 위에서 떨어진 거리")]
    [SerializeField] private Vector2 margin = new Vector2(40f, 40f);

    [Header("색")]
    [Tooltip("기력이 빠진 부분(빈 십자가) 색")]
    [SerializeField] private Color staminaEmptyColor = new Color(0.18f, 0.16f, 0.2f, 1f);
    [Tooltip("변형 단계 다이아 채우는 색")]
    [SerializeField] private Color diamondFilledColor = new Color(0.78f, 0.09f, 0.23f, 1f);
    [Tooltip("체크하면 기력 게이지를 픽셀 한 줄 단위로 줄인다 (도트 느낌 유지)")]
    [SerializeField] private bool snapStaminaToPixels = true;

    [Header("생성된 UI (자동으로 채워짐)")]
    [SerializeField] private OrganHudIcon_JCY eyeIcon;
    [SerializeField] private Image staminaFill;
    [SerializeField] private Image[] diamonds;

    private int shownDegree = -1;
    private static Sprite diamondSprite;

    private void Awake()
    {
        if (organ == null)
            organ = FindFirstObjectByType<Eye_JCY>();

        if (eyeIcon == null)
            Debug.LogWarning($"{name}: HUD가 아직 만들어지지 않았습니다. 컴포넌트 ⋮ 메뉴의 'HUD 만들기 (다시 만들기)'를 눌러주세요.", this);
        else
            eyeIcon.SetOrgan(organ);

        if (diamonds != null)
        {
            Sprite sprite = GetDiamondSprite();
            foreach (Image diamond in diamonds)
            {
                if (diamond == null) continue;
                diamond.sprite = sprite;
                diamond.color = diamondFilledColor;
                diamond.enabled = false;
            }
        }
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
        {
            float ratio = Mathf.Clamp01(organ.Stamina / organ.MaxStamina);
            if (snapStaminaToPixels && staminaFill.sprite != null)
            {
                float rows = staminaFill.sprite.rect.height;
                ratio = Mathf.Ceil(ratio * rows) / rows; // 조금이라도 남아 있으면 한 줄은 보이게
            }
            staminaFill.fillAmount = ratio;
        }
    }

    private void RefreshDiamonds(int degree)
    {
        if (diamonds == null)
            return;

        for (int i = 0; i < diamonds.Length; i++)
        {
            if (diamonds[i] != null)
                diamonds[i].enabled = i < degree;
        }
    }

    // 다이아 안쪽 채우기용 5x5 마름모 스프라이트 (런타임 생성)
    private static Sprite GetDiamondSprite()
    {
        if (diamondSprite != null)
            return diamondSprite;

        Texture2D texture = new Texture2D(DiamondInnerSize, DiamondInnerSize, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "HudDiamondFill"
        };
        int c = DiamondInnerSize / 2;
        for (int y = 0; y < DiamondInnerSize; y++)
        for (int x = 0; x < DiamondInnerSize; x++)
            texture.SetPixel(x, y, Mathf.Abs(x - c) + Mathf.Abs(y - c) <= c ? Color.white : Color.clear);
        texture.Apply();

        diamondSprite = Sprite.Create(texture, new Rect(0, 0, DiamondInnerSize, DiamondInnerSize), new Vector2(0.5f, 0.5f), 100f);
        diamondSprite.name = "HudDiamondFill";
        return diamondSprite;
    }

#if UNITY_EDITOR
    // 컴포넌트를 처음 붙이면 HUD를 만든다
    private void Reset()
    {
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null)
                BuildHud();
        };
    }

    [ContextMenu("HUD 만들기 (다시 만들기)")]
    private void BuildHud()
    {
        if (!PrepareAsepriteImport())
            return;

        if (!ReadAsepriteInfo(out Vector2 canvasSize, out float[] frameDurations))
            return;

        Dictionary<string, List<Sprite>> layers = LoadLayerSprites();
        Sprite frameSprite = FirstSprite(layers, FrameLayer);
        Sprite staminaSprite = FirstSprite(layers, StaminaLayer);
        Sprite vineSprite = FirstSprite(layers, VineLayer);
        layers.TryGetValue(EyeLayer, out List<Sprite> eyeFrames);

        if (frameSprite == null || staminaSprite == null || eyeFrames == null || eyeFrames.Count == 0)
        {
            Debug.LogError($"[OrganHudPanel_JCY] {AsepritePath} 에서 레이어 스프라이트를 찾지 못했습니다. " +
                           $"레이어 이름({FrameLayer}, {EyeLayer}, {StaminaLayer}, {VineLayer})을 확인하세요.", this);
            return;
        }

        UnityEditor.Undo.RegisterFullObjectHierarchyUndo(gameObject, "Build Organ HUD");

        // 이전에 만든 자식 정리
        for (int i = transform.childCount - 1; i >= 0; i--)
            UnityEditor.Undo.DestroyObjectImmediate(transform.GetChild(i).gameObject);

        // 루트: 화면 오른쪽 위 고정
        RectTransform root = (RectTransform)transform;
        root.anchorMin = root.anchorMax = new Vector2(1f, 1f);
        root.pivot = new Vector2(1f, 1f);
        root.anchoredPosition = new Vector2(-margin.x, -margin.y);
        root.sizeDelta = canvasSize * pixelScale;
        root.localScale = Vector3.one;

        // aseprite 레이어 순서 그대로 (아래 → 위)
        CreateLayerImage("Frame", frameSprite, canvasSize);

        Image eyeImage = CreateLayerImage("Eye", eyeFrames[0], canvasSize);
        eyeIcon = eyeImage.gameObject.AddComponent<OrganHudIcon_JCY>();
        eyeIcon.SetFramesEditor(eyeFrames.ToArray(), frameDurations);
        foreach (Sprite eyeFrame in eyeFrames)
        {
            if (eyeFrame.rect.size != eyeFrames[0].rect.size || eyeFrame.pivot != eyeFrames[0].pivot)
                Debug.LogWarning($"[OrganHudPanel_JCY] 눈 사진 프레임 크기/위치가 서로 다릅니다 ({eyeFrame.name}). 애니메이션 중 위치가 어긋날 수 있습니다.", this);
        }

        Image staminaBack = CreateLayerImage("StaminaBack", staminaSprite, canvasSize);
        staminaBack.color = staminaEmptyColor;

        staminaFill = CreateLayerImage("StaminaFill", staminaSprite, canvasSize);
        staminaFill.type = Image.Type.Filled;
        staminaFill.fillMethod = Image.FillMethod.Vertical;
        staminaFill.fillOrigin = (int)Image.OriginVertical.Bottom;
        staminaFill.fillAmount = 1f;

        if (vineSprite != null)
            CreateLayerImage("Vine", vineSprite, canvasSize);

        diamonds = new Image[DiamondInnerPos.Length];
        for (int i = 0; i < DiamondInnerPos.Length; i++)
        {
            diamonds[i] = CreateImage($"Diamond_{i}", null, DiamondInnerPos[i], new Vector2(DiamondInnerSize, DiamondInnerSize));
            diamonds[i].color = diamondFilledColor;
            diamonds[i].enabled = false; // 플레이 중 변형 단계만큼 켜짐
        }

        UnityEditor.EditorUtility.SetDirty(this);
        Debug.Log($"[OrganHudPanel_JCY] HUD 생성 완료 (캔버스 {canvasSize.x}x{canvasSize.y}, 배율 {pixelScale})", this);
    }

    // 레이어를 따로 쓰려면 aseprite 를 '레이어별' 로 임포트해야 한다. 아니면 설정을 바꾸고 다시 임포트.
    private bool PrepareAsepriteImport()
    {
        var importer = UnityEditor.AssetImporter.GetAtPath(AsepritePath) as UnityEditor.U2D.Aseprite.AsepriteImporter;
        if (importer == null)
        {
            Debug.LogError($"[OrganHudPanel_JCY] aseprite 파일을 찾지 못했습니다: {AsepritePath}", this);
            return false;
        }

        bool changed = false;
        if (importer.layerImportMode != UnityEditor.U2D.Aseprite.LayerImportModes.IndividualLayers)
        {
            importer.layerImportMode = UnityEditor.U2D.Aseprite.LayerImportModes.IndividualLayers;
            changed = true;
        }
        // 스프라이트 pivot 으로 캔버스 위치를 계산하므로 캔버스 기준 / 아래 가운데로 고정
        if (importer.pivotSpace != UnityEditor.U2D.Aseprite.PivotSpaces.Canvas)
        {
            importer.pivotSpace = UnityEditor.U2D.Aseprite.PivotSpaces.Canvas;
            changed = true;
        }
        if (importer.pivotAlignment != SpriteAlignment.BottomCenter)
        {
            importer.pivotAlignment = SpriteAlignment.BottomCenter;
            changed = true;
        }

        if (changed)
        {
            Debug.Log($"[OrganHudPanel_JCY] {AsepritePath} 를 레이어별(Individual Layers) 임포트로 변경합니다.", this);
            importer.SaveAndReimport();
        }
        return true;
    }

    // aseprite 파일 헤더에서 캔버스 크기와 프레임 시간(ms) 읽기
    private bool ReadAsepriteInfo(out Vector2 canvasSize, out float[] frameDurations)
    {
        canvasSize = Vector2.zero;
        frameDurations = null;
        try
        {
            byte[] bytes = System.IO.File.ReadAllBytes(AsepritePath);
            int frameCount = System.BitConverter.ToUInt16(bytes, 6);
            canvasSize = new Vector2(System.BitConverter.ToUInt16(bytes, 8), System.BitConverter.ToUInt16(bytes, 10));

            frameDurations = new float[frameCount];
            int offset = 128;
            for (int i = 0; i < frameCount; i++)
            {
                int frameBytes = (int)System.BitConverter.ToUInt32(bytes, offset);
                frameDurations[i] = System.BitConverter.ToUInt16(bytes, offset + 8) / 1000f;
                offset += frameBytes;
            }
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[OrganHudPanel_JCY] aseprite 파일 읽기 실패: {e.Message}", this);
            return false;
        }
    }

    // "기력_Frame_2" → 레이어 "기력" 의 2번 프레임. 프레임이 1개뿐이면 이름이 레이어 이름 그대로.
    private static Dictionary<string, List<Sprite>> LoadLayerSprites()
    {
        var sorted = new SortedDictionary<string, SortedList<int, Sprite>>();
        foreach (Object asset in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(AsepritePath))
        {
            if (!(asset is Sprite sprite))
                continue;

            string layerName = sprite.name;
            int frame = 0;
            int mark = sprite.name.LastIndexOf("_Frame_", System.StringComparison.Ordinal);
            if (mark >= 0 && int.TryParse(sprite.name.Substring(mark + 7), out int parsed))
            {
                layerName = sprite.name.Substring(0, mark);
                frame = parsed;
            }

            if (!sorted.TryGetValue(layerName, out SortedList<int, Sprite> frames))
                sorted[layerName] = frames = new SortedList<int, Sprite>();
            frames[frame] = sprite;
        }

        var result = new Dictionary<string, List<Sprite>>();
        foreach (var pair in sorted)
            result[pair.Key] = new List<Sprite>(pair.Value.Values);
        return result;
    }

    private static Sprite FirstSprite(Dictionary<string, List<Sprite>> layers, string layerName)
    {
        return layers.TryGetValue(layerName, out List<Sprite> frames) && frames.Count > 0 ? frames[0] : null;
    }

    // 레이어 스프라이트를 aseprite 캔버스의 원래 위치에 배치
    // (캔버스 기준 pivot = 캔버스 아래 가운데 - 스프라이트 왼쪽 아래 위치)
    private Image CreateLayerImage(string objectName, Sprite sprite, Vector2 canvasSize)
    {
        Vector2 bottomLeft = new Vector2(canvasSize.x * 0.5f, 0f) - sprite.pivot;
        Vector2 size = sprite.rect.size;
        Vector2 topLeft = new Vector2(bottomLeft.x, canvasSize.y - (bottomLeft.y + size.y));
        return CreateImage(objectName, sprite, topLeft, size);
    }

    // pos: aseprite 캔버스 기준 왼쪽 위 좌표(픽셀)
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

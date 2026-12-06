using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 사망 씬(Death)에서 죽는 연출이 끝나면 아래 두 버튼을 띄운다.
/// - [타이틀로]            : 타이틀 씬(Intro)으로 나간다
/// - [세이브 파일로 이어하기] : 세이브 파일을 고르는 창(SaveMenuUI_JCY 타이틀 모드)을 띄워서 고른 파일로 이어한다
///                           (죽는 순간 저장된 AutoSave 도 목록에 있다)
///
/// 씬에 따로 놓지 않아도 사망 씬이 로드되면 자동으로 만들어진다 (씬 파일은 건드리지 않음).
/// 그림은 SaveMenuUI_JCY 와 같은 Resources/SaveUI 스프라이트를 쓴다.
/// </summary>
public class DeathMenu_JCY : MonoBehaviour
{
    private const string SpriteFolder = "SaveUI/";

    private static readonly Color TextColor = new Color32(0xEC, 0xF1, 0xFA, 0xFF);
    private static readonly Color HoverTextColor = new Color32(0x3A, 0x26, 0x12, 0xFF);
    private static readonly Color DisabledTextColor = new Color32(0x6A, 0x6F, 0x7E, 0xFF);

    [Header("씬")]
    [Tooltip("타이틀 씬 이름 (Build Settings 에 있어야 함). 못 찾으면 0번 씬으로 간다")]
    [SerializeField] private string titleSceneName = "Intro";

    [Header("나타나는 시간")]
    [Tooltip("사망 연출(약 6초)이 끝난 뒤에 버튼을 띄운다")]
    [SerializeField, Min(0f)] private float showDelaySeconds = 6f;
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.6f;

    [Header("문구")]
    [SerializeField] private string titleText = "타이틀로";
    [SerializeField] private string continueText = "세이브 파일로 이어하기";

    [Header("모양")]
    [Tooltip("비우면 게임에서 쓰는 한글 폰트(NanumSquareRound → HCRDotum 순)를 찾아 쓴다")]
    [SerializeField] private TMP_FontAsset font;
    [Tooltip("세이브창(800) 보다 아래여야 [이어하기] 창이 버튼 위로 뜬다")]
    [SerializeField] private int sortingOrder = 750;
    [SerializeField, Min(1f)] private float pixelScale = 4f;

    private CanvasGroup group;
    private Button continueButton;
    private TMP_Text continueLabel;
    private bool busy;

    // ───────── 자동 생성 ─────────

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        // 에디터에서 사망 씬을 바로 켠 경우처럼 첫 씬이 사망 씬일 때
        CreateIfDeathScene(SceneManager.GetActiveScene());
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
            CreateIfDeathScene(scene);
    }

    private static void CreateIfDeathScene(Scene scene)
    {
        if (scene.name != PlayerHealth.DeathSceneName)
            return;
        if (FindFirstObjectByType<DeathMenu_JCY>() != null)
            return;

        new GameObject("DeathMenu_JCY").AddComponent<DeathMenu_JCY>();
    }

    // ───────── 시작 ─────────

    private void Start()
    {
        // 죽을 때 시간이 멈춰 있었어도 사망 연출은 흘러가게
        Time.timeScale = 1f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        BuildUI();
        StartCoroutine(ShowRoutine());
    }

    private IEnumerator ShowRoutine()
    {
        yield return new WaitForSecondsRealtime(showDelaySeconds);

        RefreshContinueButton();
        group.blocksRaycasts = true;
        group.interactable = true;

        for (float t = 0f; t < fadeSeconds; t += Time.unscaledDeltaTime)
        {
            group.alpha = t / fadeSeconds;
            yield return null;
        }
        group.alpha = 1f;
    }

    // 세이브 파일이 하나도 없으면 이어하기는 못 누른다 (죽는 순간 AutoSave 가 있으면 보통 항상 있음)
    private void RefreshContinueButton()
    {
        SaveManager_JCY manager = SaveManager_JCY.Instance;
        bool hasSave = manager != null && manager.HasAnySaveFile();
        continueButton.interactable = hasSave;
        continueLabel.color = hasSave ? TextColor : DisabledTextColor;
    }

    // ───────── 버튼 ─────────

    private void OnTitleClicked()
    {
        if (busy)
            return;
        busy = true;

        Time.timeScale = 1f;
        if (!string.IsNullOrEmpty(titleSceneName) && Application.CanStreamedLevelBeLoaded(titleSceneName))
            SceneManager.LoadScene(titleSceneName);
        else
            SceneManager.LoadScene(0);
    }

    private void OnContinueClicked()
    {
        if (busy)
            return;

        // 세이브 파일 고르는 창: 고르면 저장된 씬으로 이동해 위치·아이템·문 상태 등을 복원한다 (Esc·우클릭으로 닫기)
        SaveMenuUI_JCY.OpenTitleLoadMenu();
    }

    // ───────── 화면 만들기 ─────────

    private void BuildUI()
    {
        EnsureEventSystem();

        Sprite buttonSprite = LoadSprite("SaveUI_Button");
        SpriteState states = new SpriteState
        {
            highlightedSprite = LoadSprite("SaveUI_Button_Hover"),
            pressedSprite = LoadSprite("SaveUI_Button_Pressed"),
            selectedSprite = null,
            disabledSprite = LoadSprite("SaveUI_Button_Disabled")
        };
        TMP_FontAsset useFont = FindFont();

        GameObject canvasObject = new GameObject("DeathMenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // 연출이 끝나기 전에는 안 보이고 눌리지도 않는다
        group = canvasObject.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        Button titleButton = CreateButton("TitleButton", canvasObject.transform, titleText, new Vector2(-340f, 150f),
            buttonSprite, states, useFont, out _);
        titleButton.onClick.AddListener(OnTitleClicked);

        continueButton = CreateButton("ContinueButton", canvasObject.transform, continueText, new Vector2(340f, 150f),
            buttonSprite, states, useFont, out continueLabel);
        continueButton.onClick.AddListener(OnContinueClicked);
    }

    private Button CreateButton(string objectName, Transform parent, string label, Vector2 position,
        Sprite sprite, SpriteState states, TMP_FontAsset useFont, out TMP_Text text)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(600f, 112f);

        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        if (sprite != null)
        {
            image.type = Image.Type.Sliced;
            // 테두리 픽셀을 pixelScale 배로 크게 (점 필터라 또렷하게 보인다)
            image.pixelsPerUnitMultiplier = 1f / pixelScale;
        }
        else
        {
            image.color = new Color32(0x14, 0x1C, 0x34, 0xF0);
        }

        Button button = go.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.SpriteSwap;
        button.spriteState = states;
        button.navigation = new Navigation { mode = Navigation.Mode.None };

        GameObject labelObject = new GameObject("Label", typeof(RectTransform));
        labelObject.transform.SetParent(rect, false);
        RectTransform labelRect = (RectTransform)labelObject.transform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;

        TextMeshProUGUI labelText = labelObject.AddComponent<TextMeshProUGUI>();
        if (useFont != null)
            labelText.font = useFont;
        labelText.text = label;
        labelText.fontSize = 44f;
        labelText.alignment = TextAlignmentOptions.Center;
        labelText.color = TextColor;
        labelText.textWrappingMode = TextWrappingModes.NoWrap;
        labelText.raycastTarget = false;
        text = labelText;

        // 마우스를 올리면 베이지색 버튼이 되므로 글자를 어둡게
        EventTrigger trigger = go.AddComponent<EventTrigger>();
        AddTrigger(trigger, EventTriggerType.PointerEnter, () =>
        {
            if (button.interactable)
                labelText.color = HoverTextColor;
        });
        AddTrigger(trigger, EventTriggerType.PointerExit, () =>
        {
            labelText.color = button.interactable ? TextColor : DisabledTextColor;
        });
        button.onClick.AddListener(() => labelText.color = button.interactable ? TextColor : DisabledTextColor);

        return button;
    }

    private static void AddTrigger(EventTrigger trigger, EventTriggerType type, Action action)
    {
        EventTrigger.Entry entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(_ => action());
        trigger.triggers.Add(entry);
    }

    private static Sprite LoadSprite(string spriteName)
    {
        Sprite sprite = Resources.Load<Sprite>(SpriteFolder + spriteName);
        if (sprite == null)
            Debug.LogWarning($"[DeathMenu_JCY] Resources/{SpriteFolder}{spriteName} 스프라이트를 찾지 못했습니다 (Texture Type 이 Sprite 인지 확인).");
        return sprite;
    }

    private TMP_FontAsset FindFont()
    {
        if (font != null)
            return font;

        TMP_FontAsset fallback = null;
        foreach (TMP_FontAsset asset in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
        {
            if (asset.name.Contains("NanumSquareRound"))
                return asset;
            if (fallback == null && asset.name.Contains("HCRDotum"))
                fallback = asset;
        }
        if (fallback != null)
            return fallback;

        foreach (TMP_Text existing in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (existing.font != null)
                return existing.font;
        }
        return TMP_Settings.defaultFontAsset;
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null || FindFirstObjectByType<EventSystem>() != null)
            return;

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }
}

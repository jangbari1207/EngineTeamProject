using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class DeathMenu_JCY : MonoBehaviour
{
    private const string SpriteFolder = "SaveUI/";

    private static readonly Color TextColor = Color.white;
    private static readonly Color DisabledTextColor = new Color(1f, 1f, 1f, 0.35f);
    private static readonly Color BandColor = new Color(1f, 0.33773577f, 0.33773577f, 0.1254902f);
    private static readonly Color NormalTint = new Color(1f, 1f, 1f, 0f);
    private static readonly Color HighlightTint = new Color(0.6301887f, 0.14625129f, 0.14625129f, 1f);
    private static readonly Color PressedTint = new Color(1f, 0f, 0f, 1f);

    [Header("씬")]
    [Tooltip("타이틀 씬 이름 (Build Settings 에 있어야 함). 못 찾으면 0번 씬으로 간다")]
    [SerializeField] private string titleSceneName = "Intro";

    [Header("나타나는 시간")]
    [Tooltip("사망 연출(약 6초)이 끝난 뒤에 버튼을 띄운다")]
    [SerializeField, Min(0f)] private float showDelaySeconds = 6f;
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.6f;

    [Header("문구")]
    [SerializeField] private string titleText = "Title";
    [SerializeField] private string continueText = "Save";

    [Header("모양")]
    [Tooltip("타이틀 버튼과 같은 폰트 (Scapholene SDF). 비우면 이름으로 찾아 쓴다")]
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private float buttonFontSize = 66.8f;
    [SerializeField] private Vector2 buttonSize = new Vector2(394.5f, 83.5f);
    [Tooltip("세이브창(800) 보다 아래여야 [이어하기] 창이 버튼 위로 뜬다")]
    [SerializeField] private int sortingOrder = 750;
    [SerializeField, Min(1f)] private float pixelScale = 4f;

    private CanvasGroup group;
    private Button continueButton;
    private TMP_Text continueLabel;
    private bool busy;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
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

    private void Start()
    {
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

    private void RefreshContinueButton()
    {
        SaveManager_JCY manager = SaveManager_JCY.Instance;
        bool hasSave = manager != null && manager.HasAnySaveFile();
        continueButton.interactable = hasSave;
        continueLabel.color = hasSave ? TextColor : DisabledTextColor;
        if (!hasSave)
        {
            ColorBlock c = continueButton.colors;
            c.disabledColor = NormalTint;
            continueButton.colors = c;
        }
    }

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

        SaveMenuUI_JCY.OpenTitleLoadMenu();
    }

    private void BuildUI()
    {
        EnsureEventSystem();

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

        group = canvasObject.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        Button titleButton = CreateButton("TitleButton", canvasObject.transform, titleText, new Vector2(-340f, 150f),
            useFont, out _);
        titleButton.onClick.AddListener(OnTitleClicked);

        continueButton = CreateButton("ContinueButton", canvasObject.transform, continueText, new Vector2(340f, 150f),
            useFont, out continueLabel);
        continueButton.onClick.AddListener(OnContinueClicked);
    }

    private Button CreateButton(string objectName, Transform parent, string label, Vector2 position,
        TMP_FontAsset useFont, out TMP_Text text)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = position;
        rect.sizeDelta = buttonSize;

        Image image = go.GetComponent<Image>();
        image.sprite = UIEllipseSprite.Get();
        image.color = BandColor;

        Button button = go.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = button.colors;
        colors.normalColor = NormalTint;
        colors.highlightedColor = HighlightTint;
        colors.pressedColor = PressedTint;
        colors.selectedColor = NormalTint;
        colors.disabledColor = NormalTint;
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.1f;
        button.colors = colors;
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
        labelText.fontSize = buttonFontSize;
        labelText.alignment = TextAlignmentOptions.Center;
        labelText.color = TextColor;
        labelText.textWrappingMode = TextWrappingModes.NoWrap;
        labelText.raycastTarget = false;
        text = labelText;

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

        foreach (TMP_FontAsset asset in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
        {
            if (asset.name.Contains("Scapholene"))
                return asset;
        }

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

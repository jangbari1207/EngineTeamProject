using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 설정창 사운드 슬라이더 3개 (전체 / 배경음 / 효과음). 임시 배치용.
/// 한 줄 = 왼쪽 이름 + 오른쪽 얇은 색 막대(채워진 만큼 볼륨) + 막대 위 가운데 "100%".
/// 설정창 패널(SettingCanvas 의 Image)에 붙여두면 게임 시작 때 자식으로 UI를 만든다.
/// 볼륨 조절/저장은 각 슬라이더의 SoundVolumeSlider 가 SoundManager 로 처리한다.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class SoundSettingsPanel_JCY : MonoBehaviour
{
    private const string ContainerName = "SoundSliders";

    [Header("폰트 (비우면 패널에 있는 글자의 폰트를 사용)")]
    [SerializeField] private TMP_FontAsset font;

    [Header("배치")]
    [Tooltip("패널 가운데 기준 위치")]
    [SerializeField] private Vector2 position = new Vector2(0f, 0f);
    [SerializeField] private float labelWidth = 380f;
    [Tooltip("이름 글씨(전체 볼륨 등)를 줄 왼쪽에서 얼마나 띄울지 (x, y)")]
    [SerializeField] private Vector2 labelOffset = Vector2.zero;
    [SerializeField] private float barWidth = 460f;
    [SerializeField] private float rowHeight = 60f;
    [SerializeField] private float rowSpacing = 16f;
    [SerializeField] private float barThickness = 8f;
    [SerializeField] private float fontSize = 40f;

    [Header("색")]
    [SerializeField] private Color textColor = new Color(0.93f, 0.91f, 0.88f, 1f);
    [SerializeField] private Color emptyBarColor = new Color(0.22f, 0.2f, 0.24f, 1f);
    [SerializeField] private Color masterBarColor = new Color(0.72f, 0.22f, 0.12f, 1f);
    [SerializeField] private Color channelBarColor = new Color(0.72f, 0.47f, 0.95f, 1f);

    private Slider[] sliders;
    private TMP_Text[] valueTexts;
    private int[] shownPercents;

    private void Awake()
    {
        Build();
    }

    // 슬라이더 값이 바뀌면 "NN%" 갱신 (SoundVolumeSlider 가 알림 없이 값을 넣는 경우도 있어서 매 프레임 확인)
    private void Update()
    {
        if (sliders == null)
            return;

        for (int i = 0; i < sliders.Length; i++)
        {
            if (sliders[i] == null || valueTexts[i] == null)
                continue;

            int percent = Mathf.RoundToInt(sliders[i].normalizedValue * 100f);
            if (percent == shownPercents[i])
                continue;

            shownPercents[i] = percent;
            valueTexts[i].text = percent + "%";
        }
    }

    private void Build()
    {
        // 예전에 에디터에서 만들어 둔 것이 있으면 지우고 새로 만든다
        Transform old = transform.Find(ContainerName);
        if (old != null)
            Destroy(old.gameObject);

        TMP_FontAsset useFont = font != null ? font : FindPanelFont();

        string[] labels = { "전체 볼륨", "배경음 볼륨", "효과음 볼륨" };
        SoundChannel[] channels = { SoundChannel.Master, SoundChannel.BGM, SoundChannel.SFX };

        float width = labelWidth + barWidth;
        float height = labels.Length * rowHeight + (labels.Length - 1) * rowSpacing;

        RectTransform container = CreateRect(ContainerName, transform);
        container.anchorMin = container.anchorMax = new Vector2(0.5f, 0.5f);
        container.pivot = new Vector2(0.5f, 0.5f);
        container.anchoredPosition = position;
        container.sizeDelta = new Vector2(width, height);

        sliders = new Slider[labels.Length];
        valueTexts = new TMP_Text[labels.Length];
        shownPercents = new int[labels.Length];
        for (int i = 0; i < labels.Length; i++)
        {
            shownPercents[i] = -1;
            float y = -i * (rowHeight + rowSpacing);
            Color barColor = channels[i] == SoundChannel.Master ? masterBarColor : channelBarColor;
            CreateRow(container, labels[i], channels[i], barColor, y, useFont, out sliders[i], out valueTexts[i]);
        }
    }

    private void CreateRow(RectTransform parent, string label, SoundChannel channel, Color barColor, float y,
        TMP_FontAsset useFont, out Slider slider, out TMP_Text valueText)
    {
        RectTransform row = CreateRect($"Row_{channel}", parent);
        SetTopLeft(row, new Vector2(0f, y), new Vector2(labelWidth + barWidth, rowHeight));

        // 이름
        TMP_Text labelText = CreateText("Label", row, label, useFont, TextAlignmentOptions.MidlineLeft);
        SetTopLeft(labelText.rectTransform, labelOffset, new Vector2(labelWidth, rowHeight));

        // 슬라이더 오브젝트는 다 만든 뒤에 켠다 (SoundVolumeSlider 의 Awake/OnEnable 이 채널 설정 후 실행되도록)
        RectTransform sliderRect = CreateRect("Slider", row);
        sliderRect.gameObject.SetActive(false);
        SetTopLeft(sliderRect, new Vector2(labelWidth, 0f), new Vector2(barWidth, rowHeight));

        // 막대 영역 전체를 눌러서 조절할 수 있게 투명 이미지로 클릭 받음
        Image hitArea = sliderRect.gameObject.AddComponent<Image>();
        hitArea.color = new Color(0f, 0f, 0f, 0f);

        // 빈 막대 (아래쪽 얇은 선)
        RectTransform background = CreateRect("Background", sliderRect);
        SetBottomLine(background);
        Image backgroundImage = background.gameObject.AddComponent<Image>();
        backgroundImage.color = emptyBarColor;
        backgroundImage.raycastTarget = false;

        // 채워진 막대
        RectTransform fillArea = CreateRect("Fill Area", sliderRect);
        SetBottomLine(fillArea);
        RectTransform fill = CreateRect("Fill", fillArea);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.sizeDelta = Vector2.zero;
        Image fillImage = fill.gameObject.AddComponent<Image>();
        fillImage.color = barColor;
        fillImage.raycastTarget = false;

        // 막대 위 가운데 퍼센트
        valueText = CreateText("Value", sliderRect, "100%", useFont, TextAlignmentOptions.Center);
        RectTransform valueRect = valueText.rectTransform;
        valueRect.anchorMin = Vector2.zero;
        valueRect.anchorMax = Vector2.one;
        valueRect.offsetMin = new Vector2(0f, barThickness * 0.5f);
        valueRect.offsetMax = Vector2.zero;

        slider = sliderRect.gameObject.AddComponent<Slider>();
        slider.targetGraphic = hitArea;
        slider.transition = Selectable.Transition.None;
        slider.fillRect = fill;
        slider.handleRect = null;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.SetValueWithoutNotify(1f);

        SoundVolumeSlider volume = sliderRect.gameObject.AddComponent<SoundVolumeSlider>();
        volume.channel = channel;

        sliderRect.gameObject.SetActive(true);
    }

    // 패널에 이미 있는 글자와 같은 폰트를 쓴다 (한글 폰트)
    private TMP_FontAsset FindPanelFont()
    {
        foreach (TMP_Text text in GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.font != null)
                return text.font;
        }
        return TMP_Settings.defaultFontAsset;
    }

    private TMP_Text CreateText(string objectName, Transform parent, string content, TMP_FontAsset useFont, TextAlignmentOptions alignment)
    {
        RectTransform rect = CreateRect(objectName, parent);
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (useFont != null)
            text.font = useFont;
        text.text = content;
        text.fontSize = fontSize;
        text.color = textColor;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }

    private RectTransform CreateRect(string objectName, Transform parent)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    // 부모 왼쪽 위 기준으로 배치
    private static void SetTopLeft(RectTransform rect, Vector2 pos, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;
    }

    // 부모 아래쪽에 가로로 꽉 찬 얇은 선
    private void SetBottomLine(RectTransform rect)
    {
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 4f);
        rect.sizeDelta = new Vector2(0f, barThickness);
    }
}

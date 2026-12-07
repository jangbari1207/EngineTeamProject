using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 타이틀 화면의 [Continue] 를 없애고, [Play] 를 누르면 [이어하기] [새로하기] 두 개가 뜨게 한다.
/// - [이어하기] : [Play] 자리. 세이브 파일을 고르는 창이 열린다 (세이브가 없으면 누를 수 없음).
/// - [새로하기] : 원래 [Continue] 자리. [Play] 의 OnClick 에 연결된 동작(씬 이동)을 그대로 한다.
/// 씬에 붙일 필요 없음. 타이틀 씬이 로드될 때 자동으로 적용된다 (씬 파일은 고치지 않는다).
/// </summary>
public static class TitlePlayMenu_JCY
{
    private const string TitleSceneName = "Intro";
    private const string PlayButtonName = "PlayBtn";
    private const string ContinueText = "이어하기";
    private const string NewGameText = "새로하기";
    private const string KoreanFontName = "NanumSquareRound";
    private const float DisabledTextAlpha = 0.35f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != TitleSceneName)
            return;

        Button play = FindPlayButton(scene);
        if (play == null)
        {
            Debug.LogWarning($"[TitlePlayMenu_JCY] 타이틀 씬에서 '{PlayButtonName}' 버튼을 찾지 못했습니다.");
            return;
        }

        Build(play);
    }

    private static Button FindPlayButton(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
            {
                if (button.name == PlayButtonName)
                    return button;
            }
        }
        return null;
    }

    private static void Build(Button play)
    {
        RectTransform playRect = (RectTransform)play.transform;

        // 원래 [Continue] 는 [Play] 의 자식 버튼. 그 간격을 두 번째 선택지 위치로 쓴다
        Vector2 gap = new Vector2(0f, -playRect.sizeDelta.y * 2f * playRect.localScale.y);
        foreach (Transform child in playRect)
        {
            if (child.GetComponent<Button>() == null)
                continue;

            gap = Vector2.Scale(((RectTransform)child).anchoredPosition, playRect.localScale);
            child.gameObject.SetActive(false);
        }

        Button continueChoice = CreateChoice(play, "ContinueChoice", ContinueText, Vector2.zero);
        Button newGameChoice = CreateChoice(play, "NewGameChoice", NewGameText, gap);

        // [이어하기] : 씬 이동 대신 세이브창 열기 (세이브가 없으면 비활성화)
        continueChoice.onClick = new Button.ButtonClickedEvent();
        continueChoice.gameObject.AddComponent<TitleContinueButton_JCY>();
        ColorBlock colors = continueChoice.colors;
        colors.disabledColor = colors.normalColor;
        continueChoice.colors = colors;

        // [Play] : 누르면 자기는 숨고 두 선택지를 보여 준다
        play.onClick = new Button.ButtonClickedEvent();
        play.onClick.AddListener(() =>
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);

            play.gameObject.SetActive(false);
            continueChoice.gameObject.SetActive(true);
            newGameChoice.gameObject.SetActive(true);

            TMP_Text label = continueChoice.GetComponentInChildren<TMP_Text>(true);
            if (label != null && !continueChoice.interactable)
                label.alpha = DisabledTextAlpha;
        });
    }

    // [Play] 를 복사해 선택지 버튼을 만든다 (모양·마우스 효과 동일, 처음에는 숨김)
    private static Button CreateChoice(Button play, string objectName, string text, Vector2 offset)
    {
        GameObject go = Object.Instantiate(play.gameObject, play.transform.parent);
        go.name = objectName;
        go.SetActive(false);

        // 같이 복사된 [Continue] 자식은 지운다
        foreach (Button child in go.GetComponentsInChildren<Button>(true))
        {
            if (child.gameObject != go)
                Object.Destroy(child.gameObject);
        }

        ((RectTransform)go.transform).anchoredPosition += offset;

        TMP_Text label = go.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            // 타이틀의 영어 폰트에는 한글이 없어서 한글 폰트로 바꾼다
            TMP_FontAsset font = FindKoreanFont();
            if (font != null)
                label.font = font;
            label.text = text;
        }

        return go.GetComponent<Button>();
    }

    private static TMP_FontAsset FindKoreanFont()
    {
        foreach (TMP_FontAsset asset in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
        {
            if (asset.name.Contains(KoreanFontName))
                return asset;
        }
        return null;
    }
}

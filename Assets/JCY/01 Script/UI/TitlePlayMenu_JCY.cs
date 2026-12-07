using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class TitlePlayMenu_JCY
{
    private const string TitleSceneName = "Intro";
    private const string PlayButtonName = "PlayBtn";
    private const string ContinueText = "Continue";
    private const string NewGameText = "New Game";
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

        Vector2 gap = new Vector2(0f, -playRect.sizeDelta.y * 2f * playRect.localScale.y);
        foreach (Transform child in playRect)
        {
            if (child.GetComponent<Button>() == null)
                continue;

            gap = Vector2.Scale(((RectTransform)child).anchoredPosition, playRect.localScale);
            child.gameObject.SetActive(false);
        }

        Vector2 continueOffset = -gap;
        Vector2 newGameOffset = Vector2.zero;
        Button continueChoice = CreateChoice(play, "ContinueChoice", ContinueText);
        Button newGameChoice = CreateChoice(play, "NewGameChoice", NewGameText);

        continueChoice.onClick = new Button.ButtonClickedEvent();
        continueChoice.gameObject.AddComponent<TitleContinueButton_JCY>();
        ColorBlock colors = continueChoice.colors;
        colors.disabledColor = colors.normalColor;
        continueChoice.colors = colors;

        play.onClick = new Button.ButtonClickedEvent();
        play.onClick.AddListener(() =>
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);

            Vector2 at = playRect.anchoredPosition;
            ((RectTransform)continueChoice.transform).anchoredPosition = at + continueOffset;
            ((RectTransform)newGameChoice.transform).anchoredPosition = at + newGameOffset;

            play.gameObject.SetActive(false);
            continueChoice.gameObject.SetActive(true);
            newGameChoice.gameObject.SetActive(true);

            TMP_Text label = continueChoice.GetComponentInChildren<TMP_Text>(true);
            if (label != null && !continueChoice.interactable)
                label.alpha = DisabledTextAlpha;
        });
    }

    private static Button CreateChoice(Button play, string objectName, string text)
    {
        GameObject go = Object.Instantiate(play.gameObject, play.transform.parent);
        go.name = objectName;
        go.SetActive(false);

        foreach (Button child in go.GetComponentsInChildren<Button>(true))
        {
            if (child.gameObject != go)
                Object.Destroy(child.gameObject);
        }

        TMP_Text label = go.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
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

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneFader : MonoBehaviour
{
    public static float fadeOutTime = 0.8f;  
    public static float fadeInTime = 0.8f;   

    static SceneFader _instance;
    Image _image;
    bool _busy;

    public static bool IsFading => _instance != null && _instance._busy;

    static SceneFader Get()
    {
        if (_instance != null) return _instance;

        GameObject go = new GameObject("SceneFader");
        DontDestroyOnLoad(go);
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;              
        go.AddComponent<GraphicRaycaster>();

        GameObject img = new GameObject("Black");
        img.transform.SetParent(go.transform, false);
        Image image = img.AddComponent<Image>();
        image.color = new Color(0, 0, 0, 0);
        image.raycastTarget = false;
        RectTransform rt = image.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        _instance = go.AddComponent<SceneFader>();
        _instance._image = image;
        return _instance;
    }

    public static void Load(int buildIndex, Action beforeLoad = null)
    {
        SceneFader f = Get();
        if (f._busy) return;                      
        f.StartCoroutine(f.FadeAndLoad(buildIndex, beforeLoad));
    }

    IEnumerator FadeAndLoad(int buildIndex, Action beforeLoad)
    {
        _busy = true;
        _image.raycastTarget = true;             

        if (SoundManager.Instance != null)
            SoundManager.Instance.StopBGM(fadeOutTime);

        yield return Fade(0f, 1f, fadeOutTime);

        beforeLoad?.Invoke();
        AsyncOperation op = SceneManager.LoadSceneAsync(buildIndex);
        while (op != null && !op.isDone) yield return null;
        yield return null;                        

        yield return Fade(1f, 0f, fadeInTime);

        _image.raycastTarget = false;
        _busy = false;
    }

    IEnumerator Fade(float from, float to, float time)
    {
        float t = 0f;
        while (t < time)
        {
            t += Time.unscaledDeltaTime;           
            float k = Mathf.Clamp01(t / time);
            k = k * k * (3f - 2f * k);             
            _image.color = new Color(0, 0, 0, Mathf.Lerp(from, to, k));
            yield return null;
        }
        _image.color = new Color(0, 0, 0, to);
    }
}

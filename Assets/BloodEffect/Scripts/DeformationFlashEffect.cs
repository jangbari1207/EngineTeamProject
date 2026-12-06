using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class DeformationFlashEffect : MonoBehaviour
{
    [Header("UI 연결 (프리팹 안의 오브젝트)")]
    [Tooltip("화면 전체를 덮는 붉은 테두리 이미지")]
    [SerializeField] private RawImage image;
    [SerializeField] private Color color = new Color(0.55f, 0f, 0f, 1f);

    [Header("모양 / 시간")]
    [Tooltip("테두리 이미지 크기 (클수록 테두리가 얇음). 단계와 상관없이 고정")]
    [SerializeField, Min(1f)] private float scale = 1.3f;
    [Tooltip("나타나는 데 걸리는 시간 (초)")]
    [SerializeField, Min(0f)] private float fadeIn = 0.1f;
    [Tooltip("최대 진하기로 유지되는 시간 (초). 이후 서서히 사라짐")]
    [SerializeField, Min(0f)] private float hold = 0.4f;
    [Tooltip("진하기 상한")]
    [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.85f;

    private static DeformationFlashEffect _instance;

    private float _peak;
    private float _fadeOut;
    private float _timer = -1f;

    public static void Play(float alpha, float fadeOutDuration)
    {
        if (_instance == null) return;
        _instance._peak = Mathf.Clamp01(alpha);
        _instance._fadeOut = Mathf.Max(0.01f, fadeOutDuration);
        _instance._timer = 0f;
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(this);
            return;
        }
        _instance = this;
        image.rectTransform.localScale = new Vector3(scale, scale, 1f);
        SetAlpha(0f);
    }

    private void OnEnable() => SceneManager.sceneLoaded += HandleSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= HandleSceneLoaded;

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }

    private void HandleSceneLoaded(Scene s, LoadSceneMode m) => _timer = -1f;

    private void Update()
    {
        if (image == null || _timer < 0f) return;

        _timer += Time.unscaledDeltaTime;
        image.rectTransform.localScale = new Vector3(scale, scale, 1f);
        SetAlpha(CurrentAlpha());
    }

    private float CurrentAlpha()
    {
        float t = _timer;
        if (t < fadeIn)
            return _peak * t / fadeIn;
        t -= fadeIn;
        if (t < hold)
            return _peak;
        t -= hold;

        float k = t / _fadeOut;
        if (k >= 1f)
        {
            _timer = -1f;
            return 0f;
        }
        return _peak * (1f - Mathf.SmoothStep(0f, 1f, k));
    }

    private void SetAlpha(float alpha)
    {
        Color c = color;
        c.a = Mathf.Min(alpha, maxAlpha);
        image.color = c;
        image.enabled = c.a > 0f;
    }
}

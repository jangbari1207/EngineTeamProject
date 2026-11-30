using UnityEngine;
using UnityEngine.UI;

public class ScreenFlash_JCY : MonoBehaviour
{
    private static ScreenFlash_JCY _instance;

    private RawImage _image;
    private float _alpha, _targetAlpha;     // 진하기
    private float _spread, _targetSpread;   // 안쪽으로 번진 넓이
    private float _speed = 0.4f;

    public static void SetVignette(Color color, float intensity, float spread, float speed)
    {
        if (_instance == null)
            Create();

        color.a = _instance._alpha;
        _instance._image.color = color;
        _instance._targetAlpha = intensity;
        _instance._targetSpread = spread;
        _instance._speed = speed;
    }

    private static void Create()
    {
        var canvasObj = new GameObject("ScreenFlash_JCY");
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;

        var imageObj = new GameObject("Vignette");
        imageObj.transform.SetParent(canvasObj.transform, false);
        var rect = imageObj.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        _instance = canvasObj.AddComponent<ScreenFlash_JCY>();
        _instance._image = imageObj.AddComponent<RawImage>();
        _instance._image.texture = MakeVignetteTexture();
        _instance._image.raycastTarget = false;
        _instance._image.color = Color.clear;
    }

    private static Texture2D MakeVignetteTexture()
    {
        const int size = 128;
        var tex = new Texture2D(size, size);
        tex.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;   // -1 ~ 1
                float dy = (y + 0.5f) / size * 2f - 1f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 1f, dist));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }

    private void Update()
    {
        _alpha = Mathf.MoveTowards(_alpha, _targetAlpha, _speed * Time.deltaTime);
        _spread = Mathf.MoveTowards(_spread, _targetSpread, _speed * Time.deltaTime);

        Color c = _image.color;
        c.a = _alpha;
        _image.color = c;

        float scale = Mathf.Lerp(1.8f, 1f, _spread);
        _image.rectTransform.localScale = new Vector3(scale, scale, 1f);
    }
}

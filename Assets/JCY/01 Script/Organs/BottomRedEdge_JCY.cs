using UnityEngine;
using UnityEngine.UI;

// 화면 아래쪽에서 위로 올라오는 붉은 영역
public class BottomRedEdge_JCY : MonoBehaviour
{
    private static BottomRedEdge_JCY _instance;

    private RawImage _image;
    private float _alpha, _targetAlpha;     // 진하기
    private float _height, _targetHeight;   // 화면 높이 대비 비율 (0~1)
    private float _speed = 0.5f;

    public static void Set(Color color, float intensity, float height, float speed)
    {
        if (_instance == null)
            Create();

        color.a = _instance._alpha;
        _instance._image.color = color;
        _instance._targetAlpha = intensity;
        _instance._targetHeight = height;
        _instance._speed = speed;
    }

    private static void Create()
    {
        var canvasObj = new GameObject("BottomRedEdge_JCY");
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 899;

        var imageObj = new GameObject("BottomRed");
        imageObj.transform.SetParent(canvasObj.transform, false);
        var rect = imageObj.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        _instance = canvasObj.AddComponent<BottomRedEdge_JCY>();
        _instance._image = imageObj.AddComponent<RawImage>();
        _instance._image.texture = MakeGradientTexture();
        _instance._image.raycastTarget = false;
        _instance._image.color = Color.clear;
    }

    // 아래는 진하고 위로 갈수록 투명해지는 세로 그라데이션
    private static Texture2D MakeGradientTexture()
    {
        const int height = 64;
        var tex = new Texture2D(1, height);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < height; y++)
        {
            float t = (float)y / (height - 1);              // 0 = 아래, 1 = 위
            float a = 1f - Mathf.SmoothStep(0f, 1f, t);
            tex.SetPixel(0, y, new Color(1f, 1f, 1f, a));
        }
        tex.Apply();
        return tex;
    }

    private void Update()
    {
        _alpha = Mathf.MoveTowards(_alpha, _targetAlpha, _speed * Time.deltaTime);
        _height = Mathf.MoveTowards(_height, _targetHeight, _speed * Time.deltaTime);

        Color c = _image.color;
        c.a = _alpha;
        _image.color = c;

        _image.rectTransform.anchorMax = new Vector2(1f, _height);
    }
}

using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class PixelRing_JCY : MonoBehaviour
{
    private const int Thickness = 3;  

    private SpriteRenderer _renderer;
    private float _pixelsPerUnit = 20f;
    private Color _main, _light, _outline, _fill;
    private int _currentRadius = -1;
    private Texture2D _tex;
    private Sprite _sprite;

    public static PixelRing_JCY Create(Transform parent, Color color, float pixelsPerUnit)
    {
        var obj = new GameObject("PixelRing");
        obj.transform.SetParent(parent, false);
        obj.AddComponent<SpriteRenderer>();
        var ring = obj.AddComponent<PixelRing_JCY>();
        ring._pixelsPerUnit = pixelsPerUnit;
        ring._main = color;
        ring._light = Color.Lerp(color, Color.white, 0.55f);
        ring._outline = new Color(color.r * 0.3f, color.g * 0.3f, color.b * 0.4f, color.a);
        ring._fill = new Color(color.r, color.g, color.b, 0.16f);
        return ring;
    }

    private void Awake()
    {
        _renderer = GetComponent<SpriteRenderer>();
        _renderer.sortingOrder = 500;
        _renderer.material = new Material(Shader.Find("Sprites/Default"));   
    }

    public void SetRadius(float units)
    {
        int r = Mathf.Max(1, Mathf.RoundToInt(units * _pixelsPerUnit));
        if (r == _currentRadius)
            return;
        _currentRadius = r;
        Redraw(r);
    }

    private void Redraw(int r)
    {
        int size = 2 * (r + Thickness + 3) + 1;
        float center = size / 2f;
        var pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - center;
                float dy = y + 0.5f - center;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float e = d - r;   // 테두리에서 얼마나 떨어졌는지

                Color c = Color.clear;
                if (Mathf.Abs(e) < Thickness / 2f)
                    c = e < -Thickness / 2f + 1f ? _light : _main;   // 안쪽 1줄은 밝게
                else if (Mathf.Abs(e) < Thickness / 2f + 1f)
                    c = _outline;
                else if (d < r)
                    c = _fill;

                pixels[y * size + x] = c;
            }
        }

        if (_tex != null) Destroy(_tex);
        if (_sprite != null) Destroy(_sprite);

        _tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        _tex.filterMode = FilterMode.Point;
        _tex.wrapMode = TextureWrapMode.Clamp;
        _tex.SetPixels32(pixels);
        _tex.Apply();

        _sprite = Sprite.Create(_tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), _pixelsPerUnit);
        _renderer.sprite = _sprite;
    }

    private void OnDestroy()
    {
        if (_tex != null) Destroy(_tex);
        if (_sprite != null) Destroy(_sprite);
    }
}

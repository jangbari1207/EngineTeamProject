using UnityEngine;
using UnityEngine.Rendering.Universal;

public class EyeWave_JCY : MonoBehaviour
{
    private const int Segments = 64;   

    private LineRenderer _line;
    private Light2D _light;

    private float _radius;
    private float _expandTime;
    private float _fadeTime;
    private float _lightIntensity;
    private Color _color;
    private float _timer;

    public static void Spawn(Vector2 center, float radius, float expandTime, float fadeTime,
                             Color color, float width, float lightIntensity, Light2D torch)
    {
        var wave = new GameObject("EyeWave").AddComponent<EyeWave_JCY>();
        wave.transform.position = center;
        wave._radius = radius;
        wave._expandTime = expandTime;
        wave._fadeTime = fadeTime;
        wave._color = color;
        wave._lightIntensity = lightIntensity;

        wave._line = wave.gameObject.AddComponent<LineRenderer>();
        wave._line.useWorldSpace = false;
        wave._line.loop = true;
        wave._line.positionCount = Segments;
        wave._line.startWidth = width;
        wave._line.endWidth = width;
        wave._line.sortingOrder = 500;
        wave._line.material = new Material(Shader.Find("Sprites/Default"));

        if (lightIntensity > 0f)
        {
            wave._light = wave.gameObject.AddComponent<Light2D>();
            wave._light.lightType = Light2D.LightType.Point;
            wave._light.color = color;
            if (torch != null)
                wave._light.targetSortingLayers = torch.targetSortingLayers;  
        }
    }

    private void Update()
    {
        _timer += Time.deltaTime;

        float r = _radius * Mathf.Clamp01(_timer / _expandTime);
        float alpha = 1f;
        if (_timer > _expandTime)
            alpha = 1f - (_timer - _expandTime) / _fadeTime;

        if (alpha <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        DrawCircle(r);

        Color c = _color;
        c.a = alpha;
        _line.startColor = c;
        _line.endColor = c;

        if (_light != null)
        {
            _light.pointLightOuterRadius = Mathf.Max(0.01f, r);
            _light.pointLightInnerRadius = r * 0.6f;  
            _light.intensity = _lightIntensity * alpha;
        }
    }

    private void DrawCircle(float r)
    {
        for (int i = 0; i < Segments; i++)
        {
            float angle = i * Mathf.PI * 2f / Segments;
            _line.SetPosition(i, new Vector3(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r, 0f));
        }
    }
}

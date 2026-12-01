using UnityEngine;
using UnityEngine.UI;


public class ChaseEdgeEffect_JCY : MonoBehaviour
{
    [Header("색")]
    [SerializeField] private Color32 purple = new Color32(54, 18, 90, 255);
    [SerializeField] private Color32 black = new Color32(7, 2, 12, 255);

    [Header("거리")]
    [SerializeField] private float nearDistance = 1.5f;
    [SerializeField] private float farDistance = 12f;   

    [Header("속도")]
    [SerializeField] private float frameTime = 0.04f;    
    [SerializeField] private float slowBeat = 1.8f;     
    [SerializeField] private float fastBeat = 0.45f;    

    [Header("흔들림")]
    [SerializeField] private float shake = 0.006f;        
    [SerializeField] private float glitchChance = 0.06f;  
    [SerializeField] private float glitchAmount = 0.025f; 

    private const int Width = 320;
    private const int Height = 180;

    private RawImage _image;
    private Texture2D _texture;
    private Color32[] _pixels;
    private float[] _edge;      
    private Enemy[] _enemies;

    private float _alpha;       
    private float _frameTimer;
    private float _beatTimer;
    private float _findTimer;

    private void Awake()
    {
        _image = GetComponent<RawImage>();
        _image.raycastTarget = false;

        _texture = new Texture2D(Width, Height);
        _texture.filterMode = FilterMode.Point;  
        _texture.wrapMode = TextureWrapMode.Clamp;
        _pixels = new Color32[Width * Height];
        _image.texture = _texture;

        _edge = new float[Width * Height];
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                float dx = Mathf.Abs((float)x / Width * 2f - 1f);  
                float dy = Mathf.Abs((float)y / Height * 2f - 1f);  
                _edge[y * Width + x] = Mathf.Pow(Mathf.Pow(dx, 2.4f) + Mathf.Pow(dy, 2.4f), 1f / 2.4f);
            }
        }
    }

    private void Update()
    {
        _findTimer -= Time.deltaTime;
        if (_findTimer <= 0f)
        {
            _findTimer = 1f;
            _enemies = FindObjectsByType<Enemy>(FindObjectsSortMode.None);
        }

        float distance = GetNearestChaseDistance();
        bool chasing = distance >= 0f;

        if (chasing)
            _alpha = Mathf.MoveTowards(_alpha, 1f, Time.deltaTime);
        else
            _alpha = Mathf.MoveTowards(_alpha, 0f, Time.deltaTime);

        if (_alpha <= 0f)
        {
            _image.color = Color.clear;
            return;
        }

        float close = 0f;
        if (chasing)
            close = 1f - Mathf.InverseLerp(nearDistance, farDistance, distance);

        float beatTime = Mathf.Lerp(slowBeat, fastBeat, close);
        _beatTimer += Time.deltaTime;
        if (_beatTimer > beatTime)
            _beatTimer = 0f;

        float brightness = 0.9f;
        if (_beatTimer < 0.1f)
            brightness = 1f;  

        _image.color = new Color(1f, 1f, 1f, _alpha * brightness);

        _frameTimer -= Time.deltaTime;
        if (_frameTimer <= 0f)
        {
            _frameTimer = frameTime;
            DrawNoise(close);
            Shake(close);
        }
    }

    private void DrawNoise(float close)
    {
        float start = 0.75f - 0.2f * close;

        for (int i = 0; i < _pixels.Length; i++)
        {
            float v = Mathf.Clamp01((_edge[i] - start) / 0.3f);
            float r = Random.value;
            float a;

            if (r < v * 0.25f)
            {
                _pixels[i] = purple;   
                a = 1f;
            }
            else if (r < v * 0.6f)
            {
                _pixels[i] = black;     
                a = 1f;
            }
            else
            {
                _pixels[i] = new Color32(0, 0, 0, 0);  
                a = v * 0.6f;
            }

            int y = i / Width;
            if (y % 2 == 0)
                a = 1f - (1f - a) * 0.85f;

            _pixels[i].a = (byte)(a * 255f);
        }

        _texture.SetPixels32(_pixels);
        _texture.Apply();
    }

    private void Shake(float close)
    {
        float power = shake * (0.3f + close);
        float x = Random.Range(-power, power);
        float y = Random.Range(-power, power);

        if (Random.value < glitchChance * (0.3f + close))
            x += Random.Range(-glitchAmount, glitchAmount);

        _image.uvRect = new Rect(x, y, 1f, 1f);
    }

    private float GetNearestChaseDistance()
    {
        if (_enemies == null)
            return -1f;

        float nearest = -1f;
        foreach (Enemy e in _enemies)
        {
            if (e == null || e.tracker == null)
                continue;

            bool isChase = e.IsChasing || e.stateMachine.CurrentState is ChargeState;
            if (isChase == false)
                continue;

            float d = Vector2.Distance(e.transform.position, e.tracker.PPosition);
            if (nearest < 0f || d < nearest)
                nearest = d;
        }
        return nearest;
    }

    private void OnDestroy()
    {
        if (_texture != null)
            Destroy(_texture);
    }
}

using UnityEngine;
using UnityEngine.UI;

public class ChaseEdgeEffect : MonoBehaviour
{
    [Header("연결")]
    [SerializeField] private RawImage image;
    [Tooltip("추적 연출을 낼 적들 (일반형, 광란형 등 씬에 있는 적을 끌어다 넣기)")]
    [SerializeField] private Enemy[] enemies;

    [Header("심장 소리 (loop 끄기, cooldown 0)")]
    [Tooltip("중간 거리(멀 때) 심장 소리 - '쿵' 한 번짜리 클립")]
    [SerializeField] private SoundSO heartbeatSFX;
    [Tooltip("가까울 때 심장 소리 - '쿵쿵' 클립 (비우면 위 소리를 계속 사용)")]
    [SerializeField] private SoundSO heartbeatNearSFX;
    [Tooltip("적과 이 거리보다 가까우면 가까울 때 소리로 바뀜")]
    [SerializeField] private float nearSoundDistance = 5f;
    [Tooltip("경계에서 소리가 계속 바뀌지 않게 주는 여유 거리")]
    [SerializeField] private float nearSoundMargin = 0.5f;

    [Header("박동 간격 (클립 길이보다 짧아지지는 않음)")]
    [Range(0.3f, 2f)] [SerializeField] private float minInterval = 0.6f;   
    [Range(0.3f, 2f)] [SerializeField] private float maxInterval = 1f;    

    [Header("거리")]
    [SerializeField] private float nearDistance = 1.5f;
    [SerializeField] private float farDistance = 12f;

    [Header("테두리 넓이 (0 = 화면 중앙, 1 = 화면 끝)")]
    [Range(0f, 1f)] [SerializeField] private float innerEdge = 0.42f;      
    [Range(0.5f, 1.5f)] [SerializeField] private float outerEdge = 0.98f;  

    [Header("진하기")]
    [Range(0f, 1f)] [SerializeField] private float restAlpha = 0.7f;       
    [Range(0f, 1f)] [SerializeField] private float beatAlpha = 1f;         
    [Range(0f, 0.5f)] [SerializeField] private float beatSqueeze = 0.14f; 

    private const float AttackTime = 0.07f;   
    private const float FadeSpeed = 1.5f;     

    private Texture2D _texture;

    private float _fade;         
    private float _interval = 1f;  
    private float _beatTimer;      
    private float _sinceBeat = 99f;
    private bool _wasChasing;
    private bool _isNear;

    private void Awake()
    {
        image.raycastTarget = false;
        image.color = Color.clear;
        _texture = MakeVignette(256, 144);
        image.texture = _texture;
    }

    private void Update()
    {
        float distance = GetNearestChaseDistance();
        bool chasing = distance >= 0f;

        _fade = Mathf.MoveTowards(_fade, chasing ? 1f : 0f, Time.deltaTime * FadeSpeed);
        _sinceBeat += Time.deltaTime;

        if (chasing)
        {
            if (!_wasChasing)
            {
                _beatTimer = 0f;
                _isNear = distance < nearSoundDistance;
            }

            _beatTimer -= Time.deltaTime;
            if (_beatTimer <= 0f)
            {
                float close = 1f - Mathf.InverseLerp(nearDistance, farDistance, distance);
                float clipLength = PlayHeartbeat(distance);
                _interval = Mathf.Max(Mathf.Lerp(maxInterval, minInterval, close), clipLength);
                _beatTimer = _interval;
                _sinceBeat = 0f;
            }
        }
        _wasChasing = chasing;

        float pulse = GetPulse();
        image.color = new Color(0f, 0f, 0f, Mathf.Lerp(restAlpha, beatAlpha, pulse) * _fade);

        float scale = 1f + beatSqueeze * pulse * _fade;
        float offset = (1f - scale) * 0.5f;
        image.uvRect = new Rect(offset, offset, scale, scale);
    }

    private float PlayHeartbeat(float distance)
    {
        if (SoundManager.Instance == null) return 0f;

        if (_isNear) _isNear = distance < nearSoundDistance + nearSoundMargin;
        else _isNear = distance < nearSoundDistance - nearSoundMargin;

        SoundSO sound = (_isNear && heartbeatNearSFX != null) ? heartbeatNearSFX : heartbeatSFX;
        if (sound == null) return 0f;

        AudioSource source = SoundManager.Instance.PlaySFX(sound);
        if (source == null || source.clip == null) return 0f;
        return source.clip.length / Mathf.Max(0.1f, Mathf.Abs(source.pitch));
    }

    private float GetPulse()
    {
        if (_sinceBeat < AttackTime)
            return _sinceBeat / AttackTime;

        float release = _interval * 0.75f - AttackTime;
        return 1f - Mathf.SmoothStep(0f, 1f, (_sinceBeat - AttackTime) / release);
    }

    private Texture2D MakeVignette(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        Color32[] pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float dx = Mathf.Abs((x + 0.5f) / width * 2f - 1f);
                float dy = Mathf.Abs((y + 0.5f) / height * 2f - 1f);
                float edge = Mathf.Pow(Mathf.Pow(dx, 2.6f) + Mathf.Pow(dy, 2.6f), 1f / 2.6f);

                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(innerEdge, outerEdge, edge));
                bool border = x == 0 || y == 0 || x == width - 1 || y == height - 1;
                pixels[y * width + x] = new Color32(255, 255, 255, border ? (byte)255 : (byte)(a * 255f));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();
        return tex;
    }

    private float GetNearestChaseDistance()
    {
        float nearest = -1f;
        foreach (Enemy e in enemies)
        {
            if (e == null || e.tracker == null) continue;

            bool chasing = e.IsChasing || e.stateMachine.CurrentState is ChargeState;
            if (!chasing) continue;

            float d = Vector2.Distance(e.transform.position, e.tracker.PPosition);
            if (nearest < 0f || d < nearest) nearest = d;
        }
        return nearest;
    }

    private void OnDestroy()
    {
        if (_texture != null) Destroy(_texture);
    }
}

using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// 3층 연출 2: 지정한 방(Boundery_Hoal (12), (13))을 걷는 동안 가끔 플레이어 가슴에서 붉은 '하트'가 두근 하고 뛴다.
// (주인공도 집사처럼 괴물이 될 것을 암시하는 심장 변화)
// 하트 그림은 코드에서 직접 만들어서 따로 이미지 파일이 필요 없다.
public class ChestHeartGlow : MonoBehaviour
{
    [Header("참조")]
    public PlayerTracker tracker;
    [Tooltip("이 방에 있는 동안만 가끔 뜀 (Boundery_Hoal (12))")]
    public Room glowRoom;
    [Tooltip("같이 심장이 뛰는 다른 방들 (Boundery_Hoal (13) 등)")]
    public Room[] extraGlowRooms;
    [Tooltip("하트 주변을 붉게 비추는 Light2D (셋업 툴이 avatar 아래에 만들어 줌, 없어도 됨)")]
    public Light2D chestLight;
    [Tooltip("하트가 붙을 플레이어 그림 (avatar)")]
    public SpriteRenderer playerVisual;

    [Header("박동 간격 (초, 이 사이에서 무작위)")]
    public float minInterval = 2.5f;
    public float maxInterval = 5f;

    [Header("하트")]
    [Tooltip("그림 중심 기준 가슴 위치")]
    public Vector2 heartOffset = new Vector2(0f, -0.125f);
    public Color heartColor = new Color(1f, 0.1f, 0.15f, 1f);
    [Tooltip("박동 최대일 때 하트 크기 (1 = 주인공 도트와 같은 픽셀 크기)")]
    public float heartScale = 1.3f;
    [Tooltip("한 번 '두근' 하는 데 걸리는 시간")]
    public float pulseTime = 0.25f;

    [Header("빛 / 몸 색")]
    public float peakIntensity = 2.2f;
    [Tooltip("붉게 물드는 정도 (0~1)")]
    [Range(0f, 1f)] public float tintAmount = 0.25f;
    public Color tintColor = new Color(1f, 0.25f, 0.25f, 1f);

    [Header("소리")]
    [Tooltip("두근거릴 때 재생 (MiddleHeart)")]
    public AudioClip heartbeatSound;
    [Range(0f, 1f)] public float heartbeatVolume = 1f;

    private float _nextBeat;
    private bool _beating;
    private Color _baseColor = Color.white;
    private SpriteRenderer _heart;
    private AudioSource _audio;

    public bool Active { get; set; } = true;

    private void Start()
    {
        if (playerVisual != null)
        {
            _baseColor = playerVisual.color;
            CreateHeart();
        }
        if (chestLight != null) chestLight.intensity = 0f;

        // 화면 어디서든 똑같이 들리는 2D 소리
        _audio = gameObject.AddComponent<AudioSource>();
        _audio.playOnAwake = false;
        _audio.spatialBlend = 0f;

        Apply(0f);
        ScheduleNext();
    }

    private void Update()
    {
        if (!Active || _beating || tracker == null) return;
        if (!InGlowRoom(Room.Find(tracker.PPosition)))
        {
            ScheduleNext();   // 방 밖에서는 시간을 세지 않음 → 방에 들어오고 잠시 뒤 첫 박동
            return;
        }
        if (Time.time < _nextBeat) return;

        StartCoroutine(Beat(1f));
        ScheduleNext();
    }

    private bool InGlowRoom(Room room)
    {
        if (room == null) return false;
        if (room == glowRoom) return true;
        if (extraGlowRooms != null)
            foreach (Room r in extraGlowRooms)
                if (r == room) return true;
        return false;
    }

    private void ScheduleNext()
    {
        _nextBeat = Time.time + Random.Range(minInterval, maxInterval);
    }

    // '두근-두근' 두 번. strength 로 세기 조절
    public IEnumerator Beat(float strength)
    {
        _beating = true;
        PlayHeartbeat();

        yield return Pulse(strength);
        yield return new WaitForSeconds(pulseTime * 0.35f);
        yield return Pulse(strength * 0.75f);

        _beating = false;
    }

    private void PlayHeartbeat()
    {
        if (heartbeatSound == null || _audio == null) return;
        float vol = heartbeatVolume;
        if (SoundManager.Instance != null) vol *= SoundManager.Instance.MasterVolume * SoundManager.Instance.SFXVolume;
        _audio.PlayOneShot(heartbeatSound, vol);
    }

    private IEnumerator Pulse(float strength)
    {
        for (float t = 0f; t < pulseTime; t += Time.deltaTime)
        {
            float x = Mathf.Clamp01(t / pulseTime);
            // 빠르게 커졌다가 천천히 줄어드는 심장 박동 모양
            float k = (x < 0.3f ? x / 0.3f : 1f - (x - 0.3f) / 0.7f) * strength;
            Apply(k);
            yield return null;
        }
        Apply(0f);
    }

    // k: 0(평소, 하트 안 보임) ~ 1(최대)
    public void Apply(float k)
    {
        k = Mathf.Max(0f, k);
        if (_heart != null)
        {
            Color c = heartColor;
            c.a = Mathf.Clamp01(k);
            _heart.color = c;
            float s = heartScale * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(k));
            _heart.transform.localScale = new Vector3(s, s, 1f);
        }
        if (chestLight != null) chestLight.intensity = peakIntensity * k;
        if (playerVisual != null)
            playerVisual.color = Color.Lerp(_baseColor, tintColor, Mathf.Clamp01(tintAmount * k));
    }

    // ── 하트 도트 (9x8) ──
    private static readonly string[] HeartPixels =
    {
        "..##.##..",
        ".##o####.",
        "##o######",
        "#########",
        ".#######.",
        "..#####..",
        "...###...",
        "....#....",
    };

    private void CreateHeart()
    {
        int w = HeartPixels[0].Length, h = HeartPixels.Length;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < h; y++)
        {
            string row = HeartPixels[h - 1 - y];   // 텍스처는 아래쪽부터
            for (int x = 0; x < w; x++)
            {
                char ch = row[x];
                Color c = ch == '#' ? Color.white
                        : ch == 'o' ? new Color(1f, 0.8f, 0.8f, 1f)   // 반짝이는 하이라이트
                        : new Color(0f, 0f, 0f, 0f);
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();

        // 주인공 도트와 같은 픽셀 크기 (Pixels Per Unit 맞춤)
        float ppu = playerVisual.sprite != null ? playerVisual.sprite.pixelsPerUnit : 24f;
        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu);
        sprite.name = "ChestHeart";

        GameObject go = new GameObject("ChestHeart");
        go.transform.SetParent(playerVisual.transform, false);
        go.transform.localPosition = heartOffset;
        _heart = go.AddComponent<SpriteRenderer>();
        _heart.sprite = sprite;
        _heart.sortingLayerID = playerVisual.sortingLayerID;
        _heart.sortingOrder = playerVisual.sortingOrder + 1;   // 주인공 몸 위에 그림
        _heart.color = new Color(1f, 1f, 1f, 0f);
    }
}

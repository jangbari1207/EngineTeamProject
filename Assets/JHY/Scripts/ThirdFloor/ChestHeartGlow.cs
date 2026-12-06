using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// 3층 연출 2: 지정한 방(Boundery_Hoal (12))을 걷는 동안 가끔 플레이어 가슴에서 붉은 빛이 '두근' 하고 뛴다.
// (주인공도 집사처럼 괴물이 될 것을 암시하는 심장 변화)
// 엔딩 연출(ThirdFloorEnding)도 Beat() 를 불러 같은 빛을 쓴다.
public class ChestHeartGlow : MonoBehaviour
{
    [Header("참조")]
    public PlayerTracker tracker;
    [Tooltip("이 방에 있는 동안만 가끔 빛남 (Boundery_Hoal (12))")]
    public Room glowRoom;
    [Tooltip("플레이어 가슴 위치의 붉은 Light2D (셋업 툴이 avatar 아래에 만들어 줌)")]
    public Light2D chestLight;
    [Tooltip("빛날 때 살짝 붉게 물드는 플레이어 그림 (avatar)")]
    public SpriteRenderer playerVisual;

    [Header("박동 간격 (초, 이 사이에서 무작위)")]
    public float minInterval = 2.5f;
    public float maxInterval = 5f;

    [Header("빛")]
    public float peakIntensity = 2.2f;
    [Tooltip("한 번 '두근' 하는 데 걸리는 시간")]
    public float pulseTime = 0.22f;
    [Tooltip("붉게 물드는 정도 (0~1)")]
    [Range(0f, 1f)] public float tintAmount = 0.35f;
    public Color tintColor = new Color(1f, 0.25f, 0.25f, 1f);

    [Header("소리 (비워도 됨)")]
    public AudioClip heartbeatSound;
    [Range(0f, 1f)] public float heartbeatVolume = 0.8f;

    private float _nextBeat;
    private bool _beating;
    private Color _baseColor = Color.white;
    private float _baseLightIntensity;

    public bool Active { get; set; } = true;   // 엔딩 연출이 직접 제어할 때 끔

    private void Start()
    {
        if (playerVisual != null) _baseColor = playerVisual.color;
        if (chestLight != null)
        {
            _baseLightIntensity = 0f;
            chestLight.intensity = 0f;
        }
        ScheduleNext();
    }

    private void Update()
    {
        if (!Active || _beating || tracker == null || glowRoom == null) return;
        if (Room.Find(tracker.PPosition) != glowRoom)
        {
            ScheduleNext();   // 방 밖에서는 시간을 세지 않음 → 방에 들어오고 잠시 뒤 첫 박동
            return;
        }
        if (Time.time < _nextBeat) return;

        StartCoroutine(Beat(1f));
        ScheduleNext();
    }

    private void ScheduleNext()
    {
        _nextBeat = Time.time + Random.Range(minInterval, maxInterval);
    }

    // 심장이 '두근-두근' 두 번 뛴다. strength 로 세기 조절 (엔딩에서 점점 세게)
    public IEnumerator Beat(float strength)
    {
        _beating = true;
        if (heartbeatSound != null)
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlaySFX(heartbeatSound, heartbeatVolume);
            else AudioSource.PlayClipAtPoint(heartbeatSound, transform.position, heartbeatVolume);
        }

        yield return Pulse(strength);
        yield return new WaitForSeconds(pulseTime * 0.4f);
        yield return Pulse(strength * 0.7f);

        _beating = false;
    }

    private IEnumerator Pulse(float strength)
    {
        for (float t = 0f; t < pulseTime; t += Time.deltaTime)
        {
            float k = Mathf.Sin(Mathf.Clamp01(t / pulseTime) * Mathf.PI) * strength;   // 0 → 1 → 0
            Apply(k);
            yield return null;
        }
        Apply(0f);
    }

    // k: 0(평소) ~ 1(최대). 엔딩에서 계속 켜 둘 때도 사용
    public void Apply(float k)
    {
        if (chestLight != null) chestLight.intensity = _baseLightIntensity + peakIntensity * k;
        if (playerVisual != null)
            playerVisual.color = Color.Lerp(_baseColor, tintColor, Mathf.Clamp01(tintAmount * k));
    }
}

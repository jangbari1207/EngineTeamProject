using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 플레이어 주변으로 퍼지는 감지 파동. 파동마다 자기 센서(트리거)와 링을 따로 가져서
/// 여러 파동이 동시에 퍼져도 서로 끊기지 않는다.
/// </summary>
public sealed class EyeWavePulse : MonoBehaviour
{
    private float radius = 7f;
    private float duration = 1.2f;
    private Color color = new Color(0.25f, 0.8f, 1f, 0.55f);
    private float thickness = 0.045f;
    private string sortingLayerName = "";
    private int sortingOrder = 1000;
    private Transform player;
    private Material ringMaterial;
    private const int RingPoints = 64;

    private sealed class Pulse
    {
        public CircleCollider2D sensor;
        public LineRenderer ring;
        public float elapsed;
        public bool active;
    }

    private readonly List<Pulse> pulses = new List<Pulse>();

    /// <param name="ringThickness">파동 선 두께 (월드 단위)</param>
    /// <param name="ringSortingLayer">비우면 가장 위 Sorting Layer 사용</param>
    public void Configure(float maxRadius, float pulseDuration, Color ringColor,
                          float ringThickness, string ringSortingLayer, int ringSortingOrder)
    {
        radius = Mathf.Max(0.1f, maxRadius);
        duration = Mathf.Max(0.1f, pulseDuration);
        color = ringColor;
        thickness = Mathf.Max(0.001f, ringThickness);
        sortingLayerName = ringSortingLayer;
        sortingOrder = ringSortingOrder;
        FindPlayer();
        foreach (Pulse pulse in pulses)
            ApplyRingStyle(pulse.ring);
    }

    private void FindPlayer()
    {
        if (player != null) return;
        GameObject found = GameObject.FindGameObjectWithTag("Player");
        if (found != null) player = found.transform;
    }

    // 쉬고 있는 파동을 재사용하고, 없으면 새로 만든다
    private Pulse GetFreePulse()
    {
        foreach (Pulse pulse in pulses)
        {
            if (!pulse.active && pulse.sensor != null && pulse.ring != null)
                return pulse;
        }

        pulses.RemoveAll(p => p.sensor == null || p.ring == null);
        Pulse created = CreatePulse(pulses.Count);
        if (created != null) pulses.Add(created);
        return created;
    }

    private Pulse CreatePulse(int index)
    {
        if (player == null) return null;

        string sensorName = index == 0 ? "EyeWaveSensor" : $"EyeWaveSensor_{index}";
        Transform sensorTransform = player.Find(sensorName);
        if (sensorTransform == null)
        {
            var sensorObject = new GameObject(sensorName);
            sensorObject.transform.SetParent(player, false);
            sensorTransform = sensorObject.transform;
        }

        var sensor = sensorTransform.GetComponent<CircleCollider2D>();
        if (sensor == null) sensor = sensorTransform.gameObject.AddComponent<CircleCollider2D>();
        sensor.isTrigger = true;
        sensor.radius = 0.01f;
        sensor.enabled = false;
        if (sensorTransform.GetComponent<Rigidbody2D>() == null)
        {
            var body = sensorTransform.gameObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
        }
        var events = sensorTransform.GetComponent<EyeWaveSensorEvents>();
        if (events == null) events = sensorTransform.gameObject.AddComponent<EyeWaveSensorEvents>();
        events.Initialize(this);

        var visual = new GameObject(index == 0 ? "EyeWaveVisual" : $"EyeWaveVisual_{index}");
        visual.transform.SetParent(player, false);
        var ring = visual.AddComponent<LineRenderer>();
        // 월드 좌표로 직접 원을 그린다 → 플레이어 스케일에 상관없이 두께가 항상 thickness 그대로
        ring.useWorldSpace = true;
        ring.loop = true;
        ring.positionCount = RingPoints;
        ring.numCapVertices = 4;
        if (ringMaterial == null) ringMaterial = new Material(Shader.Find("Sprites/Default"));
        ring.sharedMaterial = ringMaterial;
        ring.startColor = color;
        ring.endColor = color;
        ring.enabled = false;
        ApplyRingStyle(ring);

        return new Pulse { sensor = sensor, ring = ring };
    }

    // 두께 / Sorting Layer 적용 (플레이 중 인스펙터 값 바꾸면 Eye_JCY 가 Configure 를 다시 호출)
    private void ApplyRingStyle(LineRenderer ring)
    {
        if (ring == null) return;
        ring.startWidth = thickness;
        ring.endWidth = thickness;
        ring.sortingLayerID = ResolveSortingLayerId(sortingLayerName);
        ring.sortingOrder = sortingOrder;
    }

    // 이름이 비었거나 없는 레이어면 가장 위(마지막) Sorting Layer
    private static int ResolveSortingLayerId(string layerName)
    {
        if (!string.IsNullOrEmpty(layerName))
        {
            int id = SortingLayer.NameToID(layerName);
            if (SortingLayer.IsValid(id))
                return id;
            Debug.LogWarning($"[EyeWavePulse] Sorting Layer '{layerName}' 이 없어 가장 위 레이어를 사용합니다.");
        }

        SortingLayer[] layers = SortingLayer.layers;
        return layers.Length > 0 ? layers[layers.Length - 1].id : 0;
    }

    public void Emit()
    {
        FindPlayer();
        Pulse pulse = GetFreePulse();
        if (pulse == null)
        {
            Debug.LogWarning("[EyeWavePulse] Player 태그 오브젝트를 찾지 못해 파장을 발사하지 못했습니다.", this);
            return;
        }

        pulse.elapsed = 0f;
        pulse.active = true;
        pulse.sensor.radius = 0.01f;
        pulse.sensor.enabled = true;
        pulse.ring.enabled = true;
        pulse.ring.startColor = color;
        pulse.ring.endColor = color;
        UpdateRingPositions(pulse, 0.01f);
        if (SoundManager.Instance != null)
            SoundManager.Instance.PlaySFX(SoundId.EyePulse);
        Debug.Log($"[EyeWavePulse] 파장 시작: 최대 반경 {radius:0.##}, 확장 시간 {duration:0.##}초", this);
    }

    private void Update()
    {
        foreach (Pulse pulse in pulses)
        {
            if (!pulse.active) continue;
            if (pulse.sensor == null || pulse.ring == null)
            {
                pulse.active = false;
                continue;
            }

            pulse.elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(pulse.elapsed / duration);
            float currentRadius = radius * progress;
            pulse.sensor.radius = currentRadius;
            UpdateRingPositions(pulse, currentRadius);
            Color faded = color;
            faded.a = color.a * (1f - progress);
            pulse.ring.startColor = faded;
            pulse.ring.endColor = faded;

            if (progress >= 1f)
            {
                pulse.active = false;
                pulse.sensor.enabled = false;
                pulse.ring.enabled = false;
            }
        }
    }

    // 감지 범위(센서)와 같은 크기의 원을 월드 좌표로 그린다
    private static void UpdateRingPositions(Pulse pulse, float localRadius)
    {
        Transform center = pulse.sensor.transform;
        Vector3 scale = center.lossyScale;
        // CircleCollider2D 는 x/y 스케일 중 큰 값으로 반지름이 커지므로 똑같이 맞춘다
        float worldRadius = localRadius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y));
        Vector3 origin = center.position;

        for (int i = 0; i < RingPoints; i++)
        {
            float angle = i * Mathf.PI * 2f / RingPoints;
            pulse.ring.SetPosition(i, origin + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * worldRadius);
        }
    }

    internal void OnSensorEntered(Collider2D other)
    {
        var revealable = other.GetComponentInParent<EyeWaveRevealable>();
        if (revealable != null)
        {
            Debug.Log($"[EyeWavePulse] 감지됨: {revealable.gameObject.name}", revealable);
            revealable.Reveal();
        }
    }
}

public sealed class EyeWaveSensorEvents : MonoBehaviour
{
    private EyeWavePulse pulse;
    public void Initialize(EyeWavePulse owner) => pulse = owner;
    private void OnTriggerEnter2D(Collider2D other) => pulse?.OnSensorEntered(other);
}

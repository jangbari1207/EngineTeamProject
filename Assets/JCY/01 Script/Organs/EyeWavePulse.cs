using UnityEngine;

/// <summary>Expands a trigger around the player while drawing a separate translucent ring.</summary>
public sealed class EyeWavePulse : MonoBehaviour
{
    private float radius = 7f;
    private float duration = 1.2f;
    private Color color = new Color(0.25f, 0.8f, 1f, 0.55f);
    private Transform player;
    private CircleCollider2D sensor;
    private LineRenderer ring;
    private float elapsed;
    private bool activePulse;
    private const int RingPoints = 64;

    public void Configure(float maxRadius, float pulseDuration, Color ringColor)
    {
        radius = Mathf.Max(0.1f, maxRadius);
        duration = Mathf.Max(0.1f, pulseDuration);
        color = ringColor;
        FindPlayer();
        EnsureVisual();
        EnsureSensor();
    }

    private void FindPlayer()
    {
        if (player != null) return;
        GameObject found = GameObject.FindGameObjectWithTag("Player");
        if (found != null) player = found.transform;
    }

    private void EnsureSensor()
    {
        if (player == null || sensor != null) return;
        Transform sensorTransform = player.Find("EyeWaveSensor");
        if (sensorTransform == null)
        {
            var sensorObject = new GameObject("EyeWaveSensor");
            sensorObject.transform.SetParent(player, false);
            sensorTransform = sensorObject.transform;
        }
        sensor = sensorTransform.GetComponent<CircleCollider2D>();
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
        sensorTransform.gameObject.AddComponent<EyeWaveSensorEvents>().Initialize(this);
    }

    private void EnsureVisual()
    {
        if (ring != null) return;
        var visual = new GameObject("EyeWaveVisual");
        visual.transform.SetParent(player != null ? player : transform, false);
        ring = visual.AddComponent<LineRenderer>();
        ring.useWorldSpace = false;
        ring.loop = true;
        ring.positionCount = RingPoints;
        ring.startWidth = 0.045f;
        ring.endWidth = 0.045f;
        ring.numCapVertices = 4;
        ring.sortingOrder = 20;
        ring.material = new Material(Shader.Find("Sprites/Default"));
        ring.startColor = color;
        ring.endColor = color;
        ring.enabled = false;
        for (int i = 0; i < RingPoints; i++)
        {
            float angle = i * Mathf.PI * 2f / RingPoints;
            ring.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f));
        }
    }

    public void Emit()
    {
        FindPlayer();
        EnsureSensor();
        EnsureVisual();
        if (player == null || sensor == null)
        {
            Debug.LogWarning("[EyeWavePulse] Player 태그 오브젝트를 찾지 못해 파장을 발사하지 못했습니다.", this);
            return;
        }

        elapsed = 0f;
        activePulse = true;
        sensor.radius = 0.01f;
        sensor.enabled = true;
        ring.enabled = true;
        ring.startColor = color;
        ring.endColor = color;
        ring.transform.localScale = Vector3.one * 0.01f;
        Debug.Log($"[EyeWavePulse] 파장 시작: 최대 반경 {radius:0.##}, 확장 시간 {duration:0.##}초", this);
    }

    private void Update()
    {
        if (!activePulse) return;
        elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsed / duration);
        float currentRadius = radius * progress;
        if (sensor != null) sensor.radius = currentRadius;
        if (ring != null)
        {
            ring.transform.localScale = Vector3.one * currentRadius;
            Color faded = color;
            faded.a = color.a * (1f - progress);
            ring.startColor = faded;
            ring.endColor = faded;
        }
        if (progress >= 1f)
        {
            activePulse = false;
            if (sensor != null) sensor.enabled = false;
            if (ring != null) ring.enabled = false;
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

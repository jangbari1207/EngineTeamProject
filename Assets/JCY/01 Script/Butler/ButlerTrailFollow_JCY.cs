using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 집사가 플레이어가 지나간 길을 그대로 밟으며 따라온다 (기존 Helper 의 대각선 Lerp 따라오기 대신).
/// 플레이어 위치를 일정 간격으로 발자국처럼 남기고, 집사는 그 점들을 순서대로 지나간다.
/// 플레이어가 문으로 순간이동하면 길을 지우고 집사도 같이 옮긴다.
/// </summary>
public class ButlerTrailFollow_JCY : MonoBehaviour
{
    [SerializeField] private Transform target;
    [Tooltip("플레이어 뒤로 이만큼(지나온 길을 따라 잰 거리) 떨어져서 따라온다")]
    [SerializeField, Min(0f)] private float followDistance = 1.2f;
    [Tooltip("발자국(경로 점)을 남기는 간격")]
    [SerializeField, Min(0.01f)] private float recordSpacing = 0.08f;
    [Tooltip("기본 걷는 속도 (유닛/초)")]
    [SerializeField, Min(0.1f)] private float moveSpeed = 3f;
    [Tooltip("많이 뒤처졌을 때 이 배수까지 빨라진다")]
    [SerializeField, Min(1f)] private float maxCatchUpMultiplier = 2.5f;
    [Tooltip("플레이어가 한 프레임에 이만큼 넘게 움직이면 순간이동(문)으로 보고 집사도 같이 옮긴다")]
    [SerializeField, Min(0.1f)] private float teleportDistance = 2f;

    private readonly List<Vector2> trail = new List<Vector2>();
    private Vector2 lastTargetPosition;
    private Rigidbody2D body;

    public Transform Target => target;

    /// <summary>켜져 있는 따라오기 집사를 찾는다 (없으면 null)</summary>
    public static ButlerTrailFollow_JCY FindActive()
    {
        ButlerTrailFollow_JCY follow = FindFirstObjectByType<ButlerTrailFollow_JCY>();
        return follow != null && follow.enabled ? follow : null;
    }

    /// <summary>이 대상을 따라가기 시작한다</summary>
    public void Begin(Transform followTarget)
    {
        target = followTarget;
        trail.Clear();
        if (target != null)
            lastTargetPosition = target.position;
        enabled = true;
    }

    /// <summary>집사를 이 위치로 바로 옮기고 지나온 길을 지운다 (문 이동, 불러오기)</summary>
    public void WarpTo(Vector3 position)
    {
        trail.Clear();
        SetPosition(position);
        if (target != null)
            lastTargetPosition = target.position;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    private void OnEnable()
    {
        trail.Clear();
        if (target != null)
            lastTargetPosition = target.position;
    }

    private void Update()
    {
        if (target == null)
            return;

        Vector2 targetPosition = target.position;

        // 문 등으로 순간이동: 길을 지우고 집사도 플레이어 자리로
        if ((targetPosition - lastTargetPosition).sqrMagnitude > teleportDistance * teleportDistance)
        {
            WarpTo(targetPosition);
            return;
        }
        lastTargetPosition = targetPosition;

        // 발자국 남기기
        if (trail.Count == 0 || (targetPosition - trail[trail.Count - 1]).sqrMagnitude >= recordSpacing * recordSpacing)
            trail.Add(targetPosition);

        // 집사 → 발자국들 → 플레이어 까지 길 따라 잰 거리
        Vector2 position = transform.position;
        float pathLength = PathLength(position, targetPosition);
        float excess = pathLength - followDistance;
        if (excess <= 0f)
        {
            StopBody();
            return;
        }

        // 많이 뒤처질수록 빨리 걷는다
        float catchUp = Mathf.InverseLerp(followDistance, followDistance * 4f, pathLength);
        float step = moveSpeed * Mathf.Lerp(1f, maxCatchUpMultiplier, catchUp) * Time.deltaTime;
        step = Mathf.Min(step, excess);

        // 발자국을 순서대로 밟으며 이동
        while (step > 0f && trail.Count > 0)
        {
            Vector2 next = trail[0];
            float distance = Vector2.Distance(position, next);
            if (distance <= step)
            {
                position = next;
                step -= distance;
                trail.RemoveAt(0);
            }
            else
            {
                position += (next - position) / distance * step;
                step = 0f;
            }
        }

        SetPosition(position);
    }

    private float PathLength(Vector2 from, Vector2 end)
    {
        float length = 0f;
        Vector2 previous = from;
        foreach (Vector2 point in trail)
        {
            length += Vector2.Distance(previous, point);
            previous = point;
        }
        return length + Vector2.Distance(previous, end);
    }

    private void SetPosition(Vector2 position)
    {
        Vector3 next = new Vector3(position.x, position.y, transform.position.z);
        transform.position = next;
        if (body != null)
        {
            body.position = position;
            StopBody();
        }
    }

    private void StopBody()
    {
        if (body != null && body.bodyType != RigidbodyType2D.Static)
            body.linearVelocity = Vector2.zero;
    }
}

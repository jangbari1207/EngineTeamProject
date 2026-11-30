using System;
using UnityEngine;

public class InvisibleEnemy : Enemy
{
    [Header("투명 적")]
    public Transform[] routePoints;         // 정해진 동선 (순서대로 돌고 처음으로 돌아감)
    public float patrolSpeed = 2f;
    public float detectRange = 4f;          // 이 안에 들어오면 공격
    public float revealTime = 3f;           // 눈 변형 사용 시 드러나는 시간
    public Color revealColor = new Color(0.45f, 0.7f, 1f, 1f);  // 눈으로 드러났을 때 푸른 색

    [Header("공격")]
    public float showTime = 0.5f;           // 공격할 때 모습이 보이는 시간
    public float attackCooldown = 1f;       // 공격 후 다시 감지하기까지의 시간
    public int damage = 1;

    [Header("식별 신호")]
    public AudioSource footstepSound;       // 움직일 때 나는 소리 (loop 체크, Spatial Blend 3D)
    public float walkPitch = 1f;

    public static event Action<Vector2, float, float> EyeUsed;   // (응시 중심, 범위, 파동이 끝까지 퍼지는 시간)
    public static event Action<int> PlayerHit;  // 플레이어 체력 코드에서 구독

    private SpriteRenderer[] _sprites;
    private int _routeIndex;
    private bool _revealed;                 // 눈 변형으로 드러난 상태
    private bool _attacking;                // 공격으로 드러난 상태
    private float _nextAttackTime;
    private Color[] _baseColors;

    // 플레이어의 눈 변형 코드에서 호출. center에서 range 안에 있는 투명 적만, 파동이 닿는 순간 드러남
    public static void NotifyEyeUsed(Vector2 center, float range, float expandTime = 0f)
    {
        if (EyeUsed != null) EyeUsed(center, range, expandTime);
    }

    private void OnEnable()
    {
        EyeUsed += OnEyeUsed;
    }

    private void OnDisable()
    {
        EyeUsed -= OnEyeUsed;
    }

    protected override void Awake()
    {
        base.Awake();
        stateMachine.AddState(EnemyType.Patrol, new RouteState(this, stateMachine, "Patrol"));
        stateMachine.AddState(EnemyType.Attack, new AttackState(this, stateMachine, "Attack"));

        _sprites = GetComponentsInChildren<SpriteRenderer>(true);   // 꺼져 있는 visual 안의 것도 포함
        _baseColors = new Color[_sprites.Length];
        for (int i = 0; i < _sprites.Length; i++) _baseColors[i] = _sprites[i].color;
        RefreshVisible();

        Teleport(transform.position);       // 칸 중앙에 맞춤
        stateMachine.ChangeState(EnemyType.Patrol);
    }

    private void OnEyeUsed(Vector2 center, float range, float expandTime)
    {
        float dist = Vector2.Distance(transform.position, center);
        if (dist > range) return;

        // 파동은 일정한 속도로 퍼지므로, 멀수록 늦게 닿음
        float delay = range > 0f ? expandTime * dist / range : 0f;

        CancelInvoke(nameof(Reveal));
        Invoke(nameof(Reveal), delay);
    }

    private void Reveal()
    {
        CancelInvoke(nameof(Vanish));
        _revealed = true;
        RefreshVisible();
        Invoke(nameof(Vanish), revealTime);
    }

    private void Vanish()
    {
        _revealed = false;
        RefreshVisible();
    }

    public void SetAttackVisible(bool on)
    {
        _attacking = on;
        RefreshVisible();
    }

    private void RefreshVisible()
    {
        bool on = _revealed || _attacking;
        for (int i = 0; i < _sprites.Length; i++)
        {
            _sprites[i].enabled = on;
            _sprites[i].color = (_revealed && !_attacking) ? revealColor : _baseColors[i];
        }
    }

    public bool Detects()
    {
        if (Time.time < _nextAttackTime) return false;
        return !tracker.IsSafe && CanSee(tracker.PPosition, detectRange);
    }

    public void TryHit()
    {
        Debug.Log("공격 명중! (투명 적)");
        PlayerHit?.Invoke(damage);
    }

    public void StartCooldown()
    {
        _nextAttackTime = Time.time + attackCooldown;
    }
    public void FollowRoute()
    {
        if (routePoints.Length == 0) return;

        Vector2 dest = routePoints[_routeIndex].position;

        if (HasArrived(dest))
            _routeIndex = (_routeIndex + 1) % routePoints.Length;
        else
            MoveTo(dest, patrolSpeed, Vector3Int.down);
    }
    public void PlayFootstep(float pitch)
    {
        if (footstepSound == null) return;

        footstepSound.pitch = pitch;
        if (!footstepSound.isPlaying) footstepSound.Play();
    }
    public void StopFootstep()
    {
        if (footstepSound != null) footstepSound.Stop();
    }
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, detectRange);
    }
}

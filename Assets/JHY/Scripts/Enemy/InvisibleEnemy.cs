using System;
using UnityEngine;

public class InvisibleEnemy : Enemy
{
    [Header("투명 적")]
    public Transform[] routePoints;        
    public float patrolSpeed = 2f;
    public float detectRange = 4f;        

    [Header("공격")]
    public float showTime = 0.5f;           
    public float attackFadeOut = 0.5f;      
    public float attackCooldown = 1f;      
    public int damage = 10;   // 맞으면 기력(HP) 감소량

    [Header("식별 신호")]
    public AudioSource footstepSound;     
    public float walkPitch = 1f;

    public static event Action<int> PlayerHit;  

    private EyeWaveRevealable _revealable;
    private int _routeIndex;
    private float _nextAttackTime;

    protected override void Awake()
    {
        base.Awake();
        stateMachine.AddState(EnemyType.Patrol, new RouteState(this, stateMachine, "Patrol"));
        stateMachine.AddState(EnemyType.Attack, new AttackState(this, stateMachine, "Attack"));

        _revealable = GetComponent<EyeWaveRevealable>();
        if (_revealable == null)
            Debug.LogWarning("[InvisibleEnemy] EyeWaveRevealable 이 없어 감지/공격 때 모습이 보이지 않습니다.", this);

        Teleport(transform.position);     
        stateMachine.ChangeState(EnemyType.Patrol);
    }
    public void SetRoutePoints(Transform[] points, int startIndex = 0)
    {
        routePoints = points != null ? points : new Transform[0];
        _routeIndex = routePoints.Length > 0 ? startIndex % routePoints.Length : 0;
    }
    public void SetAttackVisible(bool on)
    {
        if (_revealable == null) return;

        if (on) _revealable.ShowInstant();                
        else _revealable.FadeOut(attackFadeOut);        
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
    public void SetRoutePoints(Transform[] points)
    {
        routePoints = points != null ? points : new Transform[0];
        _routeIndex = 0;
    }

    public void FollowRoute()
    {
        if (routePoints == null || routePoints.Length == 0) return;

        Transform target = routePoints[_routeIndex];
        if (target == null)
        {
            _routeIndex = (_routeIndex + 1) % routePoints.Length;
            return;
        }

        Vector3 dest = new Vector3(target.position.x, target.position.y, transform.position.z);
        transform.position = Vector3.MoveTowards(transform.position, dest, patrolSpeed * Time.deltaTime);

        if (Vector2.Distance(transform.position, dest) < 0.01f)
            _routeIndex = (_routeIndex + 1) % routePoints.Length;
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

   
    // 콜라이더가 isTrigger 이므로 충돌 대신 트리거로 플레이어와 닿았는지 본다
    private void OnTriggerStay2D(Collider2D other)
    {
        if (Time.time < _nextAttackTime) return;
        if (other.GetComponentInParent<Player>() == null) return;

        TryHit();
        StartCooldown();
    }
}

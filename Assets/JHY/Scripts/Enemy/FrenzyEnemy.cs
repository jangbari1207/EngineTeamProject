using UnityEngine;
using UnityEngine.UIElements.Experimental;

public class FrenzyEnemy : Enemy
{
    [Header("순찰")]
    public Transform[] patrolPoints;        
    public float patrolSpeed = 2f;
    [Header("발견")]
    public float sightRange = 8f;
    public float loseRange = 7f;    
    [Header("돌진")]
    private Vector3Int _burstDir;
    public float burstSpeed = 8f;     
    public float burstTime = 0.4f;     
    public float minSpeed = 2.5f;      

    private float _burstTimer;
    public float startSpeed = 3.5f;
    public float maxSpeed = 6f;            
    public float acceleration = 5f;       
    public float turnSlow = 0.5f;           
    public float catchDistance = 0.8f;
    public float searchTime = 2.5f;        
    [Header("사라짐")]
    public float respawnCooldown = 10f;    
    public bool OnCooldown { get { return Time.time < _respawnTime; } }
    public event System.Action Vanished;    
    private float _respawnTime;
    private bool _lostTrack;                   
    public bool LostTrack { get { return _lostTrack; } }
    [Header("식별 신호")]
    public AudioSource screamSound;        
    public AudioSource footstepSound;      

    private float _speed;
    private Vector3Int _lastFacing;
    private Vector2 _lastSeenPos;
    private Vector2 _home;
    private int _patrolIndex;
    private bool _caught;

    protected override void Awake()
    {
        base.Awake();
        stateMachine.AddState(EnemyType.Patrol, new PatrolState(this, stateMachine, "Patrol"));
        stateMachine.AddState(EnemyType.Charge, new ChargeState(this, stateMachine, "Charge"));
        stateMachine.AddState(EnemyType.Search, new SearchState(this, stateMachine, "Search"));

        Teleport(transform.position);       
        _home = transform.position;
        stateMachine.ChangeState(EnemyType.Patrol);
    }

    
    public void SetHome(Vector2 pos)
    {
        _home = pos;
        _lostTrack = false;           
    }
    // startIndex: 처음 향할 점 (소환된 점의 다음 번호부터 순환하도록 RoomAppear가 넘겨 준다)
    public void SetPatrolPoints(Transform[] points, int startIndex = 0)
    {
        patrolPoints = points != null ? points : new Transform[0];
        _patrolIndex = patrolPoints.Length > 0 ? startIndex % patrolPoints.Length : 0;
    }
    public bool SeesPlayer()
    {
        return !tracker.IsSafe && CanSee(tracker.PPosition, sightRange);
    }
    private bool KeepsSight()
    {
        return !tracker.IsSafe && CanSee(tracker.PPosition, loseRange);
    }
   
    public void Patrol()
    {
        Vector2 dest = _home;
        if (patrolPoints.Length > 0)
        {
            Transform target = patrolPoints[_patrolIndex];
            if (target == null)   // 빈 점은 건너뛴다
            {
                _patrolIndex = (_patrolIndex + 1) % patrolPoints.Length;
                return;
            }
            dest = target.position;
        }

        // 칸 중앙이 아니라 찍은 좌표 그대로 직선으로 이동한다
        Vector3 exact = new Vector3(dest.x, dest.y, transform.position.z);
        transform.position = Vector3.MoveTowards(transform.position, exact, patrolSpeed * Time.deltaTime);

        if (Vector2.Distance(transform.position, dest) < 0.01f)
            _patrolIndex = (_patrolIndex + 1) % Mathf.Max(patrolPoints.Length, 1);
    }

   
    public void StartCharge()
    {
        Teleport(transform.position);   

        Vector2 d = tracker.PPosition - (Vector2)transform.position;
        if (Mathf.Abs(d.x) >= Mathf.Abs(d.y))
            _burstDir = d.x >= 0 ? Vector3Int.right : Vector3Int.left;
        else
            _burstDir = d.y >= 0 ? Vector3Int.up : Vector3Int.down;

        _lostTrack = false;            
        _speed = startSpeed;
        _burstTimer = burstTime;
        _lastFacing = _burstDir;
        _lastSeenPos = tracker.PPosition;

        if (screamSound != null) screamSound.Play();
        if (footstepSound != null) footstepSound.Play();
    }
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;      
        Gizmos.DrawWireSphere(transform.position, sightRange);
        Gizmos.color = Color.yellow;  
        Gizmos.DrawWireSphere(transform.position, loseRange);
    }
   
    public void ChargeTarget()
    {
        if (KeepsSight()) _lastSeenPos = tracker.PPosition;

       
        if (_burstTimer > 0f)
        {
            _burstTimer -= Time.deltaTime;
            if (!MoveStraight(_burstDir, burstSpeed)) _burstTimer = 0f;   
            if (footstepSound != null) footstepSound.pitch = 1.6f;
            return;
        }

        _speed = Mathf.MoveTowards(_speed, maxSpeed, acceleration * Time.deltaTime);
        MoveTo(_lastSeenPos, _speed, tracker.Facing);

        if (Facing != _lastFacing)
        {
            _speed = Mathf.Max(minSpeed, _speed * turnSlow);
            _lastFacing = Facing;
        }

        if (footstepSound != null) footstepSound.pitch = Mathf.Lerp(0.9f, 1.6f, _speed / maxSpeed);
    }

    public bool LostPlayer()
    {
        return _burstTimer <= 0f && !KeepsSight() && HasArrived(_lastSeenPos);
    }

    public bool PlayerInDetectRange()
    {
        return Vector2.Distance(transform.position, tracker.PPosition) <= sightRange;
    }

    public void GiveUpSearch()
    {
        _lostTrack = true;
    }

    public void Vanish()
    {
        _lostTrack = false;
        StopFootstep();
        LeavePuddle();
        Hide();
        _respawnTime = Time.time + respawnCooldown;
        if (Vanished != null) Vanished();
    }

    public void StopFootstep()
    {
        if (footstepSound != null) footstepSound.Stop();
    }

    public void CheckCatch()
    {
        if (_caught || tracker.IsSafe) return;

        if (Vector2.Distance(transform.position, tracker.PPosition) < catchDistance)
        {
            _caught = true;
            Debug.Log("잡힘! (광란형)");
            StopMove();
            EnemyDirector.NotifyCaught();
        }
    }

    // isTrigger 이므로 플레이어와 닿으면 즉사 (밀어내지 않음)
    private void OnTriggerStay2D(Collider2D other)
    {
        if (_caught || tracker.IsSafe) return;
        if (other.GetComponentInParent<Player>() == null) return;

        _caught = true;
        Debug.Log("잡힘! (광란형 접촉)");
        StopMove();
        EnemyDirector.NotifyCaught();
    }
}

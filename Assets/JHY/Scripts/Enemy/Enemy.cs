using Unity.IO.LowLevel.Unsafe;
using UnityEngine;

public class Enemy : AbstractEnemy
{
    public PlayerTracker tracker;
    public EnemyStateMachine stateMachine = new EnemyStateMachine();

    public bool IsChasing { get { return stateMachine.CurrentState is ChaseState; } }
    public bool WaitingAppear { get { return _waitingAppear; } }
    public bool IsLosing { get { return stateMachine.CurrentState is LoseState; } }
    public bool GaveUp { get; private set; }          
    public Vector2 LostPos { get; private set; }
    private Vector2 _appearPos;
    private float _appearDelay;
    private bool _waitingAppear;
    public float loseTime = 5f;

    [Header("자취")]
    public BlackPuddle puddlePrefab;
    public Transform puddleTrans;

    protected override void Awake()
    {
        base.Awake();
        stateMachine.AddState(EnemyType.Inactive, new InactiveState(this, stateMachine, "Inactive"));
        stateMachine.AddState(EnemyType.Chase, new ChaseState(this, stateMachine, "Chase"));
        stateMachine.AddState(EnemyType.Lose, new LoseState(this, stateMachine, "Lose"));
        stateMachine.Initialize(EnemyType.Inactive);
    }

    private void Update()
    {
        stateMachine.CurrentState.UpdateState();
    }

    public void Appear(Vector2 pos, float delay, bool addDelay = false)
    {
        _appearPos = pos;
        _appearDelay = addDelay ? Mathf.Max(_appearDelay, 0f) + delay : delay;
        _waitingAppear = true;
        stateMachine.ChangeState(EnemyType.Inactive);
    }

    public void Hide()
    {
        _waitingAppear = false;
        GaveUp = false;
        stateMachine.ChangeState(EnemyType.Inactive);
    }
    public bool IsVisibleNow { get { return !(stateMachine.CurrentState is InactiveState); } }

    public void LeavePuddle()
    {
        if (puddlePrefab == null) return;
        Instantiate(puddlePrefab, puddleTrans.position, Quaternion.identity);
    }

    public void LosePlayer(Vector2 pos)
    {
        LostPos = pos;
        GaveUp = false;
        stateMachine.ChangeState(EnemyType.Lose);
    }
    public void ResumeChase()
    {
        GaveUp = false;
        stateMachine.ChangeState(EnemyType.Chase);
    }
    public void GiveUp()
    {
        GaveUp = true;
    }
    public bool TickAppear(float dt)
    {
        if (!_waitingAppear) return false;

        _appearDelay -= dt;
        if (_appearDelay > 0f) return false;

        _waitingAppear = false;
        Teleport(_appearPos);
        return true;
    }

    public void ChaseTarget()
    {
        MoveTo(tracker.PPosition, chaseSpeed, tracker.Facing);
    }

    public override void AniEndTrigger()
    {
        base.AniEndTrigger();
        stateMachine.CurrentState.AnimationEndTrigger();
    }
}

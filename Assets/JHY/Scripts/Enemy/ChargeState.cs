using UnityEngine;

public class ChargeState : EnemyState
{
    private FrenzyEnemy _frenzy;

    public ChargeState(FrenzyEnemy enemy, EnemyStateMachine stateMachine, string animBoolName): base(enemy, stateMachine, animBoolName)
    {
        _frenzy = enemy;
    }
    public override void Enter()
    {
        base.Enter();
        Debug.Log("Charge");
        _frenzy.StartCharge();
    }
    public override void UpdateState()
    {
        base.UpdateState();
        _frenzy.ChargeTarget();
        _frenzy.CheckCatch();

        if (_frenzy.LostPlayer())
            _stateMachine.ChangeState(EnemyType.Search);
    }
    public override void Exit()
    {
        _frenzy.StopFootstep();
        base.Exit();
    }
}

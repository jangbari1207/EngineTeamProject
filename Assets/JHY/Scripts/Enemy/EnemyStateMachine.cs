using System.Collections.Generic;
using UnityEngine;
public enum EnemyType
{
    Inactive,
    Chase,
    Patrol,       
    Charge,
    Search,
    Attack,
    Lose
}
public class EnemyStateMachine
{
    private Dictionary<EnemyType, EnemyState> stateDict = new();
    public EnemyState CurrentState { get; private set; }
    public void Initialize(EnemyType startState)
    {
        CurrentState = stateDict[startState];
        CurrentState.Enter();
    }
    public void AddState(EnemyType stateType, EnemyState state)
    {
        try
        {
            stateDict.Add(stateType, state);
        }
        catch (System.ArgumentException e)
        {
            Debug.LogWarning($"[EnemyStateMachine] {stateType} 상태가 이미 등록됨: {e.Message}");
        }
    }

    public void ChangeState(EnemyType stateType)
    {
        try
        {
            EnemyState next = stateDict[stateType];  
            if (CurrentState != null) CurrentState.Exit();
            CurrentState = next;
            CurrentState?.Enter();
        }
        catch (KeyNotFoundException)
        {
            Debug.LogError($"[EnemyStateMachine] 등록되지 않은 상태로 전환 시도: {stateType}. 현재 상태 유지");
        }
    }
}

using System;
using UnityEngine;

[RequireComponent(typeof(OraganRenderer_JCY))]
public abstract class IOrgansEffects_JCY : MonoBehaviour
{
    public OraganRenderer_JCY RenderCompo { get; private set; }
    public abstract void Deformation(int amount);

    [Header("기력 (장기 개별)")]
    [SerializeField, Min(1f)] private float maxStamina = 100f;
    [Tooltip("이 단계 이상이면 기력이 감소")]
    [SerializeField, Min(1)] private int drainDegree = 3;
    [SerializeField, Min(0f)] private float drainPerSecond = 1f;
    [Tooltip("변형 없음(0단계)일 때 초당 회복")]
    [SerializeField, Min(0f)] private float recoverHealthyPerSecond = 1f;
    [Tooltip("변형 1~2단계일 때 초당 회복")]
    [SerializeField, Min(0f)] private float recoverDeformedPerSecond = 0.5f;
    [SerializeField] private float stamina;

    public float Stamina => stamina;
    public float MaxStamina => maxStamina;
    public bool IsExhausted { get; private set; }
    public virtual int CurrentDegree => 0;

    public static event Action<IOrgansEffects_JCY> OnOrganExhausted;

    public virtual void Awake()
    {
        RenderCompo = GetComponentInChildren<OraganRenderer_JCY>();
        stamina = maxStamina;
    }

    public void TickStamina(float deltaTime)
    {
        if (IsExhausted)
            return;

        int d = CurrentDegree;
        if (d >= drainDegree)
            stamina -= drainPerSecond * deltaTime;
        else if (d <= 0)
            stamina += recoverHealthyPerSecond * deltaTime;
        else
            stamina += recoverDeformedPerSecond * deltaTime;

        stamina = Mathf.Clamp(stamina, 0f, maxStamina);

        if (stamina <= 0f)
        {
            IsExhausted = true;
            Debug.Log($"{name} 기력 0 → 사망", this);
            OnOrganExhausted?.Invoke(this);
        }
    }

    public abstract void OragonDamage();
    public abstract void OragonHealth();
}

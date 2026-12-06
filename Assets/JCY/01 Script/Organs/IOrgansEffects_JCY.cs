using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(OraganRenderer_JCY))]
public abstract class IOrgansEffects_JCY : MonoBehaviour, ISaveable_JCY
{
    public OraganRenderer_JCY RenderCompo { get; private set; }
    public abstract void Deformation(int amount);

    public const float SharedMaxStamina = 100f;
    private const float RecoverHealthyPerSecond = 1f;    
    private const float RecoverDeformedPerSecond = 0.5f;

    private static float s_stamina = SharedMaxStamina;
    private static bool s_exhausted;
    private static readonly List<IOrgansEffects_JCY> s_organs = new List<IOrgansEffects_JCY>();

    [Header("기력 (공용 기력에 대한 이 장기의 영향)")]
    [Tooltip("이 단계 이상이면 공용 기력을 소모 (최종 단계 2보다 크게 적혀 있어도 2로 취급)")]
    [SerializeField, Min(1)] private int drainDegree = MaxDegree;
    [Tooltip("drainDegree 이상일 때 공용 기력 초당 소모량 (여러 장기가 동시에 소모하면 합산)")]
    [SerializeField, Min(0f)] private float drainPerSecond = 1f;
    [Tooltip("변형 최고 단계에서 능력을 또 쓰면 깎이는 공용 기력")]
    [SerializeField, Min(0f)] private float overusePenalty = 10f;

    // 변형 단계 : 0(기본) / 1 / 2(최종)
    public const int MaxDegree = 2;

    public float Stamina => s_stamina;
    public float MaxStamina => SharedMaxStamina;
    public bool IsExhausted => s_exhausted;
    public static float SharedStamina => s_stamina;
    public static bool SharedExhausted => s_exhausted;
    public virtual int CurrentDegree => 0;

    public static event Action<IOrgansEffects_JCY> OnOrganExhausted;
    public static event Action<IOrgansEffects_JCY> OnOverusePenalty;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        s_organs.Clear();
        ResetSharedStamina();
        OnOrganExhausted = null;
        OnOverusePenalty = null;
    }

    public static void ResetSharedStamina()
    {
        s_stamina = SharedMaxStamina;
        s_exhausted = false;
    }

    public virtual void Awake()
    {
        RenderCompo = GetComponentInChildren<OraganRenderer_JCY>();
    }

    protected virtual void OnEnable()
    {
        if (s_organs.Count == 0)
            ResetSharedStamina();
        if (!s_organs.Contains(this))
            s_organs.Add(this);
    }

    protected virtual void OnDisable()
    {
        s_organs.Remove(this);
    }

    public static void TickSharedStamina(float deltaTime)
    {
        if (s_exhausted || s_organs.Count == 0)
            return;

        float drain = 0f;
        bool anyDeformed = false;
        IOrgansEffects_JCY drainer = null;
        foreach (var organ in s_organs)
        {
            if (organ == null) continue;
            int d = organ.CurrentDegree;
            if (d > 0) anyDeformed = true;
            if (d >= Mathf.Min(organ.drainDegree, MaxDegree))
            {
                drain += organ.drainPerSecond;
                drainer = organ;
            }
        }

        if (drain > 0f)
            s_stamina -= drain * deltaTime;
        else
            s_stamina += (anyDeformed ? RecoverDeformedPerSecond : RecoverHealthyPerSecond) * deltaTime;

        s_stamina = Mathf.Clamp(s_stamina, 0f, SharedMaxStamina);
        CheckExhausted(drainer);
    }

    protected void ApplyOverusePenalty()
    {
        if (s_exhausted)
            return;

        s_stamina = Mathf.Clamp(s_stamina - overusePenalty, 0f, SharedMaxStamina);
        OnOverusePenalty?.Invoke(this);
        Debug.Log($"{name} 최고 단계에서 능력 사용 → 공용 기력 -{overusePenalty:0} (남은 기력 {s_stamina:0.0})", this);
        CheckExhausted(this);
    }

    public static void DamageSharedStamina(float amount)
    {
        if (s_exhausted || amount <= 0f)
            return;

        s_stamina = Mathf.Clamp(s_stamina - amount, 0f, SharedMaxStamina);
        Debug.Log($"피해 → 공용 기력 -{amount:0} (남은 기력 {s_stamina:0.0})");
        CheckExhausted(s_organs.Count > 0 ? s_organs[0] : null);   
    }

    private static void CheckExhausted(IOrgansEffects_JCY cause)
    {
        if (s_exhausted || s_stamina > 0f)
            return;

        s_exhausted = true;
        Debug.Log($"공용 기력 0 → 사망 (원인: {(cause != null ? cause.name : "없음")})");
        OnOrganExhausted?.Invoke(cause);
    }

    public abstract void OragonDamage();
    public abstract void OragonHealth();

    // ───────── 세이브 (변형 단계 + 기력) ─────────
    // 장기는 종류마다 하나씩이라 ID 를 타입 이름으로 고정 (예: Organ_Eye_JCY)
    public string SaveId => "Organ_" + GetType().Name;
    public int RestoreOrder => SaveOrder_JCY.WorldObject;

    public string CaptureState()
    {
        return JsonUtility.ToJson(new OrganSaveData_JCY
        {
            degree = CurrentDegree,
            stamina = s_stamina
        });
    }

    public void RestoreState(string json)
    {
        OrganSaveData_JCY data = JsonUtility.FromJson<OrganSaveData_JCY>(json);
        // 기력은 모든 장기가 공유하는 static 값 → 장기마다 같은 값이 저장/복원됨
        s_stamina = Mathf.Clamp(data.stamina, 0f, SharedMaxStamina);
        s_exhausted = false; // 기력 0 이면 다음 TickSharedStamina 에서 다시 판정
        RestoreDegree(Mathf.Max(0, data.degree));
    }

    /// <summary>
    /// 불러오기: 변형 단계를 바로 적용 (효과음 / 화면 번쩍임 같은 '변형되는 순간' 연출은 하지 않고 결과 상태만)
    /// </summary>
    protected abstract void RestoreDegree(int degree);
}

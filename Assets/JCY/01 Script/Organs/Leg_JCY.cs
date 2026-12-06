using UnityEngine;
using UnityEngine.InputSystem;

public class Leg_JCY : IOrgansEffects_JCY
{
    [SerializeField] private PlayerMovement movement;
    [SerializeField] private int degree;
    [Tooltip("해금 여부를 확인할 매니저. 비우면 씬에서 찾는다. 해금 전에는 Shift를 눌러도 아무 일도 없다")]
    [SerializeField] private OragansManager_JCY organsManager;

    [Header("속도 증가 (Shift 누르면 잠깐 빨라짐)")]
    [SerializeField] private float boostMultiplier = 1.8f;  // 몇 배 빨라질지
    [SerializeField] private float boostDuration = 4f;      // 몇 초 동안 빨라질지
    [SerializeField] private int usesPerStage = 2;          // 몇 번 쓰면 변형 1단계 올라갈지

    [Header("변형 발현 효과음")]
    [SerializeField] private AudioClip boneBreakSound;
    [SerializeField, Range(0f, 1f)] private float boneBreakVolume = 1f;

    private float _boostTimer;   // 남은 속도 증가 시간
    private int _useCount;       // 지금까지 쓴 횟수
    private AudioSource _audio;

    public bool IsBoosting => _boostTimer > 0f;
    public override int CurrentDegree => degree;

    public override void Awake()
    {
        base.Awake();
        _audio = gameObject.AddComponent<AudioSource>();
        _audio.playOnAwake = false;
        _audio.spatialBlend = 0f;
    }

    private void Start()
    {
        if (movement == null)
            movement = FindFirstObjectByType<PlayerMovement>();
        if (organsManager == null)
            organsManager = FindMyManager();
        ApplySpeedMultiplier();
        ApplyBottomBorder(false);
    }

    // 씬에 매니저가 여러 개여도, 이 다리를 _leg 로 가진 매니저를 우선으로 쓴다
    private OragansManager_JCY FindMyManager()
    {
        OragansManager_JCY[] all = FindObjectsByType<OragansManager_JCY>(FindObjectsSortMode.None);
        foreach (OragansManager_JCY m in all)
            if (m.Leg == this)
                return m;
        return all.Length > 0 ? all[0] : null;
    }

    // 3스테이지에서 해금되기 전에는 다리 능력을 못 쓴다 (매니저가 없으면 막지 않음)
    private bool CanUseAbility => organsManager == null || organsManager.LegUnlocked;

    protected override void OnEnable()
    {
        base.OnEnable();
        ApplyBottomBorder(false);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        BottomBloodBorder.SetDegree(0, false);
    }

    private void Update()
    {
        if (movement == null || Keyboard.current == null)
            return;

        // Shift를 누른 순간 + 이미 사용 중이 아닐 때만 사용 (사용 중엔 다시 못 씀)
        bool shiftDown = Keyboard.current.leftShiftKey.wasPressedThisFrame || Keyboard.current.rightShiftKey.wasPressedThisFrame;
        if (shiftDown && IsBoosting == false && CanUseAbility)
        {
            StartBoost();
        }

        // 속도 증가 시간 줄이기
        if (IsBoosting)
        {
            _boostTimer -= Time.deltaTime;
            if (_boostTimer <= 0f)
            {
                movement.SetChargeMultiplier(1f);   // 원래 속도로
            }
        }
    }

    private void StartBoost()
    {
        _boostTimer = boostDuration;
        movement.SetChargeMultiplier(boostMultiplier);

        // 이미 최고 단계에서 또 쓰면 기력 페널티 (단계는 더 안 오름)
        if (degree >= MaxDegree)
        {
            ApplyOverusePenalty();
            return;
        }

        _useCount++;
        if (_useCount >= usesPerStage)
        {
            _useCount = 0;
            OragonDamage();
        }
    }

    public override void Deformation(int amount)
    {
        if (amount > 0)
            OragonDamage();
        else if (amount < 0)
            OragonHealth();
    }

    public override void OragonDamage()
    {
        if (degree >= MaxDegree)
            return;

        degree++;
        ApplySpeedMultiplier();

        if (boneBreakSound != null)
            _audio.PlayOneShot(boneBreakSound, boneBreakVolume);
        ApplyBottomBorder(true);
    }

    public override void OragonHealth()
    {
        if (degree <= 0)
            return;

        degree--;
        _useCount = 0;
        ApplySpeedMultiplier();
        ApplyBottomBorder(false);
    }

    protected override void RestoreDegree(int restoredDegree)
    {
        degree = Mathf.Clamp(restoredDegree, 0, MaxDegree);
        _useCount = 0;
        if (movement == null)
            movement = FindFirstObjectByType<PlayerMovement>();
        ApplySpeedMultiplier();
        ApplyBottomBorder(false);
    }

    private void ApplyBottomBorder(bool flash)
    {
        BottomBloodBorder.SetDegree(degree, flash);
    }

    private void ApplySpeedMultiplier()
    {
        if (movement != null)
            movement.SetOrganSpeedMultiplier(GetSpeedMultiplier());
    }

    private float GetSpeedMultiplier()
    {
        switch (degree)
        {
            case 0: return 1f;
            case 1: return 0.8f;
            default: return 0.4f; // 2단계(최종)
        }
    }
}

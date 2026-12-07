using UnityEngine;
using UnityEngine.InputSystem;

public class Leg_JCY : IOrgansEffects_JCY
{
    [SerializeField] private PlayerMovement movement;
    [SerializeField] private int degree;
    [Tooltip("해금 여부를 확인할 매니저. 비우면 씬에서 찾는다. 해금 전에는 Shift를 눌러도 아무 일도 없다")]
    [SerializeField] private OragansManager_JCY organsManager;

    [Header("속도 증가 (Shift 누르면 잠깐 빨라짐)")]
    [SerializeField] private float boostMultiplier = 1.8f;
    [SerializeField] private float boostDuration = 4f;
    [SerializeField] private int usesPerStage = 2;

    [Header("변형 발현 효과음")]
    [SerializeField] private AudioClip boneBreakSound;
    [SerializeField, Range(0f, 1f)] private float boneBreakVolume = 1f;

    private float _boostTimer;
    private int _useCount;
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

    private OragansManager_JCY FindMyManager()
    {
        OragansManager_JCY[] all = FindObjectsByType<OragansManager_JCY>(FindObjectsSortMode.None);
        foreach (OragansManager_JCY m in all)
            if (m.Leg == this)
                return m;
        return all.Length > 0 ? all[0] : null;
    }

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

        bool shiftDown = Keyboard.current.leftShiftKey.wasPressedThisFrame || Keyboard.current.rightShiftKey.wasPressedThisFrame;
        if (shiftDown && IsBoosting == false && CanUseAbility)
        {
            StartBoost();
        }

        if (IsBoosting)
        {
            _boostTimer -= Time.deltaTime;
            if (_boostTimer <= 0f)
            {
                movement.SetChargeMultiplier(1f);
            }
        }
    }

    private void StartBoost()
    {
        _boostTimer = boostDuration;
        movement.SetChargeMultiplier(boostMultiplier);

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
            default: return 0.4f;
        }
    }
}

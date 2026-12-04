using UnityEngine;
using UnityEngine.InputSystem;

public class Leg_JCY : IOrgansEffects_JCY
{
    [SerializeField] private PlayerMovement movement;
    [SerializeField] private int degree;

    [Header("속도 증가 (Shift 누르면 잠깐 빨라짐)")]
    [SerializeField] private float boostMultiplier = 1.8f;  // 몇 배 빨라질지
    [SerializeField] private float boostDuration = 4f;      // 몇 초 동안 빨라질지
    [SerializeField] private int usesPerStage = 2;          // 몇 번 쓰면 변형 1단계 올라갈지

    [Header("변형 발현 (화면 아래 붉어짐 + 효과음)")]
    [SerializeField] private AudioClip boneBreakSound;
    [SerializeField, Range(0f, 1f)] private float boneBreakVolume = 1f;
    [SerializeField] private Color bottomRedColor = new Color(0.5f, 0f, 0f, 1f);
    [Tooltip("변형 1, 2, 3단계일 때 붉은 영역 높이 (화면 높이 대비 0~1)")]
    [SerializeField] private float[] bottomRedHeightByDegree = { 0.15f, 0.3f, 0.5f };
    [Tooltip("변형 1, 2, 3단계일 때 진하기 (0~1)")]
    [SerializeField] private float[] bottomRedIntensityByDegree = { 0.4f, 0.55f, 0.7f };
    [SerializeField, Min(0.01f)] private float bottomRedChangeSpeed = 0.5f;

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
        ApplySpeedMultiplier();
    }

    private void Update()
    {
        if (movement == null || Keyboard.current == null)
            return;

        // Shift를 누른 순간 + 이미 사용 중이 아닐 때만 사용 (사용 중엔 다시 못 씀)
        bool shiftDown = Keyboard.current.leftShiftKey.wasPressedThisFrame || Keyboard.current.rightShiftKey.wasPressedThisFrame;
        if (shiftDown && IsBoosting == false)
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
        ApplyBottomRed();
    }

    public override void OragonHealth()
    {
        if (degree <= 0)
            return;

        degree--;
        _useCount = 0;
        ApplySpeedMultiplier();
        ApplyBottomRed();
    }

    protected override void RestoreDegree(int restoredDegree)
    {
        degree = Mathf.Clamp(restoredDegree, 0, 3);
        _useCount = 0;
        if (movement == null)
            movement = FindFirstObjectByType<PlayerMovement>();
        ApplySpeedMultiplier();
        ApplyBottomRed(); // 뼈 부러지는 소리는 내지 않음
    }

    private void ApplyBottomRed()
    {
        float height = 0f;
        float intensity = 0f;
        if (degree > 0)
        {
            height = bottomRedHeightByDegree[degree - 1];
            intensity = bottomRedIntensityByDegree[degree - 1];
        }
        BottomRedEdge_JCY.Set(bottomRedColor, intensity, height, bottomRedChangeSpeed);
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
            case 1: return 0.8f;
            case 2: return 0.6f;
            case 3: return 0.4f;
            default: return 1f;
        }
    }
}

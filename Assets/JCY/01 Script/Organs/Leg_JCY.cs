using UnityEngine;
using UnityEngine.InputSystem;

public class Leg_JCY : IOrgansEffects_JCY
{
    [SerializeField] private PlayerMovement movement;
    [SerializeField] private int degree;

    [Header("차지 대시 (Shift 누르고 있다가 떼기)")]
    [SerializeField, Min(0f)] private float minDashDistance = 1f;
    [SerializeField, Min(0f)] private float maxDashDistance = 5f;
    [Tooltip("최대 거리까지 차지되는 시간")]
    [SerializeField, Min(0.01f)] private float chargeTime = 1.2f;
    [Tooltip("차지 중 이동속도 배율")]
    [SerializeField, Range(0f, 1f)] private float chargeMoveMultiplier = 0.4f;
    [SerializeField, Min(0.01f)] private float dashDuration = 0.15f;
    [Tooltip("몇 번 대시할 때마다 변형이 1단계 진행되는지")]
    [SerializeField, Min(1)] private int dashesPerStage = 2;
    [SerializeField] private Color ringColor = new Color(0.65f, 0.35f, 1f, 0.9f);
    [Tooltip("게임 스프라이트의 Pixels Per Unit (픽셀 크기 맞춤)")]
    [SerializeField, Min(1f)] private float ringPixelsPerUnit = 20f;

    [Header("변형 발현 (화면 아래 붉어짐 + 효과음)")]
    [SerializeField] private AudioClip boneBreakSound;
    [SerializeField, Range(0f, 1f)] private float boneBreakVolume = 1f;
    [SerializeField] private Color bottomRedColor = new Color(0.5f, 0f, 0f, 1f);
    [Tooltip("변형 1, 2, 3단계일 때 붉은 영역 높이 (화면 높이 대비 0~1)")]
    [SerializeField] private float[] bottomRedHeightByDegree = { 0.15f, 0.3f, 0.5f };
    [Tooltip("변형 1, 2, 3단계일 때 진하기 (0~1)")]
    [SerializeField] private float[] bottomRedIntensityByDegree = { 0.4f, 0.55f, 0.7f };
    [SerializeField, Min(0.01f)] private float bottomRedChangeSpeed = 0.5f;

    private bool _charging;
    private float _chargeTimer;
    private int _dashCount;
    private PixelRing_JCY _ring;
    private AudioSource _audio;

    public bool IsCharging => _charging;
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
        CreateRing();
    }

    private void Update()
    {
        UpdateCharge();
    }


    private void UpdateCharge()
    {
        if (movement == null || Keyboard.current == null)
            return;

        bool shift = Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed;

        if (!_charging)
        {
            if (shift && !movement.IsDashing)
            {
                _charging = true;
                _chargeTimer = 0f;
                movement.SetChargeMultiplier(chargeMoveMultiplier);
                _ring.gameObject.SetActive(true);
                _ring.SetRadius(minDashDistance);
            }
            return;
        }

        if (shift)
        {
            _chargeTimer += Time.deltaTime;
            _ring.SetRadius(CurrentDashDistance());
            return;
        }

        _charging = false;
        _ring.gameObject.SetActive(false);
        movement.SetChargeMultiplier(1f);
        movement.Dash(movement.FacingDir, CurrentDashDistance(), dashDuration);
        OnDashUsed();
    }

    private float CurrentDashDistance()
    {
        return Mathf.Lerp(minDashDistance, maxDashDistance, _chargeTimer / chargeTime);
    }

    private void OnDashUsed()
    {
        _dashCount++;
        if (_dashCount >= dashesPerStage)
        {
            _dashCount = 0;
            OragonDamage();
        }
    }

    private void CreateRing()
    {
        if (movement == null)
            return;

        _ring = PixelRing_JCY.Create(movement.transform, ringColor, ringPixelsPerUnit);
        _ring.gameObject.SetActive(false);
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
        if (degree >= 3)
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
        _dashCount = 0;
        ApplySpeedMultiplier();
        ApplyBottomRed();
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
            case 1: return 0.9f;
            case 2: return 0.75f;
            case 3: return 0.5f;
            default: return 1f;
        }
    }
}

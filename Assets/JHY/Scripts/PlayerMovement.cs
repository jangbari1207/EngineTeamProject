using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public Rigidbody2D RbCompo { get; private set; }
    [SerializeField] private float _speed = 5f;

    public float BaseSpeed => _speed;
    public bool IsDashing => _dashTimer > 0f;
    public Vector2 FacingDir { get; private set; } = Vector2.down;   // 마지막으로 움직인 방향

    private Vector2 _moveDir;
    private float _organSpeedMultiplier = 1f;   // 다리 변형에 따른 속도
    private float _chargeMultiplier = 1f;       // 대시 차지 중 감속

    private Vector2 _dashVelocity;
    private float _dashTimer;

    private void Awake()
    {
        RbCompo = GetComponent<Rigidbody2D>();
    }

    private void FixedUpdate()
    {
        if (_dashTimer > 0f)
        {
            RbCompo.linearVelocity = _dashVelocity;
            _dashTimer -= Time.fixedDeltaTime;
            return;
        }

        RbCompo.linearVelocity = _moveDir * _speed * _organSpeedMultiplier * _chargeMultiplier;
    }

    public void SetOrganSpeedMultiplier(float multiplier)
    {
        _organSpeedMultiplier = Mathf.Max(0f, multiplier);
    }

    public void SetChargeMultiplier(float multiplier)
    {
        _chargeMultiplier = Mathf.Max(0f, multiplier);
    }

    public void SetDir(Vector2 inputVector)
    {
        _moveDir = inputVector;
        if (inputVector != Vector2.zero)
            FacingDir = inputVector.normalized;
    }

    // dir 방향으로 distance만큼 duration초 동안 이동 (벽에 막히면 멈춤)
    public void Dash(Vector2 dir, float distance, float duration)
    {
        duration = Mathf.Max(0.01f, duration);
        _dashVelocity = dir.normalized * (distance / duration);
        _dashTimer = duration;
    }
}

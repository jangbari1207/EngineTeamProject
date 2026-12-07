using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class FootstepSound : MonoBehaviour
{
    public SoundSO footstepSFX;
    public SoundSO dashSFX;

    [Tooltip("기본 속도로 걸을 때 발소리 간격(초)")]
    public float stepInterval = 0.4f;
    [Tooltip("이 속도보다 느리면 멈춘 것으로 본다")]
    public float minSpeed = 0.1f;
    [Tooltip("다리 변형 등으로 빨라지면 발소리도 빨라진다")]
    public bool scaleWithSpeed = true;

    private Rigidbody2D _rb;
    private PlayerMovement _move;
    private float _timer;
    private bool _wasDashing;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _move = GetComponent<PlayerMovement>();
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || SoundManager.Instance == null) return;

        bool dashing = _move != null && _move.IsDashing;
        if (dashing && !_wasDashing && dashSFX != null) SoundManager.Instance.PlaySFX(dashSFX);
        _wasDashing = dashing;
        if (dashing) return;

        float speed = _rb.linearVelocity.magnitude;
        if (speed < minSpeed)
        {
            _timer = 0f;
            return;
        }

        float rate = 1f;
        if (scaleWithSpeed && _move != null && _move.BaseSpeed > 0f)
            rate = Mathf.Max(0.25f, speed / _move.BaseSpeed);

        _timer -= Time.deltaTime * rate;
        if (_timer <= 0f)
        {
            if (footstepSFX != null) SoundManager.Instance.PlaySFX(footstepSFX);
            _timer = stepInterval;
        }
    }
}

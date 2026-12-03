using UnityEngine;

// 플레이어(Rigidbody2D, PlayerMovement가 있는 오브젝트)에 붙인다.
// 실제 이동 속도를 보고 발소리를 낸다. 벽에 막혀 멈춰 있으면 소리가 나지 않는다.
[RequireComponent(typeof(Rigidbody2D))]
public class FootstepSound : MonoBehaviour
{
    public SoundSO footstepSFX;     // clips에 발소리 여러 개 + pitchRandom 0.1 정도 추천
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
            _timer = 0f;   // 다시 걷기 시작하면 바로 첫 발소리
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

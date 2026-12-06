using UnityEngine;

// 적이 움직이는 방향에 맞춰 그림을 바꾼다.
// - 좌우로 갈 때: 옆모습(sideFrames, 오른쪽을 보는 그림). 왼쪽이면 좌우 뒤집기
// - 위로 갈 때: 뒷모습(upFrames)
// - 아래로 가거나 멈춰 있을 때: Animator 가 정한 원래 그림(앞모습) 그대로
// Animator 가 그림을 바꾼 '뒤에' 덮어써야 하므로 LateUpdate 에서 처리한다. 그림(SpriteRenderer)이 있는 Square 에 붙인다.
[RequireComponent(typeof(SpriteRenderer))]
public class EnemyDirectionalSprite : MonoBehaviour
{
    [Tooltip("오른쪽을 보고 걷는 옆모습 (JHY/side)")]
    public Sprite[] sideFrames;
    [Tooltip("위로 걷는 뒷모습")]
    public Sprite[] upFrames;
    public float fps = 12f;

    [Tooltip("이 속도(유닛/초)보다 느리면 멈춘 것으로 보고 원래 그림을 쓴다")]
    public float minSpeed = 0.2f;
    [Tooltip("멈춘 뒤 이 시간 동안은 마지막 방향 그림을 유지 (칸 단위 이동에서 깜빡임 방지)")]
    public float holdTime = 0.15f;

    private enum Dir { Down, Side, Up }

    private SpriteRenderer _sr;
    private Transform _body;          // 실제로 움직이는 적 루트
    private Vector3 _lastPos;
    private Dir _dir = Dir.Down;
    private bool _left;
    private float _lastMoveTime = -999f;
    private float _animTime;

    private void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        AbstractEnemy enemy = GetComponentInParent<AbstractEnemy>();
        _body = enemy != null ? enemy.transform : transform.parent != null ? transform.parent : transform;
        _lastPos = _body.position;
    }

    private void OnEnable()
    {
        if (_body != null) _lastPos = _body.position;   // 순간이동 후 다시 보일 때 튀지 않게
        _dir = Dir.Down;
        _lastMoveTime = -999f;
    }

    private void LateUpdate()
    {
        Vector3 pos = _body.position;
        Vector2 delta = pos - _lastPos;
        _lastPos = pos;

        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Vector2 vel = delta / dt;
        // 한 프레임에 크게 움직였으면 순간이동으로 보고 무시
        bool moving = vel.magnitude > minSpeed && delta.magnitude < 2f;

        if (moving)
        {
            _lastMoveTime = Time.time;
            if (Mathf.Abs(vel.x) > Mathf.Abs(vel.y))
            {
                _dir = Dir.Side;
                _left = vel.x < 0f;
            }
            else
            {
                _dir = vel.y > 0f ? Dir.Up : Dir.Down;
            }
        }
        else if (Time.time - _lastMoveTime > holdTime)
        {
            _dir = Dir.Down;
        }

        Sprite[] frames = _dir == Dir.Side ? sideFrames : _dir == Dir.Up ? upFrames : null;
        if (frames == null || frames.Length == 0)
        {
            _sr.flipX = false;   // 앞모습은 Animator 그림 그대로
            _animTime = 0f;
            return;
        }

        _animTime += dt;
        int index = (int)(_animTime * fps) % frames.Length;
        if (frames[index] != null) _sr.sprite = frames[index];
        _sr.flipX = _dir == Dir.Side && _left;
    }
}

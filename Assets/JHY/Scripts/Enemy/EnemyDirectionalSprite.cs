using UnityEngine;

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
    private Transform _body;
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
        if (_body != null) _lastPos = _body.position;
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
            _sr.flipX = false;
            _animTime = 0f;
            return;
        }

        _animTime += dt;
        int index = (int)(_animTime * fps) % frames.Length;
        if (frames[index] != null) _sr.sprite = frames[index];
        _sr.flipX = _dir == Dir.Side && _left;
    }
}

using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInput : MonoBehaviour
{
    private const float DeadZone = 0.3f;

    public Vector2 MoveDir { get; private set; }

    private Vector2 _raw;
    private bool _horizontalFirst;

    public void OnMove(InputValue value)
    {
        Vector2 prev = _raw;
        _raw = value.Get<Vector2>();

        bool h = Mathf.Abs(_raw.x) > DeadZone;
        bool v = Mathf.Abs(_raw.y) > DeadZone;
        bool hNew = h && Mathf.Abs(prev.x) <= DeadZone;
        bool vNew = v && Mathf.Abs(prev.y) <= DeadZone;

        if (hNew && !vNew) _horizontalFirst = true;
        else if (vNew && !hNew) _horizontalFirst = false;
        else if (h != v) _horizontalFirst = h;

        if (h && (_horizontalFirst || !v))
            MoveDir = new Vector2(Mathf.Sign(_raw.x), 0f);
        else if (v)
            MoveDir = new Vector2(0f, Mathf.Sign(_raw.y));
        else
            MoveDir = Vector2.zero;
    }
}

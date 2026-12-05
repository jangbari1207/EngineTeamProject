using UnityEngine;

// 집사 걷기 애니메이션.
// 위치가 바뀌는 방향을 보고 가만히 / 아래 / 옆 / 위 걷기를 고른다.
// 문에서 걸어 나올 때, Helper 로 플레이어를 따라올 때, 사망 컷신에서 걸어 내려올 때 모두 알아서 바뀐다.
// 옆 걷기 그림은 오른쪽을 보고 있어서 왼쪽으로 갈 때는 좌우를 뒤집는다.
[RequireComponent(typeof(Animator))]
public class ButlerWalkAnim_JCY : MonoBehaviour
{
    // Resources 폴더 안의 컨트롤러 (Animator 에 컨트롤러가 비어 있으면 이걸 넣는다)
    private const string ControllerResourcePath = "ButlerWalk";

    private static readonly int IdleState = Animator.StringToHash("Butler_Idle");
    private static readonly int WalkDownState = Animator.StringToHash("Butler_WalkDown");
    private static readonly int WalkSideState = Animator.StringToHash("Butler_WalkSide");
    private static readonly int WalkUpState = Animator.StringToHash("Butler_WalkUp");

    [Tooltip("이 오브젝트가 움직이는 걸 보고 방향을 정한다. 비우면 자기 자신")]
    [SerializeField] private Transform motionSource;
    [Tooltip("이 속도(유닛/초)보다 빠르면 걷는 중으로 본다")]
    [SerializeField, Min(0f)] private float walkSpeedThreshold = 0.35f;
    [Tooltip("멈춘 걸로 보기까지 기다리는 시간 (따라오다 잠깐 느려질 때 깜빡이지 않게)")]
    [SerializeField, Min(0f)] private float stopDelay = 0.15f;
    [Tooltip("한 프레임에 이만큼 넘게 움직이면 걸은 게 아니라 순간이동(문 이동 등)으로 보고 무시한다")]
    [SerializeField, Min(0.1f)] private float teleportDistance = 1f;

    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private Vector3 lastPosition;
    private Vector2 smoothedVelocity;
    private float stillTime;
    private int currentState;

    /// <summary>실행 중에 오브젝트에 걷기 애니메이션을 붙인다 (컷신용 집사처럼 씬에 미리 안 붙어 있는 경우)</summary>
    public static ButlerWalkAnim_JCY AttachTo(GameObject target, Transform source = null)
    {
        if (target == null)
            return null;

        ButlerWalkAnim_JCY walkAnim = target.GetComponent<ButlerWalkAnim_JCY>();
        if (walkAnim == null)
            walkAnim = target.AddComponent<ButlerWalkAnim_JCY>();

        walkAnim.motionSource = source;
        walkAnim.ResetTracking();
        return walkAnim;
    }

    private void Awake()
    {
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (animator.runtimeAnimatorController == null)
        {
            RuntimeAnimatorController controller = Resources.Load<RuntimeAnimatorController>(ControllerResourcePath);
            if (controller != null)
                animator.runtimeAnimatorController = controller;
            else
                Debug.LogWarning($"집사 걷기 컨트롤러(Resources/{ControllerResourcePath})를 찾지 못했습니다.", this);
        }
    }

    private void OnEnable()
    {
        ResetTracking();
    }

    private void ResetTracking()
    {
        lastPosition = Source.position;
        smoothedVelocity = Vector2.zero;
        stillTime = stopDelay;
        currentState = 0;
    }

    private Transform Source => motionSource != null ? motionSource : transform;

    private void LateUpdate()
    {
        float deltaTime = Time.deltaTime;
        if (deltaTime <= 0f || animator == null || animator.runtimeAnimatorController == null)
            return;

        Vector3 position = Source.position;
        Vector2 moved = position - lastPosition;
        lastPosition = position;

        if (moved.sqrMagnitude > teleportDistance * teleportDistance)
        {
            // 문을 지나 순간이동한 경우: 걸은 걸로 치지 않는다
            smoothedVelocity = Vector2.zero;
            return;
        }

        smoothedVelocity = Vector2.Lerp(smoothedVelocity, moved / deltaTime, 1f - Mathf.Exp(-12f * deltaTime));

        if (smoothedVelocity.magnitude >= walkSpeedThreshold)
        {
            stillTime = 0f;
            PlayWalk(smoothedVelocity);
        }
        else
        {
            stillTime += deltaTime;
            if (stillTime >= stopDelay)
                PlayState(IdleState);
        }
    }

    private void PlayWalk(Vector2 velocity)
    {
        float absX = Mathf.Abs(velocity.x);
        float absY = Mathf.Abs(velocity.y);

        // 대각선으로 갈 때 옆/위아래가 계속 바뀌지 않게, 지금 방향을 조금 더 유지한다
        bool side = currentState == WalkSideState ? absX * 1.2f >= absY : absX > absY * 1.2f;

        if (side)
        {
            if (spriteRenderer != null)
                spriteRenderer.flipX = velocity.x < 0f;
            PlayState(WalkSideState);
        }
        else
        {
            if (spriteRenderer != null)
                spriteRenderer.flipX = false;
            PlayState(velocity.y > 0f ? WalkUpState : WalkDownState);
        }
    }

    private void PlayState(int state)
    {
        if (state == currentState)
            return;

        currentState = state;
        animator.Play(state, 0, 0f);
    }
}

using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 다리 HUD (legs-only-20px.aseprite 사용). UI Image 에 붙인다.
/// - 변형 단계(Leg_JCY.CurrentDegree) 0,1,2 → aseprite 태그 "0 - …", "1 - …", "2 - …" (3단계는 마지막 단계 유지)
/// - 가만히 있으면 Idle, 움직이면 Walk, 달리기(Shift 가속 / 대시) 중 움직이면 Sprint
/// 컴포넌트를 처음 붙이거나 ⋮ 메뉴의 "다리 스프라이트 불러오기" 를 누르면 aseprite 에서 프레임을 채운다.
/// </summary>
[RequireComponent(typeof(Image))]
public class LegHudIcon_JCY : MonoBehaviour
{
    private const string AsepritePath = "Assets/JCY/02 Sprite/legs-only-20px.aseprite";

    public enum MoveState { Idle, Walk, Sprint }

    [Serializable]
    public class LegStage
    {
        public OrganHudIcon_JCY.Stage idle;
        public OrganHudIcon_JCY.Stage walk;
        public OrganHudIcon_JCY.Stage sprint;
    }

    [Header("대상 (비우면 씬에서 찾음)")]
    [SerializeField] private Leg_JCY leg;
    [SerializeField] private PlayerMovement movement;

    [Header("변형 단계별 애니메이션 (0, 1, 2 ...) - 자동으로 채워짐")]
    [SerializeField] private LegStage[] stages;

    [Header("판정")]
    [Tooltip("이 속도(유닛/초)보다 빠르면 움직이는 것으로 본다")]
    [SerializeField, Min(0f)] private float moveThreshold = 0.05f;
    [Tooltip("체크하면 일시정지(Time.timeScale = 0) 중에도 재생")]
    [SerializeField] private bool useUnscaledTime = false;

    [Header("크기 (불러오기 할 때 적용)")]
    [Tooltip("aseprite 픽셀 1칸 = UI 몇 칸. 픽셀이 고르게 보이려면 정수 권장")]
    [SerializeField, Min(0.1f)] private float pixelScale = 6f;

    private Image image;
    private int currentStage = -1;
    private MoveState currentState;
    private OrganHudIcon_JCY.Stage currentAnim;
    private int frameIndex;
    private float frameTimer;

    public MoveState CurrentState => currentState;

    private void Awake()
    {
        image = GetComponent<Image>();
        image.preserveAspect = true;
        image.raycastTarget = false;

        if (leg == null)
            leg = FindFirstObjectByType<Leg_JCY>();
        if (movement == null)
            movement = FindFirstObjectByType<PlayerMovement>();
    }

    private void OnEnable()
    {
        currentStage = -1;
        Refresh(true);
    }

    private void Update()
    {
        Refresh(false);

        if (currentAnim == null || currentAnim.frames == null || currentAnim.frames.Length <= 1)
            return;

        Sprite[] frames = currentAnim.frames;
        frameTimer += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        float duration = GetFrameDuration(frameIndex);
        while (frameTimer >= duration)
        {
            frameTimer -= duration;
            frameIndex = (frameIndex + 1) % frames.Length;
            image.sprite = frames[frameIndex];
            duration = GetFrameDuration(frameIndex);
        }
    }

    // 변형 단계나 이동 상태가 바뀌면 해당 애니메이션의 첫 프레임부터 다시 재생
    private void Refresh(bool force)
    {
        int stage = GetStageIndex();
        MoveState state = GetMoveState();
        if (!force && stage == currentStage && state == currentState)
            return;

        currentStage = stage;
        currentState = state;
        currentAnim = GetAnim(stage, state);
        frameIndex = 0;
        frameTimer = 0f;

        if (image != null && currentAnim != null && currentAnim.frames != null && currentAnim.frames.Length > 0)
            image.sprite = currentAnim.frames[0];
    }

    private int GetStageIndex()
    {
        if (stages == null || stages.Length == 0)
            return -1;

        int degree = leg != null ? leg.CurrentDegree : 0;
        return Mathf.Clamp(degree, 0, stages.Length - 1);
    }

    private MoveState GetMoveState()
    {
        if (movement == null || movement.RbCompo == null)
            return MoveState.Idle;

        bool moving = movement.RbCompo.linearVelocity.sqrMagnitude > moveThreshold * moveThreshold;
        if (!moving)
            return MoveState.Idle;

        bool running = movement.IsDashing || (leg != null && leg.IsBoosting);
        return running ? MoveState.Sprint : MoveState.Walk;
    }

    // 원하는 상태 애니메이션이 비어 있으면 Walk → Idle 순서로 대신 쓴다
    private OrganHudIcon_JCY.Stage GetAnim(int stage, MoveState state)
    {
        if (stages == null || stage < 0 || stage >= stages.Length || stages[stage] == null)
            return null;

        LegStage s = stages[stage];
        OrganHudIcon_JCY.Stage anim = state == MoveState.Sprint ? s.sprint : state == MoveState.Walk ? s.walk : s.idle;
        if (!HasFrames(anim) && state == MoveState.Sprint)
            anim = s.walk;
        if (!HasFrames(anim))
            anim = s.idle;
        return HasFrames(anim) ? anim : null;
    }

    private static bool HasFrames(OrganHudIcon_JCY.Stage anim)
    {
        return anim != null && anim.frames != null && anim.frames.Length > 0;
    }

    private float GetFrameDuration(int index)
    {
        float[] durations = currentAnim != null ? currentAnim.durations : null;
        if (durations == null || durations.Length == 0)
            return 0.1f;
        return Mathf.Max(0.01f, durations[Mathf.Min(index, durations.Length - 1)]);
    }

#if UNITY_EDITOR
    // 컴포넌트를 처음 붙이면 스프라이트를 불러온다
    private void Reset()
    {
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null)
                LoadFromAseprite();
        };
    }

    // 태그 이름 "1 - Walk" → 1단계의 Walk 애니메이션
    [ContextMenu("다리 스프라이트 불러오기")]
    private void LoadFromAseprite()
    {
        if (!AsepriteHudUtil_JCY.ReadInfo(AsepritePath, out Vector2 canvasSize, out float[] durations,
                out System.Collections.Generic.List<AsepriteHudUtil_JCY.Tag> tags))
            return;

        var frames = AsepriteHudUtil_JCY.LoadFrameSprites(AsepritePath);
        if (frames.Count == 0)
            return;

        var result = new System.Collections.Generic.List<LegStage>();
        foreach (AsepriteHudUtil_JCY.Tag tag in tags)
        {
            if (!TryParseTag(tag.name, out int stageIndex, out MoveState state))
            {
                Debug.LogWarning($"[LegHudIcon_JCY] 태그 이름을 읽지 못해 건너뜁니다: \"{tag.name}\" (형식: \"단계 - Idle/Walk/Sprint\")", this);
                continue;
            }

            while (result.Count <= stageIndex)
                result.Add(new LegStage());

            OrganHudIcon_JCY.Stage anim = AsepriteHudUtil_JCY.BuildAnim(frames, durations, tag.from, tag.to);
            switch (state)
            {
                case MoveState.Idle: result[stageIndex].idle = anim; break;
                case MoveState.Walk: result[stageIndex].walk = anim; break;
                case MoveState.Sprint: result[stageIndex].sprint = anim; break;
            }
        }

        if (result.Count == 0)
        {
            Debug.LogError($"[LegHudIcon_JCY] {AsepritePath} 에서 \"단계 - Idle/Walk/Sprint\" 형식의 태그를 찾지 못했습니다.", this);
            return;
        }

        UnityEditor.Undo.RecordObject(this, "Load Leg HUD Frames");
        stages = result.ToArray();
        UnityEditor.EditorUtility.SetDirty(this);

        Image img = GetComponent<Image>();
        UnityEditor.Undo.RecordObject(img, "Load Leg HUD Sprite");
        OrganHudIcon_JCY.Stage first = GetAnim(0, MoveState.Idle);
        if (first != null)
            img.sprite = first.frames[0];
        img.preserveAspect = true;
        img.raycastTarget = false;
        UnityEditor.EditorUtility.SetDirty(img);

        // aseprite 캔버스 크기 × 배율로 크기 맞추기
        RectTransform rect = (RectTransform)transform;
        UnityEditor.Undo.RecordObject(rect, "Resize Leg HUD");
        rect.sizeDelta = canvasSize * pixelScale;
        UnityEditor.EditorUtility.SetDirty(rect);

        Debug.Log($"[LegHudIcon_JCY] 다리 HUD 스프라이트 불러오기 완료 ({result.Count}단계)", this);
    }

    private static bool TryParseTag(string tagName, out int stageIndex, out MoveState state)
    {
        stageIndex = 0;
        state = MoveState.Idle;
        if (string.IsNullOrEmpty(tagName))
            return false;

        int dash = tagName.IndexOf('-');
        if (dash < 0 || !int.TryParse(tagName.Substring(0, dash).Trim(), out stageIndex) || stageIndex < 0)
            return false;

        return Enum.TryParse(tagName.Substring(dash + 1).Trim(), true, out state);
    }
#endif
}

using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI Image에 붙여서 장기(눈 등)의 변형 단계에 맞는 프레임 애니메이션을 재생한다.
/// 단계 0,1,2 → stages[0],[1],[2]. 단계가 스프라이트 묶음보다 크면 마지막 묶음을 쓴다.
/// </summary>
[RequireComponent(typeof(Image))]
public class OrganHudIcon_JCY : MonoBehaviour
{
    [Serializable]
    public class Stage
    {
        public Sprite[] frames;
    }

    [Header("대상 장기 (비우면 씬의 Eye_JCY를 찾음)")]
    [SerializeField] private IOrgansEffects_JCY organ;

    [Header("변형 단계별 스프라이트 (0, 1, 2 ...)")]
    [SerializeField] private Stage[] stages;

    [Header("프레임 시간 (초) - 모든 단계 공통")]
    [Tooltip("pixel/timing.json 기준: 2760, 60, 100, 80 ms")]
    [SerializeField] private float[] frameDurations = { 2.76f, 0.06f, 0.1f, 0.08f };
    [SerializeField] private bool loop = true;
    [Tooltip("체크하면 일시정지(Time.timeScale = 0) 중에도 재생")]
    [SerializeField] private bool useUnscaledTime = true;

#if UNITY_EDITOR
    [Header("에디터: 스프라이트 자동 채우기")]
    [Tooltip("{0} 자리에 단계 번호가 들어간다")]
    [SerializeField] private string spritePathFormat = "Assets/JCY/02 Sprite/pixel-hud (1)/pixel/eye-{0}.png";
    [SerializeField, Min(1)] private int autoFillStageCount = 3;
#endif

    private Image image;
    private int currentStage = -1;
    private int frameIndex;
    private float frameTimer;

    public void SetOrgan(IOrgansEffects_JCY target)
    {
        organ = target;
        currentStage = -1;
    }

    private void Awake()
    {
        image = GetComponent<Image>();
        image.preserveAspect = true;

        if (organ == null)
            organ = FindFirstObjectByType<Eye_JCY>();
    }

    private void OnEnable()
    {
        currentStage = -1;
        Refresh(true);
    }

    private void Update()
    {
        Refresh(false);

        Sprite[] frames = GetFrames(currentStage);
        if (frames == null || frames.Length <= 1)
            return;

        frameTimer += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        float duration = GetFrameDuration(frameIndex);
        while (frameTimer >= duration)
        {
            frameTimer -= duration;
            if (frameIndex + 1 < frames.Length)
                frameIndex++;
            else if (loop)
                frameIndex = 0;
            else
            {
                frameTimer = 0f;
                break;
            }

            image.sprite = frames[frameIndex];
            duration = GetFrameDuration(frameIndex);
        }
    }

    // 변형 단계가 바뀌면 해당 단계의 첫 프레임부터 다시 재생
    private void Refresh(bool force)
    {
        int stage = GetStageIndex();
        if (!force && stage == currentStage)
            return;

        currentStage = stage;
        frameIndex = 0;
        frameTimer = 0f;

        Sprite[] frames = GetFrames(stage);
        if (image != null && frames != null && frames.Length > 0)
            image.sprite = frames[0];
    }

    private int GetStageIndex()
    {
        if (stages == null || stages.Length == 0)
            return -1;

        int degree = organ != null ? organ.CurrentDegree : 0;
        return Mathf.Clamp(degree, 0, stages.Length - 1);
    }

    private Sprite[] GetFrames(int stage)
    {
        if (stages == null || stage < 0 || stage >= stages.Length || stages[stage] == null)
            return null;
        return stages[stage].frames;
    }

    private float GetFrameDuration(int index)
    {
        if (frameDurations == null || frameDurations.Length == 0)
            return 0.1f;
        float duration = frameDurations[Mathf.Min(index, frameDurations.Length - 1)];
        return Mathf.Max(0.01f, duration);
    }

#if UNITY_EDITOR
    // 컴포넌트를 처음 붙이거나 Reset 하면 eye-0, eye-1, eye-2 스프라이트를 자동으로 채운다
    private void Reset() => AutoFillSprites();

    /// <summary>OrganHudPanel_JCY 가 HUD 만들 때 사용: 단계 하나짜리 프레임 애니메이션으로 설정</summary>
    public void SetFramesEditor(Sprite[] frames, float[] durations)
    {
        UnityEditor.Undo.RecordObject(this, "Set Organ HUD Frames");
        stages = new[] { new Stage { frames = frames } };
        if (durations != null && durations.Length > 0)
            frameDurations = durations;
        UnityEditor.EditorUtility.SetDirty(this);

        Image img = GetComponent<Image>();
        if (img != null && frames != null && frames.Length > 0)
        {
            UnityEditor.Undo.RecordObject(img, "Set Organ HUD Sprite");
            img.sprite = frames[0];
            img.preserveAspect = true;
            UnityEditor.EditorUtility.SetDirty(img);
        }
    }

    [ContextMenu("스프라이트 자동 채우기")]
    public void AutoFillSprites()
    {
        Stage[] result = new Stage[autoFillStageCount];
        for (int i = 0; i < autoFillStageCount; i++)
        {
            string path = string.Format(spritePathFormat, i);
            Sprite[] sprites = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<Sprite>()
                .OrderBy(s => s.rect.x) // 왼쪽 → 오른쪽 순서
                .ToArray();

            if (sprites.Length == 0)
                Debug.LogWarning($"[OrganHudIcon_JCY] 스프라이트를 찾지 못했습니다: {path}", this);

            result[i] = new Stage { frames = sprites };
        }

        UnityEditor.Undo.RecordObject(this, "Auto Fill Organ HUD Sprites");
        stages = result;
        UnityEditor.EditorUtility.SetDirty(this);

        Image img = GetComponent<Image>();
        if (img != null && result.Length > 0 && result[0].frames.Length > 0)
        {
            UnityEditor.Undo.RecordObject(img, "Set Organ HUD Sprite");
            img.sprite = result[0].frames[0];
            img.preserveAspect = true;
            UnityEditor.EditorUtility.SetDirty(img);
        }
    }
#endif
}

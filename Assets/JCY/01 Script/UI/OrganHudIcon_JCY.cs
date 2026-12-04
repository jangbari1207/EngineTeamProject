using System;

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
        [Tooltip("프레임별 시간 (초). 비우면 아래 공통 프레임 시간을 쓴다")]
        public float[] durations;
    }

    [Header("대상 장기 (비우면 씬의 Eye_JCY를 찾음)")]
    [SerializeField] private IOrgansEffects_JCY organ;

    [Header("변형 단계별 스프라이트 (0, 1, 2 ...)")]
    [SerializeField] private Stage[] stages;

    [Header("프레임 시간 (초) - 단계에 시간이 없을 때 공통으로 사용")]
    [SerializeField] private float[] frameDurations = { 2.76f, 0.06f, 0.1f, 0.08f };
    [SerializeField] private bool loop = true;
    [Tooltip("체크하면 일시정지(Time.timeScale = 0) 중에도 재생")]
    [SerializeField] private bool useUnscaledTime = true;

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
        float[] durations = null;
        if (stages != null && currentStage >= 0 && currentStage < stages.Length && stages[currentStage] != null)
            durations = stages[currentStage].durations;
        if (durations == null || durations.Length == 0)
            durations = frameDurations;

        if (durations == null || durations.Length == 0)
            return 0.1f;
        float duration = durations[Mathf.Min(index, durations.Length - 1)];
        return Mathf.Max(0.01f, duration);
    }

#if UNITY_EDITOR
    /// <summary>OrganHudPanel_JCY 가 HUD 만들 때 사용: 변형 단계별 프레임 애니메이션으로 설정 (aseprite 태그 1개 = 단계 1개)</summary>
    public void SetStagesEditor(Stage[] newStages)
    {
        UnityEditor.Undo.RecordObject(this, "Set Organ HUD Frames");
        stages = newStages;
        UnityEditor.EditorUtility.SetDirty(this);

        Image img = GetComponent<Image>();
        Sprite first = newStages != null && newStages.Length > 0 && newStages[0] != null &&
                       newStages[0].frames != null && newStages[0].frames.Length > 0
            ? newStages[0].frames[0]
            : null;
        if (img != null && first != null)
        {
            UnityEditor.Undo.RecordObject(img, "Set Organ HUD Sprite");
            img.sprite = first;
            img.preserveAspect = true;
            UnityEditor.EditorUtility.SetDirty(img);
        }
    }
#endif
}

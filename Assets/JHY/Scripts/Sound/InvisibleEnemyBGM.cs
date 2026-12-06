using UnityEngine;

[RequireComponent(typeof(InvisibleEnemy))]
public class InvisibleEnemyBGM : MonoBehaviour
{
    [Header("BGM")]
    public SoundSO bgm;
    [Tooltip("마지막 감지 후 이 시간이 지나면 원래 BGM으로 복귀 (다시 감지되면 연장)")]
    public float keepTime = 10f;
    public float fadeIn = 0.5f;
    public float fadeOut = 2f;

    public static bool IsPlaying { get; private set; }
    public static SoundSO BgmBefore { get; private set; }  
    private static float s_until;
    private static float s_fadeOut;
    private static int s_count;

    private InvisibleEnemy _enemy;

    private void Awake()
    {
        _enemy = GetComponent<InvisibleEnemy>();
        s_count++;
    }

    private void OnDestroy()
    {
        if (--s_count <= 0) ResetState();
    }

    private static void InitOnPlay()
    {
        s_count = 0;
        ResetState();
    }

    private static void ResetState()
    {
        IsPlaying = false;
        BgmBefore = null;
        s_until = 0f;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<EyeWaveSensorEvents>() == null) return;
        if (_enemy.stateMachine.CurrentState is InactiveState) return;   
        OnDetected();
    }

    private void OnDetected()
    {
        SoundManager sm = SoundManager.Instance;
        if (sm == null || bgm == null) return;
        if (IsChaseBGMPlaying()) return; 

        s_until = Time.time + keepTime;
        s_fadeOut = fadeOut;

        if (IsPlaying) return;  
        IsPlaying = true;
        BgmBefore = sm.CurrentBGM;
        sm.PlayBGM(bgm, fadeIn);
    }

    private void Update()
    {
        if (!IsPlaying || Time.time < s_until) return;
        StopAndRestore(s_fadeOut);
    }

    private static void StopAndRestore(float fade)
    {
        IsPlaying = false;
        SoundManager sm = SoundManager.Instance;
        if (sm != null)
        {
            if (BgmBefore != null) sm.PlayBGM(BgmBefore, fade);
            else sm.StopBGM(fade);
        }
        BgmBefore = null;
    }

    public static SoundSO HandOver()
    {
        if (!IsPlaying) return null;
        SoundSO before = BgmBefore;
        IsPlaying = false;
        BgmBefore = null;
        return before;
    }

    private static bool IsChaseBGMPlaying()
    {
        EnemyChaseSound chase = FindFirstObjectByType<EnemyChaseSound>();
        return chase != null && chase.director != null && chase.director.IsChasing;
    }
}

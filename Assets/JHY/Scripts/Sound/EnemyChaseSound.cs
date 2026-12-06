using UnityEngine;

public class EnemyChaseSound : MonoBehaviour
{
    public EnemyDirector director;

    [Header("BGM")]
    public SoundSO chaseBGM;
    public float chaseFadeIn = 0.3f;
    public float chaseFadeOut = 2f;

    [Header("효과음 (선택)")]
    public SoundSO appearSFX;       // 적이 나타날 때
    public SoundSO chaseEndSFX;     // 따돌렸을 때 (안도의 한숨 등)
    public SoundSO chaseLoop;       // 추적 중 반복 (심장박동 등)

    private const string LoopKey = "ChaseLoop";

    private bool _wasChasing;
    private bool _wasVisible;
    private bool _caught;
    private SoundSO _bgmBeforeChase;

    private void Awake()
    {
        if (director == null) director = GetComponent<EnemyDirector>();
    }

    private void OnEnable()
    {
        EnemyDirector.PlayerCaught += OnCaught;
    }

    private void OnDisable()
    {
        EnemyDirector.PlayerCaught -= OnCaught;
    }

    private void Update()
    {
        if (_caught || director == null || SoundManager.Instance == null) return;

        bool chasing = director.IsChasing;
        if (chasing && !_wasChasing) OnChaseStart();
        else if (!chasing && _wasChasing) OnChaseEnd();
        _wasChasing = chasing;

        bool visible = director.enemy != null && director.enemy.IsVisibleNow;
        if (visible && !_wasVisible && appearSFX != null)
            SoundManager.Instance.PlaySFX(appearSFX, director.enemy.transform.position);
        _wasVisible = visible;
    }

    private void OnChaseStart()
    {
        SoundManager sm = SoundManager.Instance;
        if (InvisibleEnemyBGM.IsPlaying) _bgmBeforeChase = InvisibleEnemyBGM.HandOver();
        else if (sm.CurrentBGM != chaseBGM) _bgmBeforeChase = sm.CurrentBGM;
        if (chaseBGM != null) sm.PlayBGM(chaseBGM, chaseFadeIn);
        if (chaseLoop != null) sm.PlayLoop(LoopKey, chaseLoop, 0.5f);
    }

    private void OnChaseEnd()
    {
        SoundManager sm = SoundManager.Instance;
        if (chaseBGM != null)
        {
            if (_bgmBeforeChase != null) sm.PlayBGM(_bgmBeforeChase, chaseFadeOut);
            else sm.StopBGM(chaseFadeOut);
        }
        sm.StopLoop(LoopKey, 1f);
        if (chaseEndSFX != null) sm.PlaySFX(chaseEndSFX);
    }

    private void OnCaught()
    {
        _caught = true;   
        if (SoundManager.Instance == null) return;
        SoundManager.Instance.StopBGM(0.3f);
        SoundManager.Instance.StopLoop(LoopKey, 0f);
    }
}

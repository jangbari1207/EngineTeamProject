using UnityEngine;

// EnemyDirector와 같은 오브젝트(또는 아무 곳)에 붙인다. 기존 적 코드는 수정하지 않고
// director.IsChasing / enemy.IsVisibleNow 를 지켜보다가 소리를 낸다.
// - 추적 시작: 추적 BGM으로 전환 (끝나면 원래 BGM으로 복귀)
// - 적이 실제로 나타나는 순간: 등장 효과음 (적 위치 기준)
// - 추적 중: 심장박동 같은 반복 소리 (선택)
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
        if (sm.CurrentBGM != chaseBGM) _bgmBeforeChase = sm.CurrentBGM;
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
        // 잡히면 곧바로 Death 씬으로 넘어가므로 추적 BGM을 빠르게 끊는다 (잡힘 효과음은 PlayerSoundEvents)
        _caught = true;   // 이후 Update에서 추적 시작/종료 소리를 다시 내지 않게
        if (SoundManager.Instance == null) return;
        SoundManager.Instance.StopBGM(0.3f);
        SoundManager.Instance.StopLoop(LoopKey, 0f);
    }
}

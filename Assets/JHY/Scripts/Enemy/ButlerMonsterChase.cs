using System.Collections;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Rendering.Universal;

public class ButlerMonsterChase : MonoBehaviour
{
    [Tooltip("타임라인이 움직이는 집사 그림 (씬의 Square)")]
    public SpriteRenderer butler;
    public EnemyDirector director;
    [Tooltip("이 방(창고)에 들어가야만 추격이 끝난다. 비우면 일반 적처럼 끝남")]
    public Room endRoom;
    [Tooltip("변신이 끝나고 추격을 시작하기까지 기다리는 시간 (초). 이 동안 괴물은 그 자리에 서 있고 플레이어는 움직일 수 있다")]
    public float chaseDelay = 3.5f;
    [Tooltip("기다리는 동안 재생할 괴물 Idle 프레임")]
    public Sprite[] idleFrames;
    public float idleFps = 12f;

    [Header("소리")]
    [Tooltip("변신이 끝난 뒤 기다리는 동안 나는 그르렁 소리. 기다리는 시간에 맞춰 끝부분이 페이드아웃된다")]
    public AudioClip growlSound;
    [Range(0f, 1f)] public float growlVolume = 1f;
    [Tooltip("추격하는 동안 반복 재생할 BGM. 추격이 끝나면 페이드아웃")]
    public AudioClip chaseBgm;
    [Range(0f, 1f)] public float chaseBgmVolume = 0.7f;
    public float bgmFadeTime = 1f;

    [Header("추격 중 시야 / 적 속도 (추격이 끝나면 원래대로)")]
    [Tooltip("비우면 씬에서 찾음")]
    public Eye_JCY playerEye;
    [Tooltip("변신이 끝나고 이 시간(초)이 지나면 플레이어 빛 반경이 줄어든다")]
    public float lightShrinkDelay = 2f;
    [Tooltip("빛 반경이 줄어드는 데 걸리는 시간 (초)")]
    public float lightShrinkDuration = 1f;
    [Tooltip("줄어든 뒤 추격이 끝날 때까지 플레이어 빛 반경")]
    public float chaseLightRadius = 3f;
    [Tooltip("이 추격전 동안의 적 추격 속도")]
    public float chaseSpeed = 4.3f;

    [Header("추격이 끝나면")]
    [Tooltip("추격이 끝나면 이 컷신들이 끈 저택 조명을 다시 켠다")]
    public ButlerDeathCutscene_JCY[] restoreLightsCutscenes;
    [Tooltip("추격이 끝나면 돌아갈 BGM. 비우면 저택 기본 BGM")]
    public SoundSO afterChaseBgm;
    [Tooltip("창고에 들어가 추격이 끝나면 눈 변형 발자국을 모두 지운다")]
    public bool clearFootprintsOnEnd = true;

    private Vector3 _lastFeet;
    private bool _hasFeet;
    private bool _started;
    private bool _chasing;
    private Coroutine _shrinkRoutine;
    private Collider2D _endArea;

    private void Update()
    {
        if (!_chasing || endRoom == null || director == null || !director.IsChasing) return;
        if (_endArea == null) _endArea = endRoom.GetComponent<Collider2D>();
        if (_endArea != null && director.tracker != null && _endArea.OverlapPoint(director.tracker.PPosition))
        {
            Debug.Log($"[ButlerMonsterChase] 플레이어가 끝 방({endRoom.name})에 있음 → 추격 종료", this);
            director.EndChase();
        }
    }

    private ButlerDeathCutscene_JCY _cutscene;
    private PlayableDirector _timeline;

    private void LateUpdate()
    {
        if (_started || butler == null) return;

        // 집사 그림은 컷신 타임라인이 재생되는 동안에만 보인다 (씬에서 꺼 둬도 타임라인이 시작되면 켜짐)
        if (_cutscene == null) _cutscene = GetComponent<ButlerDeathCutscene_JCY>();
        if (_timeline == null) _timeline = GetComponent<PlayableDirector>();
        bool show = _cutscene == null ||
                    (_cutscene.IsPlaying && (_timeline == null || _timeline.state == PlayState.Playing));
        if (butler.enabled != show) butler.enabled = show;

        if (butler.sprite == null) return;

        Sprite s = butler.sprite;
        Transform t = butler.transform;
        float unitPerPx = t.lossyScale.y / s.pixelsPerUnit;
        _lastFeet = new Vector3(t.position.x - (s.pivot.x - s.rect.width * 0.5f) * unitPerPx,
                                t.position.y - s.pivot.y * unitPerPx, t.position.z);
        _hasFeet = true;
    }

    public void StartChase()
    {
        if (_started) return;
        _started = true;

        Vector3 feet = _hasFeet ? _lastFeet : butler.transform.position;
        butler.gameObject.SetActive(false);

        if (playerEye == null) playerEye = FindFirstObjectByType<Eye_JCY>();
        if (playerEye != null) HoldCutsceneLight();
        if (playerEye != null) _shrinkRoutine = StartCoroutine(ShrinkLight());

        Vector3 pos = EnemyEmergeFx.EnemyPositionFromFeet(director.enemy, feet);
        StartCoroutine(ChaseAfterDelay(pos));
    }

    private IEnumerator ChaseAfterDelay(Vector3 pos)
    {
        Enemy enemy = director.enemy;
        enemy.transform.position = pos;
        enemy.SetVisible(true);

        director.enabled = false;

        SpriteRenderer visual = EnemyEmergeFx.Visual(enemy);
        Animator animator = enemy.AnimCompo;
        bool playIdle = visual != null && idleFrames != null && idleFrames.Length > 0;
        if (playIdle && animator != null) animator.enabled = false;

        AudioSource growl = growlSound != null ? MakeSource(growlSound, growlVolume, false) : null;
        const float growlFade = 0.5f;

        for (float t = 0f; t < chaseDelay; t += Time.deltaTime)
        {
            if (playIdle)
                visual.sprite = idleFrames[(int)(t * idleFps) % idleFrames.Length];
            if (growl != null)
                growl.volume = growlVolume * Mathf.Clamp01((chaseDelay - t) / growlFade);
            yield return null;
        }
        if (growl != null) Destroy(growl.gameObject);

        if (playIdle && animator != null) animator.enabled = true;
        director.enabled = true;

        float normalSpeed = enemy.chaseSpeed;
        enemy.chaseSpeed = chaseSpeed;
        director.StartChaseAt(pos, endRoom);
        _chasing = true;
        StartCoroutine(RestoreAfterChase(enemy, normalSpeed));

        if (chaseBgm != null)
            StartCoroutine(PlayChaseBgm());
    }

    private bool _lightHeld;
    private float _normalIntensity;

    private void HoldCutsceneLight()
    {
        ButlerDeathCutscene_JCY cutscene = GetComponent<ButlerDeathCutscene_JCY>();
        Light2D storyLight = playerEye.StoryLight;
        if (cutscene == null || !cutscene.HasEndLight || storyLight == null) return;

        _lightHeld = true;
        _normalIntensity = storyLight.intensity;
        playerEye.OverrideStoryLightRadius(cutscene.EndLightRadius);
        storyLight.intensity = cutscene.EndLightIntensity;
    }

    private IEnumerator ShrinkLight()
    {
        yield return new WaitForSeconds(lightShrinkDelay);

        Light2D storyLight = playerEye.StoryLight;
        if (storyLight == null) yield break;
        float from = storyLight.pointLightOuterRadius;
        for (float t = 0f; t < lightShrinkDuration; t += Time.deltaTime)
        {
            playerEye.OverrideStoryLightRadius(Mathf.Lerp(from, chaseLightRadius, t / lightShrinkDuration));
            yield return null;
        }
        playerEye.OverrideStoryLightRadius(chaseLightRadius);
    }

    private IEnumerator RestoreAfterChase(Enemy enemy, float normalSpeed)
    {
        while (director.IsChasing)
            yield return null;

        _chasing = false;

        if (_shrinkRoutine != null)
        {
            StopCoroutine(_shrinkRoutine);
            _shrinkRoutine = null;
        }

        enemy.chaseSpeed = normalSpeed;

        if (clearFootprintsOnEnd)
            foreach (EyeFootprintTrail trail in FindObjectsByType<EyeFootprintTrail>(FindObjectsSortMode.None))
                trail.Clear();
        if (playerEye != null)
        {
            playerEye.RestoreStoryLightRadius();
            if (_lightHeld && playerEye.StoryLight != null)
                playerEye.StoryLight.intensity = _normalIntensity;
            Debug.Log($"[ButlerMonsterChase] 추격 종료 → 시야 복구 (반경 {(playerEye.StoryLight != null ? playerEye.StoryLight.pointLightOuterRadius : 0f):0.##})", this);
        }

        int restored = 0;
        if (restoreLightsCutscenes != null)
        {
            foreach (ButlerDeathCutscene_JCY cutscene in restoreLightsCutscenes)
            {
                if (cutscene == null) continue;
                cutscene.RestoreSceneLights();
                restored++;
            }
        }
        Debug.Log($"[ButlerMonsterChase] 추격 종료 → 저택 조명 복구 (컷신 {restored}개)", this);
    }

    private IEnumerator PlayChaseBgm()
    {
        SoundManager manager = SoundManager.Instance;
        if (manager == null) yield break;

        SoundSO previousBgm = afterChaseBgm != null ? afterChaseBgm : DefaultBgm_JCY.GetFallback(manager);
        manager.PlayBGM(chaseBgm, bgmFadeTime, chaseBgmVolume);

        while (director.IsChasing)
            yield return null;

        if (previousBgm != null)
            manager.PlayBGM(previousBgm, bgmFadeTime * 2f);  
        else
            manager.StopBGM(bgmFadeTime);
    }

    private AudioSource MakeSource(AudioClip clip, float volume, bool loop)
    {
        AudioSource src = new GameObject(clip.name).AddComponent<AudioSource>();
        src.clip = clip;
        src.volume = volume;
        src.loop = loop;
        src.spatialBlend = 0f;
        src.Play();
        return src;
    }
}

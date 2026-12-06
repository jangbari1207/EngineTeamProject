using System.Collections;
using UnityEngine;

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
    [Tooltip("컷신이 끝난 뒤부터 추격이 끝날 때까지 플레이어 빛 반경")]
    public float chaseLightRadius = 3f;
    [Tooltip("이 추격전 동안의 적 추격 속도")]
    public float chaseSpeed = 4.3f;

    private Vector3 _lastFeet;
    private bool _hasFeet;
    private bool _started;

    private void LateUpdate()
    {
        if (_started || butler == null || butler.sprite == null) return;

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
        if (playerEye != null) playerEye.OverrideStoryLightRadius(chaseLightRadius);

        Vector3 pos = EnemyEmergeFx.EnemyPositionFromFeet(director.enemy, feet);
        StartCoroutine(ChaseAfterDelay(pos));
    }

    private IEnumerator ChaseAfterDelay(Vector3 pos)
    {
        Enemy enemy = director.enemy;
        enemy.transform.position = pos;
        enemy.SetVisible(true);

        // 기다리는 동안 다른 등장(확률 등장)이 끼어들지 않게 잠시 끈다
        director.enabled = false;

        // 기다리는 동안 Idle 재생 (적 Animator 에는 Idle 상태가 없어서 직접 프레임을 돌린다)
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
        StartCoroutine(RestoreAfterChase(enemy, normalSpeed));

        if (chaseBgm != null)
            StartCoroutine(PlayChaseBgm());
    }

    private IEnumerator RestoreAfterChase(Enemy enemy, float normalSpeed)
    {
        while (director.IsChasing)
            yield return null;

        enemy.chaseSpeed = normalSpeed;
        if (playerEye != null) playerEye.RestoreStoryLightRadius();
    }

    private IEnumerator PlayChaseBgm()
    {
        // 기존 BGM(저택 환경음 등)은 끄고, 추격이 끝나면 되돌린다
        SoundManager manager = SoundManager.Instance;
        SoundSO previousBgm = manager != null ? manager.CurrentBGM : null;
        if (manager != null) manager.StopBGM(bgmFadeTime);

        AudioSource bgm = MakeSource(chaseBgm, 0f, true);
        for (float t = 0f; t < bgmFadeTime; t += Time.deltaTime)
        {
            bgm.volume = chaseBgmVolume * t / bgmFadeTime;
            yield return null;
        }
        bgm.volume = chaseBgmVolume;

        while (director.IsChasing)
            yield return null;

        for (float t = 0f; t < bgmFadeTime; t += Time.deltaTime)
        {
            bgm.volume = chaseBgmVolume * (1f - t / bgmFadeTime);
            yield return null;
        }
        Destroy(bgm.gameObject);

        if (manager != null)
        {
            if (previousBgm == null) previousBgm = DefaultBgm_JCY.GetFallback(manager);
            if (previousBgm != null) manager.PlayBGM(previousBgm, bgmFadeTime);
        }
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

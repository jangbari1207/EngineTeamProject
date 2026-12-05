using UnityEngine;
using UnityEngine.SceneManagement;

// 플레이어가 있는 씬(1·2·3층 등)이 열리면 기본 BGM(저택 빈 공간 소리)을 상시 깔아 둔다.
// - 플레이어가 없는 씬(Intro, Death)은 건드리지 않는다
// - 씬에 SceneBGM이 있으면 그 설정을 따른다 (기본 BGM을 틀지 않음)
// - 정원 BgmZone_JCY, 추적 BGM 등이 잠깐 바꿨다가 끝나면 다시 이 소리로 돌아온다
// 씬이나 프리팹에 따로 붙일 필요 없이 자동으로 동작한다.
public static class DefaultBgm_JCY
{
    public const SoundId Sound = SoundId.MansionAmbience;
    private const float Fade = 2f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        PlayIfGameplayScene();   // 처음 열린 씬은 sceneLoaded보다 늦게 등록되므로 직접 한 번
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
            PlayIfGameplayScene();
    }

    private static void PlayIfGameplayScene()
    {
        if (Object.FindFirstObjectByType<PlayerMovement>() == null)
            return;   // 플레이어가 없는 씬 (인트로, 사망 화면 등)
        if (Object.FindFirstObjectByType<SceneBGM>() != null)
            return;   // 씬에서 직접 BGM을 정해 둠

        Play(Fade);
    }

    // 기본 BGM으로 돌린다. 이미 나오고 있으면 아무 것도 안 함.
    public static void Play(float fade = Fade)
    {
        SoundManager manager = SoundManager.Instance;
        if (manager == null)
            return;

        SoundSO sound = manager.GetSound(Sound);
        if (sound == null)
        {
            Debug.LogWarning($"[DefaultBgm] SoundLibrary에 {Sound}이(가) 없습니다.");
            return;
        }

        manager.PlayBGM(sound, fade);
    }

    // 다른 BGM이 끝나고 돌아갈 곳이 없을 때 쓸 기본 소리 (플레이어가 없는 씬이면 null)
    public static SoundSO GetFallback(SoundManager manager)
    {
        if (manager == null || Object.FindFirstObjectByType<PlayerMovement>() == null)
            return null;
        return manager.GetSound(Sound);
    }
}

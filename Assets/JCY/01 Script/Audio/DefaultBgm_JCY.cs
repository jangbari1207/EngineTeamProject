using UnityEngine;
using UnityEngine.SceneManagement;

public static class DefaultBgm_JCY
{
    public const SoundId Sound = SoundId.MansionAmbience;
    private const float Fade = 2f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        PlayIfGameplayScene();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
            PlayIfGameplayScene();
    }

    private static void PlayIfGameplayScene()
    {
        if (Object.FindFirstObjectByType<PlayerMovement>() == null)
            return;
        if (Object.FindFirstObjectByType<SceneBGM>() != null)
            return;

        Play(Fade);
    }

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

    public static SoundSO GetFallback(SoundManager manager)
    {
        if (manager == null || Object.FindFirstObjectByType<PlayerMovement>() == null)
            return null;
        return manager.GetSound(Sound);
    }
}

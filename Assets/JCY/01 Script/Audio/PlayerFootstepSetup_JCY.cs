using UnityEngine;
using UnityEngine.SceneManagement;

public static class PlayerFootstepSetup_JCY
{
    private const string LibraryResourcePath = "SoundLibrary";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        SetupAll();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SetupAll();
    }

    private static void SetupAll()
    {
        PlayerMovement[] players = Object.FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None);
        if (players.Length == 0)
            return;

        SoundSO footstep = LoadFootstep();
        if (footstep == null)
        {
            Debug.LogWarning("[PlayerFootstep] SoundLibrary에 FootstepPlayer가 없습니다.");
            return;
        }

        foreach (PlayerMovement player in players)
        {
            if (player.GetComponent<Rigidbody2D>() == null)
                continue;

            FootstepSound step = player.GetComponent<FootstepSound>();
            if (step == null)
                step = player.gameObject.AddComponent<FootstepSound>();

            if (step.footstepSFX == null)
                step.footstepSFX = footstep;
        }
    }

    private static SoundSO LoadFootstep()
    {
        if (SoundManager.Instance != null)
        {
            SoundSO sound = SoundManager.Instance.GetSound(SoundId.FootstepPlayer);
            if (sound != null)
                return sound;
        }

        SoundLibrarySO library = Resources.Load<SoundLibrarySO>(LibraryResourcePath);
        return library != null ? library.Get(SoundId.FootstepPlayer) : null;
    }
}

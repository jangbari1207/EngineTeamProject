using UnityEngine;
using UnityEngine.SceneManagement;

// 씬이 열릴 때마다 플레이어(PlayerMovement)에 발소리(FootstepSound)를 자동으로 붙인다.
// 씬이나 프리팹을 고치지 않아도 모든 층에서 플레이어 발소리가 나게 하려는 용도.
// - 이미 FootstepSound가 붙어 있으면 새로 붙이지 않는다 (직접 붙인 설정을 그대로 씀)
// - 붙어 있는데 발소리가 비어 있으면 SoundLibrary의 FootstepPlayer를 채워 준다
public static class PlayerFootstepSetup_JCY
{
    private const string LibraryResourcePath = "SoundLibrary";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        SetupAll();   // 처음 열린 씬은 sceneLoaded보다 늦게 등록되므로 직접 한 번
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
                continue;   // FootstepSound는 Rigidbody2D가 필요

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

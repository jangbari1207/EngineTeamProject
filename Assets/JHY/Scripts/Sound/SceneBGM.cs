using UnityEngine;

// 씬마다 하나 두면, 씬이 시작될 때 해당 BGM으로 바꿔준다.
// Bgm(SoundSO) 또는 Clip(AudioClip) 중 하나만 넣으면 된다. 둘 다 비우면 BGM을 끈다 (Death 씬 등).
public class SceneBGM : MonoBehaviour
{
    public SoundSO bgm;
    [Tooltip("SoundSO 없이 음원만 바로 넣을 때")]
    public AudioClip clip;
    [Range(0f, 1f)] public float clipVolume = 1f;
    public float fade = 1f;

    private void Start()
    {
        if (SoundManager.Instance == null) return;

        if (bgm != null) SoundManager.Instance.PlayBGM(bgm, fade);
        else if (clip != null) SoundManager.Instance.PlayBGM(clip, fade, clipVolume);
        else SoundManager.Instance.StopBGM(fade);
    }
}

using UnityEngine;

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

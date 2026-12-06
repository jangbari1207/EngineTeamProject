using UnityEngine;

public class SoundPlayer : MonoBehaviour
{
    public SoundSO sound;
    [Tooltip("SoundSO 없이 음원만 바로 넣을 때")]
    public AudioClip clip;
    [Range(0f, 1f)] public float clipVolume = 1f;

    [Tooltip("켜면 이 오브젝트 위치 기준으로 거리 감쇠/패닝 적용")]
    public bool positional = false;
    public bool playOnEnable = false;

    private void OnEnable()
    {
        if (playOnEnable) Play();
    }

    public void Play()
    {
        if (sound != null) PlayOther(sound);
        else PlayClip(clip);
    }

    public void PlayOther(SoundSO target)
    {
        if (target == null || SoundManager.Instance == null) return;

        if (positional) SoundManager.Instance.PlaySFX(target, transform.position);
        else SoundManager.Instance.PlaySFX(target);
    }

    public void PlayClip(AudioClip target)
    {
        if (target == null || SoundManager.Instance == null) return;

        if (positional) SoundManager.Instance.PlaySFX(target, transform.position, clipVolume);
        else SoundManager.Instance.PlaySFX(target, clipVolume);
    }
}

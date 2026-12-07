using UnityEngine;

public class PlaySoundOnStart : MonoBehaviour
{
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 1f;
    [Tooltip("시작 후 재생까지 기다리는 시간 (초)")]
    public float delay = 0f;

    private void Start()
    {
        if (clip == null) return;
        if (delay > 0f) Invoke(nameof(Play), delay);
        else Play();
    }

    private void Play()
    {
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(clip, volume);
            return;
        }

        AudioSource src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        src.PlayOneShot(clip, volume);
    }
}

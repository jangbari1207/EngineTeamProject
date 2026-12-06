using UnityEngine;

// 씬(또는 오브젝트)이 시작될 때 소리를 한 번 재생한다.
// Death 씬에 두어 '죽었을 때' 비명이 나오게 쓰고 있다. 다른 곳에도 붙여 쓸 수 있다.
// SoundManager 가 있으면 설정 메뉴의 효과음 볼륨을 따르고, 없으면 직접 재생한다.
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
        src.spatialBlend = 0f;   // 화면 어디서든 같은 크기 (2D)
        src.PlayOneShot(clip, volume);
    }
}

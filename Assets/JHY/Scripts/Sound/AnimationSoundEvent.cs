using UnityEngine;

public class AnimationSoundEvent : MonoBehaviour
{
    [Tooltip("PlayHeartbeat / PlaySoundVolume 이 재생할 기본 소리")]
    public AudioClip heartbeat;
    [Tooltip("PlayBGM() 이 재생할 배경음악")]
    public AudioClip bgm;
    [Range(0f, 1f)] public float bgmVolume = 1f;
    [Tooltip("배경음악이 켜지고 꺼질 때 서서히 바뀌는 시간 (초)")]
    public float bgmFade = 1.5f;
    [Tooltip("PlaySoundIndex(번호) 로 고를 소리들")]
    public AudioClip[] sounds;
    [Range(0f, 1f)] public float volume = 1f;
    [Tooltip("기본 재생 배속 (1 = 원래 속도, 1.5 = 1.5배 빠르게)")]
    [Range(0.5f, 3f)] public float speed = 1f;

    private AudioSource _source;

    private void Awake()
    {
        _source = gameObject.AddComponent<AudioSource>();
        _source.playOnAwake = false;
        _source.spatialBlend = 0f;
        _source.ignoreListenerPause = true;
    }

    public void PlayHeartbeat()
    {
        Play(heartbeat, 1f);
    }

    public void PlaySound(AudioClip clip)
    {
        Play(clip, 1f);
    }

    public void PlaySoundIndex(int index)
    {
        if (sounds == null || index < 0 || index >= sounds.Length)
        {
            Debug.LogWarning($"[AnimationSoundEvent] sounds[{index}] 가 없습니다.", this);
            return;
        }
        Play(sounds[index], 1f);
    }

    public void PlaySoundVolume(float scale)
    {
        Play(heartbeat, Mathf.Clamp01(scale));
    }

    public void PlayClip(AnimationEvent e)
    {
        AudioClip clip = e.objectReferenceParameter as AudioClip;
        if (clip == null)
        {
            Debug.LogWarning("[AnimationSoundEvent] PlayClip: 이벤트의 Object 칸에 AudioClip 을 넣어 주세요.", this);
            return;
        }
        float scale = e.floatParameter > 0f ? Mathf.Clamp01(e.floatParameter) : 1f;
        float playSpeed = e.intParameter > 0 ? e.intParameter / 100f : -1f;
        Play(clip, scale, playSpeed);
    }

    public void PlayBGM()
    {
        if (bgm == null) return;
        if (SoundManager.Instance != null)
            SoundManager.Instance.PlayBGM(bgm, bgmFade, bgmVolume);
    }

    public void StopBGM()
    {
        if (SoundManager.Instance != null)
            SoundManager.Instance.StopBGM(bgmFade);
    }

    public void PlayHeartbeatSpeed(float playSpeed)
    {
        Play(heartbeat, 1f, playSpeed);
    }

    private void Play(AudioClip clip, float scale, float playSpeed = -1f)
    {
        if (clip == null || _source == null) return;
        _source.pitch = playSpeed > 0f ? playSpeed : speed;
        float v = volume * scale;
        if (SoundManager.Instance != null) v *= SoundManager.Instance.MasterVolume * SoundManager.Instance.SFXVolume;
        _source.PlayOneShot(clip, v);
    }
}

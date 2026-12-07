using UnityEngine;

// 애니메이션 이벤트에서 소리를 재생하는 스크립트.
// 사용법:
//  1) Animator 가 붙은 오브젝트에 이 컴포넌트를 붙인다 (애니메이션 이벤트는 같은 오브젝트의 함수만 부를 수 있음)
//  2) Animation 창에서 소리가 날 프레임에 이벤트를 추가하고 함수를 고른다
//     - PlayHeartbeat()        : 아래 heartbeat 칸에 넣은 심장 소리
//     - PlaySound(AudioClip)   : 이벤트의 Object 칸에 넣은 소리
//     - PlaySoundIndex(int)    : sounds 목록의 Int 번째 소리 (0부터)
//     - PlaySoundVolume(float) : heartbeat 를 Float 크기(0~1)로 재생 (점점 커지는 심장 소리 등)
//     - PlayHeartbeatSpeed(float): heartbeat 를 Float 배속으로 재생 (1 = 원래, 1.5 = 1.5배 빠르게)
//     - PlayBGM()              : 아래 bgm 칸의 음악을 배경음악으로 재생 (반복, 씬이 바뀌어도 이어짐)
//     - StopBGM()              : 지금 나오는 배경음악을 서서히 끔
// 배속은 소리 높낮이(pitch)로 바꾸기 때문에, 빠르게 할수록 소리도 조금 높아진다.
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
        _source.spatialBlend = 0f;              // 화면 어디서든 같은 크기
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
        _source.pitch = playSpeed > 0f ? playSpeed : speed;   // pitch = 재생 속도
        float v = volume * scale;
        if (SoundManager.Instance != null) v *= SoundManager.Instance.MasterVolume * SoundManager.Instance.SFXVolume;
        _source.PlayOneShot(clip, v);
    }
}

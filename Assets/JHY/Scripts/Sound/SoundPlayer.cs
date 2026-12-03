using UnityEngine;

// 코드 없이 Inspector에서 소리를 붙일 때 쓰는 컴포넌트.
// - Sound(SoundSO) 또는 Clip(AudioClip) 중 하나만 넣으면 된다. 둘 다 있으면 Sound 우선.
// - playOnEnable 체크: 오브젝트가 켜질 때 재생
// - Button의 OnClick, Animation Event, UnityEvent 등에서 Play() 호출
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

    // Animation Event / UnityEvent에서 다른 SoundSO를 넘겨 재생할 때
    public void PlayOther(SoundSO target)
    {
        if (target == null || SoundManager.Instance == null) return;

        if (positional) SoundManager.Instance.PlaySFX(target, transform.position);
        else SoundManager.Instance.PlaySFX(target);
    }

    // Animation Event / UnityEvent에서 AudioClip을 넘겨 재생할 때
    public void PlayClip(AudioClip target)
    {
        if (target == null || SoundManager.Instance == null) return;

        if (positional) SoundManager.Instance.PlaySFX(target, transform.position, clipVolume);
        else SoundManager.Instance.PlaySFX(target, clipVolume);
    }
}

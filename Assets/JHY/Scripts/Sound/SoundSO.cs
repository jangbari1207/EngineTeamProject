using UnityEngine;

public enum SoundType
{
    BGM,
    SFX
}

// 소리 하나의 설정 데이터. Project 창 우클릭 > Create > Sound > SoundSO 로 만든다.
[CreateAssetMenu(fileName = "NewSound", menuName = "Sound/SoundSO")]
public class SoundSO : ScriptableObject
{
    [Header("기본")]
    public SoundType type = SoundType.SFX;
    [Tooltip("여러 개 넣으면 재생할 때마다 랜덤으로 하나 고른다 (발소리 등)")]
    public AudioClip[] clips;

    [Range(0f, 1f)] public float volume = 1f;
    [Range(0.1f, 3f)] public float pitch = 1f;
    [Tooltip("pitch에 ±이 값만큼 랜덤을 준다. 반복되는 효과음을 덜 어색하게 해준다")]
    [Range(0f, 0.5f)] public float pitchRandom = 0f;
    [Tooltip("BGM은 보통 체크. SFX는 PlayLoop로 재생할 때만 의미 있음")]
    public bool loop = false;

    [Header("SFX 전용")]
    [Tooltip("같은 소리가 이 시간(초) 안에 또 재생되면 무시한다. 0이면 제한 없음")]
    public float cooldown = 0f;

    [Header("위치 사운드 (PlaySFX에 위치를 넘겼을 때)")]
    [Tooltip("이 거리 안에서는 최대 볼륨")]
    public float minDistance = 2f;
    [Tooltip("이 거리 밖에서는 들리지 않는다")]
    public float maxDistance = 12f;

    public AudioClip GetClip()
    {
        if (clips == null || clips.Length == 0) return null;
        if (clips.Length == 1) return clips[0];
        return clips[Random.Range(0, clips.Length)];
    }

    public float GetPitch()
    {
        if (pitchRandom <= 0f) return pitch;
        return pitch + Random.Range(-pitchRandom, pitchRandom);
    }
}

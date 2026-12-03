using UnityEngine;

// 이미 AudioSource를 직접 쓰고 있는 오브젝트(FrenzyEnemy, InvisibleEnemy의 발소리/비명 등)에 붙인다.
// 처음 설정된 볼륨을 기준으로 SoundManager의 Master × 채널 볼륨을 곱해준다.
// 같은 오브젝트의 AudioSource 전부에 적용된다 (자식 포함 여부 선택).
public class SoundVolumeLink : MonoBehaviour
{
    public SoundType channel = SoundType.SFX;
    public bool includeChildren = true;

    private AudioSource[] _sources;
    private float[] _baseVolumes;

    private void Awake()
    {
        _sources = includeChildren ? GetComponentsInChildren<AudioSource>(true) : GetComponents<AudioSource>();
        _baseVolumes = new float[_sources.Length];
        for (int i = 0; i < _sources.Length; i++) _baseVolumes[i] = _sources[i].volume;
    }

    private void OnEnable()
    {
        SoundManager.VolumeChanged += Apply;
        Apply();
    }

    private void OnDisable()
    {
        SoundManager.VolumeChanged -= Apply;
    }

    private void Apply()
    {
        SoundManager sm = SoundManager.Instance;
        if (sm == null || _sources == null) return;

        float scale = sm.MasterVolume * sm.GetChannelVolume(channel);
        for (int i = 0; i < _sources.Length; i++)
        {
            if (_sources[i] != null) _sources[i].volume = _baseVolumes[i] * scale;
        }
    }
}

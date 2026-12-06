using UnityEngine;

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

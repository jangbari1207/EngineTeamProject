using UnityEngine;
using UnityEngine.UI;

// 설정 UI의 Slider에 붙이면 해당 채널 볼륨을 조절/저장한다. (Slider 범위 0~1)
[RequireComponent(typeof(Slider))]
public class SoundVolumeSlider : MonoBehaviour
{
    public SoundChannel channel = SoundChannel.Master;

    private Slider _slider;

    private void Awake()
    {
        _slider = GetComponent<Slider>();
        _slider.minValue = 0f;
        _slider.maxValue = 1f;
    }

    private void OnEnable()
    {
        if (SoundManager.Instance != null)
            _slider.SetValueWithoutNotify(SoundManager.Instance.GetVolume(channel));
        _slider.onValueChanged.AddListener(OnChanged);
    }

    private void OnDisable()
    {
        _slider.onValueChanged.RemoveListener(OnChanged);
    }

    private void OnChanged(float value)
    {
        if (SoundManager.Instance != null) SoundManager.Instance.SetVolume(channel, value);
    }
}

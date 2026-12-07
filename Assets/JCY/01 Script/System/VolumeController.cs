using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class VolumeController : MonoBehaviour
{
    [Header("[ 오디오 믹서 연결 ]")]
    [SerializeField] private AudioMixer audioMixer;

    [Header("[ UI 슬라이더 연결 ]")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider bgmSlider;
    [SerializeField] private Slider sfxSlider;

    private void Start()
    {
        float defaultVolume = 0.3f;
        float defaultBGM = 0.3f;          

        float masterVol = PlayerPrefs.GetFloat("MasterVolume", defaultVolume);
        float bgmVol = PlayerPrefs.GetFloat("BGMVolume", defaultBGM);
        float sfxVol = PlayerPrefs.GetFloat("SFXVolume", defaultVolume);

        if (masterSlider != null) masterSlider.value = masterVol;
        if (bgmSlider != null) bgmSlider.value = bgmVol;
        if (sfxSlider != null) sfxSlider.value = sfxVol;

        SetMasterVolume(masterVol);
        SetBGMVolume(bgmVol);
        SetSFXVolume(sfxVol);
    }

    public void SetMasterVolume(float volume)
    {
        if (volume <= 0) volume = 0.0001f;

        audioMixer.SetFloat("MasterVol", Mathf.Log10(volume) * 20);

        PlayerPrefs.SetFloat("MasterVolume", volume);
    }

    public void SetBGMVolume(float volume)
    {
        if (volume <= 0) volume = 0.0001f;

        audioMixer.SetFloat("BGMVol", Mathf.Log10(volume) * 20);
        PlayerPrefs.SetFloat("BGMVolume", volume);
    }

    public void SetSFXVolume(float volume)
    {
        if (volume <= 0) volume = 0.0001f;

        audioMixer.SetFloat("SoundVol", Mathf.Log10(volume) * 20);
        PlayerPrefs.SetFloat("SFXVolume", volume);
    }
}
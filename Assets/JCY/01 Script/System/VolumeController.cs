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
        // 첫 실행 시 기본 볼륨 설정 (20%인 0.2f)
        float defaultVolume = 0.3f;
        float defaultBGM = 0.3f;          

        // 기기에 저장된 볼륨 값 불러오기 (저장된 게 없으면 0.2f)
        float masterVol = PlayerPrefs.GetFloat("MasterVolume", defaultVolume);
        float bgmVol = PlayerPrefs.GetFloat("BGMVolume", defaultBGM);
        float sfxVol = PlayerPrefs.GetFloat("SFXVolume", defaultVolume);

        // 1. UI 슬라이더 바 위치 초기화
        if (masterSlider != null) masterSlider.value = masterVol;
        if (bgmSlider != null) bgmSlider.value = bgmVol;
        if (sfxSlider != null) sfxSlider.value = sfxVol;

        // 2. 게임 시작 시 실제 오디오 믹서 볼륨 적용
        SetMasterVolume(masterVol);
        SetBGMVolume(bgmVol);
        SetSFXVolume(sfxVol);
    }

    public void SetMasterVolume(float volume)
    {
        if (volume <= 0) volume = 0.0001f; // 로그 에러 방지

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
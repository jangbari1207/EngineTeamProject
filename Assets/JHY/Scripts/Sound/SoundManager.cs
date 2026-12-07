using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum SoundChannel
{
    Master,
    BGM,
    SFX
}

public class SoundManager : MonoSingleton<SoundManager>
{
    [Header("사운드 목록 (비우면 Resources/SoundLibrary를 불러온다)")]
    [SerializeField] private SoundLibrarySO library;
    private const string LibraryResourcePath = "SoundLibrary";

    [Header("볼륨 기본값 (저장된 값이 없을 때)")]
    [Range(0f, 1f)] [SerializeField] private float masterVolume = 1f;
    [Range(0f, 1f)] [SerializeField] private float bgmVolume = 0.7f;
    [Range(0f, 1f)] [SerializeField] private float sfxVolume = 1f;

    [Header("설정")]
    [SerializeField] private int sfxPoolSize = 16;
    [SerializeField] private float defaultBgmFade = 1f;
    [Tooltip("위치 사운드의 좌우 패닝 세기 (0이면 패닝 없음)")]
    [Range(0f, 1f)] [SerializeField] private float panStrength = 0.6f;
    [Tooltip("이 씬들이 열리면 이전 씬에서 나오던 BGM을 서서히 끈다 (타이틀·사망 화면에 게임 BGM이 남지 않게)")]
    [SerializeField] private string[] stopBgmScenes = { "Intro", "Death" };
    [Tooltip("위 씬들에서 BGM이 줄어드는 시간 (초)")]
    [SerializeField] private float stopBgmSceneFade = 1f;

    private const string KeyMaster = "Sound_Master";
    private const string KeyBgm = "Sound_BGM";
    private const string KeySfx = "Sound_SFX";

    public static event System.Action VolumeChanged;

    public SoundSO CurrentBGM { get; private set; }
    public float MasterVolume => masterVolume;
    public float BGMVolume => bgmVolume;
    public float SFXVolume => sfxVolume;

    private readonly AudioSource[] _bgmSources = new AudioSource[2];
    private readonly SoundSO[] _bgmSounds = new SoundSO[2];
    private readonly float[] _bgmFade = new float[2];
    private int _activeBgm;
    private Coroutine _bgmRoutine;

    private readonly List<AudioSource> _sfxPool = new List<AudioSource>();
    private readonly Dictionary<SoundSO, float> _lastPlayTime = new Dictionary<SoundSO, float>();

    private class LoopInfo
    {
        public AudioSource source;
        public SoundSO sound;
        public float fade;
        public Coroutine routine;
    }
    private readonly Dictionary<string, LoopInfo> _loops = new Dictionary<string, LoopInfo>();

    private AudioListener _listener;
    private bool _initialized;

    protected override void Awake()
    {
        isDontDestroy = true;
        base.Awake();
        if (Instance != this) return;

        Init();
    }

    private void Init()
    {
        if (_initialized) return;
        _initialized = true;

        masterVolume = PlayerPrefs.GetFloat(KeyMaster, masterVolume);
        bgmVolume = PlayerPrefs.GetFloat(KeyBgm, bgmVolume);
        sfxVolume = PlayerPrefs.GetFloat(KeySfx, sfxVolume);

        for (int i = 0; i < 2; i++)
        {
            _bgmSources[i] = CreateSource("BGM_" + i);
            _bgmSources[i].loop = true;
        }

        for (int i = 0; i < sfxPoolSize; i++)
            _sfxPool.Add(CreateSource("SFX_" + i));

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    protected override void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        base.OnDestroy();
    }

    private AudioSource CreateSource(string sourceName)
    {
        GameObject child = new GameObject(sourceName);
        child.transform.SetParent(transform);
        AudioSource source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        return source;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StopAllLoops(0f);
        _listener = null;

        if (mode == LoadSceneMode.Single && CurrentBGM != null && stopBgmScenes != null)
        {
            foreach (string s in stopBgmScenes)
            {
                if (s == scene.name)
                {
                    StopBGM(stopBgmSceneFade);
                    break;
                }
            }
        }
    }

    private void Update()
    {
        for (int i = 0; i < 2; i++)
        {
            if (_bgmSounds[i] == null) continue;
            _bgmSources[i].volume = _bgmSounds[i].volume * _bgmFade[i] * bgmVolume * masterVolume;
        }

        foreach (var pair in _loops)
        {
            LoopInfo info = pair.Value;
            if (info.sound == null) continue;
            info.source.volume = info.sound.volume * info.fade * GetChannelVolume(info.sound.type) * masterVolume;
        }
    }

    public SoundLibrarySO Library
    {
        get
        {
            if (library == null) library = Resources.Load<SoundLibrarySO>(LibraryResourcePath);
            return library;
        }
    }

    public SoundSO GetSound(SoundId id)
    {
        if (id == SoundId.None) return null;
        SoundSO sound = Library != null ? Library.Get(id) : null;
        if (sound == null) Debug.LogWarning("[SoundManager] SoundLibrary에 " + id + "가 없습니다.");
        return sound;
    }

    public SoundSO GetSound(string soundName)
    {
        if (string.IsNullOrEmpty(soundName)) return null;
        SoundSO sound = Library != null ? Library.Get(soundName) : null;
        if (sound == null) Debug.LogWarning("[SoundManager] SoundLibrary에 '" + soundName + "'가 없습니다.");
        return sound;
    }

    public AudioSource PlaySFX(SoundId id) { return PlaySFX(GetSound(id)); }
    public AudioSource PlaySFX(SoundId id, Vector2 position) { return PlaySFX(GetSound(id), position); }
    public AudioSource PlaySFX(string soundName) { return PlaySFX(GetSound(soundName)); }
    public AudioSource PlaySFX(string soundName, Vector2 position) { return PlaySFX(GetSound(soundName), position); }

    public void PlayBGM(SoundId id, float fade = -1f) { PlayBGM(GetSound(id), fade); }
    public void PlayBGM(string soundName, float fade = -1f) { PlayBGM(GetSound(soundName), fade); }

    public void PlayLoop(SoundId id, float fadeIn = 0f) { PlayLoop(id.ToString(), GetSound(id), fadeIn); }
    public void PlayLoop(string key, SoundId id, float fadeIn = 0f) { PlayLoop(key, GetSound(id), fadeIn); }
    public void PlayLoop(string key, string soundName, float fadeIn = 0f) { PlayLoop(key, GetSound(soundName), fadeIn); }
    public void StopLoop(SoundId id, float fadeOut = 0f) { StopLoop(id.ToString(), fadeOut); }
    public bool IsLoopPlaying(SoundId id) { return IsLoopPlaying(id.ToString()); }

    public void PlayBGM(SoundSO sound, float fade = -1f)
    {
        if (sound == null)
        {
            StopBGM(fade);
            return;
        }
        if (sound == CurrentBGM && _bgmSources[_activeBgm].isPlaying) return;

        AudioClip clip = sound.GetClip();
        if (clip == null)
        {
            Debug.LogWarning("[SoundManager] " + sound.name + "에 AudioClip이 없습니다.");
            return;
        }

        if (fade < 0f) fade = defaultBgmFade;

        int next = 1 - _activeBgm;
        AudioSource nextSource = _bgmSources[next];
        nextSource.clip = clip;
        nextSource.pitch = sound.pitch;
        nextSource.loop = sound.loop;
        _bgmSounds[next] = sound;
        _bgmFade[next] = 0f;
        nextSource.Play();

        int prev = _activeBgm;
        _activeBgm = next;
        CurrentBGM = sound;

        if (_bgmRoutine != null) StopCoroutine(_bgmRoutine);
        _bgmRoutine = StartCoroutine(FadeBGM(next, fade));
    }

    public void StopBGM(float fade = -1f)
    {
        if (fade < 0f) fade = defaultBgmFade;
        CurrentBGM = null;

        if (_bgmRoutine != null) StopCoroutine(_bgmRoutine);
        _bgmRoutine = StartCoroutine(FadeBGM(-1, fade));
    }

    private IEnumerator FadeBGM(int target, float duration)
    {
        float[] start = { _bgmFade[0], _bgmFade[1] };

        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / duration);
            for (int i = 0; i < 2; i++)
                _bgmFade[i] = Mathf.Lerp(start[i], i == target ? 1f : 0f, p);
            yield return null;
        }

        for (int i = 0; i < 2; i++)
        {
            if (i == target) _bgmFade[i] = 1f;
            else StopBgmSource(i);
        }
        _bgmRoutine = null;
    }

    private void StopBgmSource(int index)
    {
        if (index < 0) return;
        _bgmFade[index] = 0f;
        _bgmSources[index].Stop();
        _bgmSources[index].clip = null;
        _bgmSounds[index] = null;
    }

    public AudioSource PlaySFX(SoundSO sound)
    {
        return PlaySFXInternal(sound, false, Vector2.zero);
    }

    public AudioSource PlaySFX(SoundSO sound, Vector2 position)
    {
        return PlaySFXInternal(sound, true, position);
    }

    private AudioSource PlaySFXInternal(SoundSO sound, bool positional, Vector2 position)
    {
        if (sound == null) return null;

        if (sound.cooldown > 0f)
        {
            float last;
            if (_lastPlayTime.TryGetValue(sound, out last) && Time.unscaledTime - last < sound.cooldown)
                return null;
            _lastPlayTime[sound] = Time.unscaledTime;
        }

        AudioClip clip = sound.GetClip();
        if (clip == null) return null;

        float volume = sound.volume * GetChannelVolume(sound.type) * masterVolume;
        float pan = 0f;

        if (positional)
        {
            Vector2 listenerPos = GetListenerPosition();
            float dist = Vector2.Distance(listenerPos, position);
            float atten = 1f - Mathf.InverseLerp(sound.minDistance, sound.maxDistance, dist);
            if (atten <= 0f) return null;
            volume *= atten;

            float range = Mathf.Max(0.01f, sound.maxDistance);
            pan = Mathf.Clamp((position.x - listenerPos.x) / range, -1f, 1f) * panStrength;
        }

        AudioSource source = GetFreeSfxSource();
        source.clip = clip;
        source.volume = volume;
        source.pitch = sound.GetPitch();
        source.panStereo = pan;
        source.loop = false;
        source.Play();
        return source;
    }

    private AudioSource GetFreeSfxSource()
    {
        for (int i = 0; i < _sfxPool.Count; i++)
        {
            if (!_sfxPool[i].isPlaying) return _sfxPool[i];
        }

        AudioSource extra = CreateSource("SFX_" + _sfxPool.Count);
        _sfxPool.Add(extra);
        return extra;
    }

    private Vector2 GetListenerPosition()
    {
        if (_listener == null) _listener = FindFirstObjectByType<AudioListener>();
        if (_listener != null) return _listener.transform.position;
        if (Camera.main != null) return Camera.main.transform.position;
        return Vector2.zero;
    }

    private readonly Dictionary<AudioClip, SoundSO> _clipSfx = new Dictionary<AudioClip, SoundSO>();
    private readonly Dictionary<AudioClip, SoundSO> _clipBgm = new Dictionary<AudioClip, SoundSO>();

    private SoundSO GetClipSound(AudioClip clip, SoundType type, float volume)
    {
        if (clip == null) return null;

        Dictionary<AudioClip, SoundSO> cache = type == SoundType.BGM ? _clipBgm : _clipSfx;
        SoundSO sound;
        if (!cache.TryGetValue(clip, out sound) || sound == null)
        {
            sound = ScriptableObject.CreateInstance<SoundSO>();
            sound.name = clip.name;
            sound.type = type;
            sound.clips = new AudioClip[] { clip };
            sound.loop = type == SoundType.BGM;
            cache[clip] = sound;
        }
        sound.volume = Mathf.Clamp01(volume);
        return sound;
    }

    public AudioSource PlaySFX(AudioClip clip, float volume = 1f)
    {
        return PlaySFX(GetClipSound(clip, SoundType.SFX, volume));
    }

    public AudioSource PlaySFX(AudioClip clip, Vector2 position, float volume = 1f)
    {
        return PlaySFX(GetClipSound(clip, SoundType.SFX, volume), position);
    }

    public void PlayBGM(AudioClip clip, float fade = -1f, float volume = 1f)
    {
        if (clip == null)
        {
            StopBGM(fade);
            return;
        }
        PlayBGM(GetClipSound(clip, SoundType.BGM, volume), fade);
    }

    public void PlayLoop(string key, AudioClip clip, float fadeIn = 0f, float volume = 1f)
    {
        PlayLoop(key, GetClipSound(clip, SoundType.SFX, volume), fadeIn);
    }

    public void PlayLoop(string key, SoundSO sound, float fadeIn = 0f)
    {
        if (string.IsNullOrEmpty(key) || sound == null) return;
        AudioClip clip = sound.GetClip();
        if (clip == null) return;

        LoopInfo info;
        if (!_loops.TryGetValue(key, out info))
        {
            info = new LoopInfo { source = CreateSource("Loop_" + key) };
            _loops.Add(key, info);
        }
        else if (info.sound == sound && info.source.isPlaying && info.routine == null)
        {
            return;
        }

        if (info.routine != null) StopCoroutine(info.routine);

        info.sound = sound;
        info.source.clip = clip;
        info.source.pitch = sound.pitch;
        info.source.loop = true;
        info.source.Play();

        if (fadeIn > 0f)
        {
            info.fade = 0f;
            info.routine = StartCoroutine(FadeLoop(key, info, 1f, fadeIn, false));
        }
        else
        {
            info.fade = 1f;
        }
    }

    public void StopLoop(string key, float fadeOut = 0f)
    {
        LoopInfo info;
        if (!_loops.TryGetValue(key, out info)) return;

        if (info.routine != null) StopCoroutine(info.routine);

        if (fadeOut > 0f && info.source.isPlaying)
        {
            info.routine = StartCoroutine(FadeLoop(key, info, 0f, fadeOut, true));
        }
        else
        {
            RemoveLoop(key, info);
        }
    }

    public bool IsLoopPlaying(string key)
    {
        LoopInfo info;
        return _loops.TryGetValue(key, out info) && info.source.isPlaying;
    }

    public void StopAllLoops(float fadeOut = 0f)
    {
        List<string> keys = new List<string>(_loops.Keys);
        foreach (string key in keys) StopLoop(key, fadeOut);
    }

    private IEnumerator FadeLoop(string key, LoopInfo info, float target, float duration, bool removeAtEnd)
    {
        float start = info.fade;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            info.fade = Mathf.Lerp(start, target, Mathf.Clamp01(t / duration));
            yield return null;
        }
        info.fade = target;
        info.routine = null;
        if (removeAtEnd) RemoveLoop(key, info);
    }

    private void RemoveLoop(string key, LoopInfo info)
    {
        if (info.source != null) Destroy(info.source.gameObject);
        _loops.Remove(key);
    }

    public float GetChannelVolume(SoundType type)
    {
        return type == SoundType.BGM ? bgmVolume : sfxVolume;
    }

    public float GetVolume(SoundChannel channel)
    {
        switch (channel)
        {
            case SoundChannel.BGM: return bgmVolume;
            case SoundChannel.SFX: return sfxVolume;
            default: return masterVolume;
        }
    }

    public void SetVolume(SoundChannel channel, float value)
    {
        value = Mathf.Clamp01(value);
        switch (channel)
        {
            case SoundChannel.BGM:
                bgmVolume = value;
                PlayerPrefs.SetFloat(KeyBgm, value);
                break;
            case SoundChannel.SFX:
                sfxVolume = value;
                PlayerPrefs.SetFloat(KeySfx, value);
                break;
            default:
                masterVolume = value;
                PlayerPrefs.SetFloat(KeyMaster, value);
                break;
        }
        PlayerPrefs.Save();
        if (VolumeChanged != null) VolumeChanged();
    }
}

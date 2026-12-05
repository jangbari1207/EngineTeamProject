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

// 게임 전체 사운드 관리자. 씬에 없어도 SoundManager.Instance에 처음 접근할 때 자동으로 만들어진다.
// - BGM: 2개의 AudioSource로 크로스페이드
// - SFX: AudioSource 풀에서 꺼내 재생 (2D 거리 감쇠 + 좌우 패닝 지원)
// - Loop: 키 이름으로 켜고 끄는 반복 소리 (심장박동, 환풍기 소리 등)
// - 볼륨: Master / BGM / SFX 를 PlayerPrefs에 저장
// 페이드는 unscaled time을 쓰므로 인벤토리를 열어 Time.timeScale = 0 이어도 동작한다.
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

    private const string KeyMaster = "Sound_Master";
    private const string KeyBgm = "Sound_BGM";
    private const string KeySfx = "Sound_SFX";

    // 다른 스크립트(SoundVolumeLink 등)가 볼륨 변경을 알 수 있게
    public static event System.Action VolumeChanged;

    public SoundSO CurrentBGM { get; private set; }
    public float MasterVolume => masterVolume;
    public float BGMVolume => bgmVolume;
    public float SFXVolume => sfxVolume;

    // BGM
    private readonly AudioSource[] _bgmSources = new AudioSource[2];
    private readonly SoundSO[] _bgmSounds = new SoundSO[2];
    private readonly float[] _bgmFade = new float[2];   // 0~1 페이드 배율
    private int _activeBgm;
    private Coroutine _bgmRoutine;

    // SFX
    private readonly List<AudioSource> _sfxPool = new List<AudioSource>();
    private readonly Dictionary<SoundSO, float> _lastPlayTime = new Dictionary<SoundSO, float>();

    // Loop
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
        isDontDestroy = true;   // 씬이 바뀌어도 BGM이 끊기지 않게
        base.Awake();
        if (Instance != this) return;   // 중복이면 base.Awake에서 파괴됨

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
        source.spatialBlend = 0f;   // 2D 게임이므로 거리 감쇠는 직접 계산
        return source;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // 반복 소리는 씬에 묶인 소리라고 보고 씬이 바뀌면 끈다. BGM은 SceneBGM이 관리.
        StopAllLoops(0f);
        _listener = null;
    }

    private void Update()
    {
        // 볼륨 설정이 바뀌거나 페이드 중일 때 BGM 볼륨을 계속 맞춰준다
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

    // ───────────────────── 사운드 목록에서 찾기 ─────────────────────
    // 다른 스크립트는 SoundSO 없이 SoundId나 이름으로 부른다.
    //   SoundManager.Instance.PlaySFX(SoundId.DoorOpen);
    //   SoundManager.Instance.PlaySFX("SFX_DoorOpen", transform.position);
    //   SoundManager.Instance.PlayLoop(SoundId.HeartbeatB, 0.5f);  → StopLoop(SoundId.HeartbeatB)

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

    // 반복 소리. key를 따로 안 주면 SoundId 이름을 key로 쓴다.
    public void PlayLoop(SoundId id, float fadeIn = 0f) { PlayLoop(id.ToString(), GetSound(id), fadeIn); }
    public void PlayLoop(string key, SoundId id, float fadeIn = 0f) { PlayLoop(key, GetSound(id), fadeIn); }
    public void PlayLoop(string key, string soundName, float fadeIn = 0f) { PlayLoop(key, GetSound(soundName), fadeIn); }
    public void StopLoop(SoundId id, float fadeOut = 0f) { StopLoop(id.ToString(), fadeOut); }
    public bool IsLoopPlaying(SoundId id) { return IsLoopPlaying(id.ToString()); }

    // ───────────────────────── BGM ─────────────────────────

    // 같은 BGM이 이미 나오고 있으면 아무 것도 안 한다. fade < 0 이면 기본값 사용.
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

    // target 소스는 1로 키우고 나머지는 0으로 줄인다. target = -1 이면 전부 줄인다.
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

    // ───────────────────────── SFX ─────────────────────────

    // 거리와 상관없이 그대로 재생 (UI 클릭, 아이템 획득 등)
    public AudioSource PlaySFX(SoundSO sound)
    {
        return PlaySFXInternal(sound, false, Vector2.zero);
    }

    // 해당 위치에서 나는 소리. 플레이어(AudioListener)와의 거리에 따라 작아지고 좌우로 패닝된다.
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
            if (atten <= 0f) return null;   // 너무 멀어서 안 들림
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

        // 다 쓰고 있으면 하나 더 만든다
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

    // ───────────────────── AudioClip 바로 재생 ─────────────────────
    // SoundSO를 만들지 않고 AudioClip만 넣어서 쓰고 싶을 때.
    // 내부에서 임시 SoundSO를 만들어 같은 기능(볼륨 설정, 페이드 등)을 그대로 쓴다.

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

    // ───────────────────────── Loop ─────────────────────────

    // key 이름으로 반복 소리를 켠다. 같은 key가 이미 켜져 있으면 소리만 교체.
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
            return;   // 이미 같은 소리가 켜져 있음 (페이드아웃 중이면 다시 살린다)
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

    // ───────────────────────── 볼륨 ─────────────────────────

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

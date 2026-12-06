using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 3층 엔딩 (Boundery_Hoal (14)):
// 방에 들어오면 관중 환호 소리 재생 → 끝 지점(endPoint)으로 걸어갈수록 화면이 비례해서 어두워지고 소리가 먹먹해짐
// → 끝 지점에 닿으면 완전히 암전 → 위에서 타이틀(化け物)이 내려옴 → 게임 종료.
public class ThirdFloorEnding : MonoBehaviour
{
    [Header("참조")]
    public Player player;
    [Tooltip("엔딩 방 (Boundery_Hoal (14))")]
    public Room endingRoom;
    [Tooltip("여기까지 걸어오면 엔딩. 방에 들어온 지점 → 이 지점 사이의 진행도로 어두워짐")]
    public Transform endPoint;
    public EnemyDirector director;

    [Header("환호 소리")]
    public AudioClip crowdCheer;
    [Range(0f, 1f)] public float cheerVolume = 0.9f;
    [Tooltip("끝 지점에 가까워질수록 이 비율까지 소리 크기가 줄어듦")]
    [Range(0f, 1f)] public float cheerVolumeAtEnd = 0.45f;

    [Header("먹먹해지는 정도 (게임 전체 소리에 적용)")]
    [Tooltip("방에 막 들어왔을 때 (Hz, 22000 = 필터 없음)")]
    public float cutoffAtStart = 22000f;
    [Tooltip("끝 지점에서 (Hz). 낮을수록 더 먹먹함")]
    public float cutoffAtEnd = 350f;

    [Header("화면")]
    [Tooltip("끝 지점에 도착했을 때의 어둡기 (1 = 완전 검정)")]
    [Range(0f, 1f)] public float maxDarkWhileWalking = 1f;
    [Tooltip("1 = 걸은 거리에 정확히 비례, 1보다 작을수록 들어가자마자 빨리 어두워짐")]
    [Range(0.3f, 1f)] public float darkCurve = 0.7f;
    [Tooltip("끝 지점에 닿은 뒤 타이틀이 내려오기 전까지 잠깐 쉬는 시간")]
    public float finalFadeTime = 1f;

    [Header("타이틀")]
    public string titleText = "化け物";
    public TMP_FontAsset titleFont;
    public Color titleColor = new Color(0.81886786f, 0.24566028f, 0.24566028f, 1f);
    public float titleFontSize = 160f;
    [Tooltip("화면 위에서 가운데까지 내려오는 시간")]
    public float titleDropTime = 2.5f;
    [Tooltip("타이틀을 보여 준 뒤 게임을 끝내기까지 기다리는 시간")]
    public float titleHoldTime = 3f;

    private enum Phase { Waiting, Walking, Ending }
    private Phase _phase = Phase.Waiting;

    private float _startX;
    private AudioSource _cheer;
    private AudioLowPassFilter _lowPass;
    private Image _black;
    private TextMeshProUGUI _title;

    private void Update()
    {
        if (player == null || endingRoom == null || endPoint == null) return;

        switch (_phase)
        {
            case Phase.Waiting:
                if (Room.Find(player.transform.position) == endingRoom) Begin();
                break;

            case Phase.Walking:
                float p = Progress();
                ApplyProgress(p);
                if (p >= 1f) StartCoroutine(EndingRoutine());
                break;
        }
    }

    // 방에 들어온 지점 = 0, 끝 지점 = 1 (뒤로 가면 다시 밝아짐)
    private float Progress()
    {
        float x = player.transform.position.x;
        return Mathf.Clamp01(Mathf.InverseLerp(_startX, endPoint.position.x, x));
    }

    private void Begin()
    {
        _phase = Phase.Walking;
        _startX = player.transform.position.x;

        BuildOverlay();
        SetupLowPass();

        if (crowdCheer != null)
        {
            _cheer = gameObject.AddComponent<AudioSource>();
            _cheer.clip = crowdCheer;
            _cheer.loop = true;
            _cheer.playOnAwake = false;
            _cheer.spatialBlend = 0f;
            _cheer.volume = cheerVolume * MasterSfxScale();
            _cheer.Play();
        }

        ApplyProgress(0f);
    }

    private void ApplyProgress(float p)
    {
        // 걸어간 만큼 어두워짐 (끝 지점에서 maxDarkWhileWalking 에 도달)
        if (_black != null) SetAlpha(_black, Mathf.Pow(p, darkCurve) * maxDarkWhileWalking);
        if (_lowPass != null) _lowPass.cutoffFrequency = CutoffAt(p);
        if (_cheer != null) _cheer.volume = cheerVolume * Mathf.Lerp(1f, cheerVolumeAtEnd, p) * MasterSfxScale();
    }

    // 사람 귀에 자연스럽게: 주파수는 로그 스케일로 내림
    private float CutoffAt(float p)
    {
        return Mathf.Exp(Mathf.Lerp(Mathf.Log(cutoffAtStart), Mathf.Log(cutoffAtEnd), p));
    }

    private IEnumerator EndingRoutine()
    {
        _phase = Phase.Ending;
        FreezeWorld();

        // 1) 완전 암전 + 소리 더 먹먹하게, 환호는 사그라듦
        float startAlpha = _black != null ? _black.color.a : 0f;
        float startVol = _cheer != null ? _cheer.volume : 0f;
        float startCut = _lowPass != null ? _lowPass.cutoffFrequency : cutoffAtEnd;
        for (float t = 0f; t < finalFadeTime; t += Time.deltaTime)
        {
            float k = t / finalFadeTime;
            if (_black != null) SetAlpha(_black, Mathf.Lerp(startAlpha, 1f, k));
            if (_cheer != null) _cheer.volume = Mathf.Lerp(startVol, startVol * 0.4f, k);
            if (_lowPass != null) _lowPass.cutoffFrequency = Mathf.Lerp(startCut, cutoffAtEnd * 0.6f, k);
            yield return null;
        }
        if (_black != null) SetAlpha(_black, 1f);
        if (SoundManager.Instance != null) SoundManager.Instance.StopBGM(1f);

        // 2) 타이틀이 위에서 내려옴
        if (_title != null)
        {
            RectTransform rt = _title.rectTransform;
            float canvasH = ((RectTransform)rt.parent).rect.height;
            Vector2 from = new Vector2(0f, canvasH * 0.6f);
            Vector2 to = Vector2.zero;
            for (float t = 0f; t < titleDropTime; t += Time.deltaTime)
            {
                float k = t / titleDropTime;
                float e = 1f - Mathf.Pow(1f - k, 3f);   // 끝에서 천천히 멈춤
                rt.anchoredPosition = Vector2.Lerp(from, to, e);
                SetAlpha(_title, Mathf.Clamp01(k * 2f));
                yield return null;
            }
            rt.anchoredPosition = to;
            SetAlpha(_title, 1f);
        }

        // 3) 환호 소리 마저 줄이고 게임 종료
        for (float t = 0f; t < titleHoldTime; t += Time.deltaTime)
        {
            if (_cheer != null) _cheer.volume = Mathf.Lerp(startVol * 0.4f, 0f, t / titleHoldTime);
            yield return null;
        }

        QuitGame();
    }

    private static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // 게임 전체 소리(BGM·효과음·환호)를 먹먹하게: AudioListener 에 로우패스 필터를 건다
    private void SetupLowPass()
    {
        AudioListener listener = FindFirstObjectByType<AudioListener>();
        if (listener == null) return;
        _lowPass = listener.GetComponent<AudioLowPassFilter>();
        if (_lowPass == null) _lowPass = listener.gameObject.AddComponent<AudioLowPassFilter>();
        _lowPass.enabled = true;
        _lowPass.lowpassResonanceQ = 1f;
        _lowPass.cutoffFrequency = cutoffAtStart;
    }

    private float MasterSfxScale()
    {
        if (SoundManager.Instance == null) return 1f;
        return SoundManager.Instance.MasterVolume * SoundManager.Instance.SFXVolume;
    }

    private void FreezeWorld()
    {
        player.enabled = false;
        if (player.MoveCompo != null) player.MoveCompo.SetDir(Vector2.zero);
        if (player.AnimCompo != null) player.AnimCompo.SetAnimation(Vector2.zero);

        PlayerInterecttion_JCY interact = player.GetComponent<PlayerInterecttion_JCY>();
        if (interact != null) interact.enabled = false;
        foreach (OragansManager_JCY m in FindObjectsByType<OragansManager_JCY>(FindObjectsSortMode.None)) m.enabled = false;
        foreach (Leg_JCY leg in FindObjectsByType<Leg_JCY>(FindObjectsSortMode.None)) leg.enabled = false;

        if (director != null)
        {
            if (director.IsChasing) director.EndChase();
            director.enabled = false;
        }
        foreach (AbstractEnemy e in FindObjectsByType<AbstractEnemy>(FindObjectsSortMode.None))
        {
            e.StopMove();
            e.gameObject.SetActive(false);
        }
    }

    private void BuildOverlay()
    {
        GameObject canvasGo = new GameObject("EndingOverlay");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject blackGo = new GameObject("Black");
        blackGo.transform.SetParent(canvasGo.transform, false);
        _black = blackGo.AddComponent<Image>();
        _black.color = new Color(0f, 0f, 0f, 0f);
        _black.raycastTarget = false;
        RectTransform brt = _black.rectTransform;
        brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
        brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;

        GameObject titleGo = new GameObject("Title");
        titleGo.transform.SetParent(canvasGo.transform, false);
        _title = titleGo.AddComponent<TextMeshProUGUI>();
        if (titleFont != null) _title.font = titleFont;
        _title.text = titleText;
        _title.fontSize = titleFontSize;
        _title.alignment = TextAlignmentOptions.Center;
        _title.raycastTarget = false;
        Color c = titleColor; c.a = 0f; _title.color = c;
        RectTransform trt = _title.rectTransform;
        trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 0.5f);
        trt.sizeDelta = new Vector2(1600f, 400f);
        trt.anchoredPosition = new Vector2(0f, 2000f);   // 화면 밖에서 대기
    }

    private static void SetAlpha(Graphic g, float a)
    {
        Color c = g.color; c.a = a; g.color = c;
    }

    private void OnDisable()
    {
        // 엔딩 도중 씬이 바뀌거나 꺼져도 소리 필터가 남지 않게
        if (_lowPass != null) _lowPass.enabled = false;
    }

    private void OnDrawGizmosSelected()
    {
        if (endPoint == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(endPoint.position, 0.5f);
    }
}

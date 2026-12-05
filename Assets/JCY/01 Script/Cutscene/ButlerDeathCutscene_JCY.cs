using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// 집사 사망 컷신 재생기.
// PlayableDirector 와 같은 오브젝트에 붙인다. MainHallButlerReturn_JCY 가 메인홀 도착 시 PlayRoutine 을 호출한다.
// - 먼저 플레이어 빛만 남기고 암전한 뒤 잠깐 기다렸다가 타임라인을 재생한다.
// - 재생 동안 플레이어 이동을 막고, 눈(시야 빛) 스크립트가 빛 반경을 덮어쓰지 않게 잠근다.
// - 타임라인에 "집사 컷신 대사" 마커를 놓으면 그 시점에 대사를 띄우고, 대사가 끝날 때까지 타임라인을 멈춘다.
[RequireComponent(typeof(PlayableDirector))]
public class ButlerDeathCutscene_JCY : MonoBehaviour, INotificationReceiver
{
    [SerializeField] private PlayableDirector director;
    [Tooltip("타임라인이 플레이어 빛 반경을 바꾸는 동안 Eye_JCY 가 반경을 덮어쓰지 않게 막는다. 비우면 씬에서 찾음")]
    [SerializeField] private Eye_JCY playerEye;
    [Tooltip("컷신 동안 플레이어 이동 입력을 막는다")]
    [SerializeField] private bool lockPlayer = true;
    [Tooltip("컷신이 끝난 뒤 호출 (추격전 시작 등)")]
    [SerializeField] private UnityEvent onFinished;

    [Header("암전 (메인홀에 들어서면 플레이어 빛만 남기고 끔)")]
    [SerializeField] private bool blackoutBeforeCutscene = true;
    [Tooltip("켜면 글로벌 라이트도 아래 세기로 낮춘다 (0 = 플레이어 빛 밖은 완전히 깜깜)")]
    [SerializeField] private bool dimGlobalLight = true;
    [SerializeField, Range(0f, 1f)] private float globalLightIntensity = 0f;
    [Tooltip("암전된 뒤 컷신이 시작되기까지 기다리는 시간")]
    [SerializeField, Min(0f)] private float delayAfterBlackout = 1.5f;
    [Tooltip("플레이어를 기준점으로 옮길 때 걸리는 시간")]
    [SerializeField, Min(0f)] private float moveToHoldPointDuration = 0.3f;

    [Header("화면 암전 (컷신 위치에 도착하면 화면을 까맣게 한 뒤 컷신 시작)")]
    [SerializeField] private bool screenBlackout = true;
    [Tooltip("화면이 완전히 까만 시간 (초). 이 동안 플레이어를 컷신 위치로 옮기고 불을 끈다")]
    [SerializeField, Min(0f)] private float screenBlackoutDuration = 1f;
    [Tooltip("까만 화면이 걷히는 시간 (초)")]
    [SerializeField, Min(0f)] private float screenFadeOutDuration = 0.3f;

    private Player player;
    private bool isPlaying;
    private int runningTalkCount;
    private readonly List<Light2D> turnedOffLights = new List<Light2D>();
    private readonly Dictionary<Light2D, float> dimmedGlobalLights = new Dictionary<Light2D, float>();

    // 컷신용 집사 안의 경로 (ButlerDeathCutsceneBuilder_JCY 가 만든 구조)
    private const string ButlerBodyPath = "Body";
    private const string ButlerNormalPath = "Body/Normal";

    // 컷신 동안 플레이어 고정
    private Transform pinnedTransform;
    private Rigidbody2D pinnedBody;
    private Vector3 pinnedPosition;
    private RigidbodyConstraints2D savedConstraints;

    public bool IsPlaying => isPlaying;

    private void Reset()
    {
        director = GetComponent<PlayableDirector>();
        if (director != null)
            director.playOnAwake = false;
    }

    private void Awake()
    {
        if (director == null)
            director = GetComponent<PlayableDirector>();
        if (director != null)
            director.playOnAwake = false;
    }

    /// <summary>인스펙터 이벤트나 시그널에서 부를 때 사용</summary>
    public void Play()
    {
        if (!isPlaying)
            StartCoroutine(PlayRoutine());
    }

    /// <summary>컷신을 처음부터 끝까지 재생하고 끝나면 돌아온다. holdPoint 를 주면 플레이어를 그 자리로 옮겨 고정한다</summary>
    public IEnumerator PlayRoutine(Transform holdPoint = null)
    {
        return holdPoint != null ? PlayRoutineInternal(true, holdPoint.position) : PlayRoutineInternal(false, Vector3.zero);
    }

    /// <summary>컷신을 재생하는 동안 플레이어를 이 월드 위치로 옮겨 끝날 때까지 고정한다</summary>
    public IEnumerator PlayRoutineAt(Vector3 holdPosition)
    {
        return PlayRoutineInternal(true, holdPosition);
    }

    private IEnumerator PlayRoutineInternal(bool hold, Vector3 holdPosition)
    {
        if (isPlaying)
            yield break;

        isPlaying = true;
        BeginCutscene();
        AttachButlerWalkAnim();

        // 0. 화면을 바로 까맣게
        Image blackScreen = screenBlackout ? ShowBlackScreen() : null;
        float blackStartedAt = Time.time;

        if (hold)
        {
            yield return MovePlayerTo(holdPosition);
            PinPlayer();
        }

        // 1. 메인홀에 들어서면 플레이어 빛만 남기고 암전
        if (blackoutBeforeCutscene)
            TurnOffSceneLights();

        if (blackScreen != null)
        {
            // 까만 화면을 정해진 시간만큼 유지한 뒤 걷어내고 바로 컷신 시작
            float remaining = screenBlackoutDuration - (Time.time - blackStartedAt);
            if (remaining > 0f)
                yield return new WaitForSeconds(remaining);
            yield return FadeOutBlackScreen(blackScreen);
        }
        else if (blackoutBeforeCutscene && delayAfterBlackout > 0f)
            yield return new WaitForSeconds(delayAfterBlackout);

        if (director == null || director.playableAsset == null)
        {
            Debug.LogWarning("집사 사망 컷신: PlayableDirector 또는 타임라인 에셋이 비어 있어 재생을 건너뜁니다.", this);
            FinishCutscene();
            yield break;
        }

        // 2. 컷신 재생
        director.time = 0;
        director.Play();
        yield return null;

        // 대사로 멈춰 있는 동안(속도 0)에도 state 는 Playing 이라 계속 기다린다
        while (runningTalkCount > 0 ||
               (director.state == PlayState.Playing && director.time < director.duration))
            yield return null;

        if (director.state == PlayState.Playing)
            director.Stop();

        FinishCutscene();
    }

    private void FinishCutscene()
    {
        EndCutscene();
        RestoreSceneLights();
        isPlaying = false;
        onFinished?.Invoke();
    }

    // 모든 UI 위를 덮는 까만 화면을 만든다
    private Image ShowBlackScreen()
    {
        var canvasObject = new GameObject("CutsceneBlackScreen");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;

        var imageObject = new GameObject("Black");
        imageObject.transform.SetParent(canvasObject.transform, false);
        Image image = imageObject.AddComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return image;
    }

    private IEnumerator FadeOutBlackScreen(Image image)
    {
        if (image == null)
            yield break;

        for (float elapsed = 0f; elapsed < screenFadeOutDuration; elapsed += Time.deltaTime)
        {
            image.color = new Color(0f, 0f, 0f, 1f - elapsed / screenFadeOutDuration);
            yield return null;
        }
        Destroy(image.canvas.gameObject);
    }

    // 플레이어를 기준점으로 짧게 미끄러지듯 옮겨 그 자리에 세운다 (이동 입력은 BeginCutscene 에서 이미 막음)
    private IEnumerator MovePlayerTo(Vector3 target)
    {
        Player targetPlayer = player != null ? player : FindFirstObjectByType<Player>();
        if (targetPlayer == null)
            yield break;

        Transform playerTransform = targetPlayer.transform;
        Rigidbody2D body = targetPlayer.MoveCompo != null ? targetPlayer.MoveCompo.RbCompo : null;
        target.z = playerTransform.position.z;
        Vector3 start = playerTransform.position;

        for (float elapsed = 0f; elapsed < moveToHoldPointDuration; elapsed += Time.deltaTime)
        {
            SetPlayerPosition(playerTransform, body, Vector3.Lerp(start, target, elapsed / moveToHoldPointDuration));
            yield return null;
        }

        SetPlayerPosition(playerTransform, body, target);
    }

    // 타임라인에 묶인 컷신용 집사(CutsceneButler/Body/Normal/Sprite)에 걷기 애니메이션을 붙인다.
    // 걷는 방향은 타임라인이 움직이는 Body 를 보고 정한다 (경련 흔들림은 Normal 이라 걷기로 치지 않음)
    private void AttachButlerWalkAnim()
    {
        if (director == null || director.playableAsset == null)
            return;

        foreach (PlayableBinding output in director.playableAsset.outputs)
        {
            if (output.sourceObject == null)
                continue;

            Animator bound = director.GetGenericBinding(output.sourceObject) as Animator;
            if (bound == null)
                continue;

            Transform normal = bound.transform.Find(ButlerNormalPath);
            if (normal == null)
                continue;

            SpriteRenderer butlerSprite = normal.GetComponentInChildren<SpriteRenderer>(true);
            if (butlerSprite != null)
                ButlerWalkAnim_JCY.AttachTo(butlerSprite.gameObject, bound.transform.Find(ButlerBodyPath));
        }
    }

    // 컷신이 끝날 때까지 플레이어를 지금 자리에 묶어 둔다 (물리 밀림·대시도 막음)
    private void PinPlayer()
    {
        Player targetPlayer = player != null ? player : FindFirstObjectByType<Player>();
        if (targetPlayer == null)
            return;

        pinnedTransform = targetPlayer.transform;
        pinnedPosition = pinnedTransform.position;
        pinnedBody = targetPlayer.MoveCompo != null ? targetPlayer.MoveCompo.RbCompo : null;
        if (pinnedBody != null)
        {
            savedConstraints = pinnedBody.constraints;
            pinnedBody.linearVelocity = Vector2.zero;
            pinnedBody.constraints = RigidbodyConstraints2D.FreezeAll;
        }
    }

    private void UnpinPlayer()
    {
        if (pinnedBody != null)
            pinnedBody.constraints = savedConstraints;
        pinnedBody = null;
        pinnedTransform = null;
    }

    private void LateUpdate()
    {
        if (pinnedTransform != null)
            SetPlayerPosition(pinnedTransform, pinnedBody, pinnedPosition);
    }

    private static void SetPlayerPosition(Transform playerTransform, Rigidbody2D body, Vector3 position)
    {
        playerTransform.position = position;
        if (body != null)
        {
            body.position = position;
            body.linearVelocity = Vector2.zero;
        }
    }

    // 플레이어 시야 빛과 플레이어에 붙은 빛만 남기고 씬의 Light2D 를 끈다. 글로벌 라이트는 끄지 않고 세기만 낮춘다
    private void TurnOffSceneLights()
    {
        Light2D eyeLight = playerEye != null ? playerEye.StoryLight : null;
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

        foreach (Light2D sceneLight in FindObjectsByType<Light2D>(FindObjectsSortMode.None))
        {
            if (sceneLight == null || !sceneLight.enabled || sceneLight == eyeLight)
                continue;
            if (playerObject != null && sceneLight.transform.IsChildOf(playerObject.transform))
                continue;
            if (KeepLightOnInBlackout_JCY.ShouldKeepOn(sceneLight))
                continue;

            if (sceneLight.lightType == Light2D.LightType.Global)
            {
                if (dimGlobalLight && !dimmedGlobalLights.ContainsKey(sceneLight))
                {
                    dimmedGlobalLights.Add(sceneLight, sceneLight.intensity);
                    sceneLight.intensity = globalLightIntensity;
                }
                continue;
            }

            sceneLight.enabled = false;
            turnedOffLights.Add(sceneLight);
        }
    }

    /// <summary>암전으로 끈 불을 다시 켠다 (추격전이 끝날 때 등 밖에서 호출)</summary>
    public void RestoreSceneLights()
    {
        foreach (Light2D sceneLight in turnedOffLights)
            if (sceneLight != null)
                sceneLight.enabled = true;
        turnedOffLights.Clear();

        foreach (KeyValuePair<Light2D, float> pair in dimmedGlobalLights)
            if (pair.Key != null)
                pair.Key.intensity = pair.Value;
        dimmedGlobalLights.Clear();
    }

    private void BeginCutscene()
    {
        if (playerEye == null)
            playerEye = FindFirstObjectByType<Eye_JCY>();
        if (playerEye != null && playerEye.StoryLight != null)
            playerEye.OverrideStoryLightRadius(playerEye.StoryLight.pointLightOuterRadius);

        if (!lockPlayer)
            return;

        player = FindFirstObjectByType<Player>();
        if (player == null)
            return;

        player.enabled = false;
        if (player.MoveCompo != null)
            player.MoveCompo.SetDir(Vector2.zero);
        if (player.AnimCompo != null)
            player.AnimCompo.SetAnimation(Vector2.zero);
    }

    private void EndCutscene()
    {
        UnpinPlayer();

        if (playerEye != null)
            playerEye.RestoreStoryLightRadius();

        if (player != null)
            player.enabled = true;
        player = null;
    }

    // 타임라인 마커가 지나갈 때 불린다 (마커를 놓은 트랙이 이 오브젝트에 바인딩돼 있거나, 타임라인 맨 위 Markers 줄에 놓았을 때)
    public void OnNotify(Playable origin, INotification notification, object context)
    {
        if (notification is CutsceneTalkMarker_JCY talk && talk.line != null)
            StartCoroutine(TalkRoutine(talk));
    }

    private IEnumerator TalkRoutine(CutsceneTalkMarker_JCY talk)
    {
        runningTalkCount++;
        bool paused = talk.pauseTimeline;
        if (paused)
            SetTimelineSpeed(0);

        TalkManager talkManager = TalkManager.Instance;
        if (talkManager != null)
        {
            yield return talkManager.ShowTalkRoutine(talk.line, true);
            yield return talkManager.WaitForNextLine(talk.holdTime);
            talkManager.CloseTalk();
        }

        if (paused)
            SetTimelineSpeed(1);
        runningTalkCount--;
    }

    // director.Pause() 는 애니메이션이 기본값으로 풀려버려서 속도만 0 으로 멈춘다
    private void SetTimelineSpeed(double speed)
    {
        if (director == null || !director.playableGraph.IsValid() ||
            director.playableGraph.GetRootPlayableCount() == 0)
            return;

        director.playableGraph.GetRootPlayable(0).SetSpeed(speed);
    }

    private void OnDisable()
    {
        if (isPlaying)
        {
            EndCutscene();
            isPlaying = false;
        }
        runningTalkCount = 0;
    }
}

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
// - 컷신이 끝나면 씬의 불을 전부 끄고(플레이어 시야 빛은 옵션), 창고 촛불(LampDesk)을 다시 주울 수 있게 되돌린다.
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
    [Tooltip("고정 위치에 선 플레이어가 바라볼 방향")]
    [SerializeField] private Vector2 holdFacing = Vector2.up;

    [Header("화면 암전 (컷신 위치에 도착하면 화면을 까맣게 한 뒤 컷신 시작)")]
    [SerializeField] private bool screenBlackout = true;
    [Tooltip("화면이 완전히 까만 시간 (초). 이 동안 플레이어를 컷신 위치로 옮기고 불을 끈다")]
    [SerializeField, Min(0f)] private float screenBlackoutDuration = 1f;
    [Tooltip("까만 화면이 걷히는 시간 (초)")]
    [SerializeField, Min(0f)] private float screenFadeOutDuration = 0.3f;

    [Header("컷신이 끝난 뒤 소등 (켜 두면 불을 다시 켜지 않고 전부 끔)")]
    [Tooltip("컷신이 끝나도 불을 다시 켜지 않는다. 컷신 동안 남겨 둔 불(LampDesk 등 KeepLightOnInBlackout_JCY)까지 모두 끈다")]
    [SerializeField] private bool lightsOffAfterFinish = true;
    [Tooltip("소등할 때 플레이어 시야 빛(눈)과 플레이어에 붙은 빛은 남긴다. 끄면 화면이 완전히 깜깜해진다")]
    [SerializeField] private bool keepPlayerLightAfterFinish = true;

    [Header("창고 촛불 다시 놓기 (소등 뒤 원래 자리에서 다시 주울 수 있게)")]
    [SerializeField] private bool respawnStorageCandle = true;
    [Tooltip("다시 놓을 창고 촛불 (ItemGiver). 비우면 씬에서 이름이 LampDesk 인 ItemGiver 를 찾는다")]
    [SerializeField] private ItemGiver storageCandle;
    [Tooltip("다시 주울 수 있는 촛불 개수")]
    [SerializeField, Min(1)] private int storageCandleQuantity = 1;
    [Tooltip("소등 뒤 창고 촛불이 다시 생기기까지 기다리는 시간 (초)")]
    [SerializeField, Min(0f)] private float storageCandleRespawnDelay = 0f;
    [Tooltip("다시 놓인 창고 촛불의 불빛(Light2D)을 켠다. 꺼진 저택에서 촛불 위치가 보인다")]
    [SerializeField] private bool relightStorageCandle = true;
    [Tooltip("소등할 때 플레이어 인벤토리의 촛불을 하나 뺀다 (들고 있던 촛불도 꺼진 것으로 침)")]
    [SerializeField] private bool removeCandleFromInventory = true;
    [Tooltip("인벤토리에서 뺄 촛불 아이템. 비우면 이름이 아래와 같은 아이템을 뺀다")]
    [SerializeField] private ItemSO candleItem;
    [SerializeField] private string candleItemName = "촛불";

    [Header("BGM (타임라인 재생이 시작되면 바꾸고, 컷신이 끝나도 그대로 유지)")]
    [Tooltip("컷신 재생 시작부터 틀 BGM. None이면 BGM을 바꾸지 않음")]
    [SerializeField] private SoundId bgmFromStart = SoundId.TensePianoMusicBox;
    [Tooltip("기존 BGM에서 넘어가는 시간(초)")]
    [SerializeField, Min(0f)] private float bgmFade = 0.5f;

    private const string StorageCandleObjectName = "LampDesk";

    private Player player;
    private bool isPlaying;
    private int runningTalkCount;
    private bool talkBusy;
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

    // 타임라인이 끝나는 순간의 플레이어 빛 (타임라인이 멈추면 원래 값으로 돌아가므로, 추격전이 이어받을 때 쓴다)
    public bool HasEndLight { get; private set; }
    public float EndLightRadius { get; private set; }
    public float EndLightIntensity { get; private set; }

    private void RememberEndLight()
    {
        if (director == null || director.state != PlayState.Playing ||
            playerEye == null || playerEye.StoryLight == null)
            return;

        HasEndLight = true;
        EndLightRadius = playerEye.StoryLight.pointLightOuterRadius;
        EndLightIntensity = playerEye.StoryLight.intensity;
    }
    public static bool AnyPlaying { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        AnyPlaying = false;
    }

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

    public void Play()
    {
        if (!isPlaying)
            StartCoroutine(PlayRoutine());
    }

    public IEnumerator PlayRoutine(Transform holdPoint = null)
    {
        return holdPoint != null ? PlayRoutineInternal(true, holdPoint.position) : PlayRoutineInternal(false, Vector3.zero);
    }

    public IEnumerator PlayRoutineAt(Vector3 holdPosition)
    {
        return PlayRoutineInternal(true, holdPosition);
    }

    private IEnumerator PlayRoutineInternal(bool hold, Vector3 holdPosition)
    {
        if (isPlaying)
            yield break;

        isPlaying = true;
        AnyPlaying = true;
        BeginCutscene();
        AttachButlerWalkAnim();

        // 0. 화면을 바로 까맣게
        Image blackScreen = screenBlackout ? ShowBlackScreen() : null;
        float blackStartedAt = Time.time;

        if (hold)
        {
            yield return MovePlayerTo(holdPosition);
            PinPlayer();
            Player facingPlayer = player != null ? player : FindFirstObjectByType<Player>();
            if (facingPlayer != null && facingPlayer.AnimCompo != null)
                facingPlayer.AnimCompo.Face(holdFacing);
        }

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

        // 2. 컷신 재생 (이때부터 긴박한 BGM)
        if (bgmFromStart != SoundId.None && SoundManager.Instance != null)
            SoundManager.Instance.PlayBGM(bgmFromStart, bgmFade);

        director.time = 0;
        director.Play();
        yield return null;

        while (runningTalkCount > 0 ||
               (director.state == PlayState.Playing && director.time < director.duration))
        {
            RememberEndLight();
            yield return null;
        }

        if (director.state == PlayState.Playing)
            director.Stop();

        FinishCutscene();
    }

    private void FinishCutscene()
    {
        EndCutscene();
        if (lightsOffAfterFinish)
        {
            TurnOffAllLightsAfterCutscene();
            if (removeCandleFromInventory)
                RemoveCandleFromInventory();
        }
        else
            RestoreSceneLights();

        isPlaying = false;
        AnyPlaying = false;

        if (respawnStorageCandle)
        {
            if (storageCandleRespawnDelay > 0f)
                StartCoroutine(RespawnStorageCandleAfterDelay());
            else
                RespawnStorageCandle();
        }

        onFinished?.Invoke();
    }

    // 컷신이 끝난 뒤: 컷신 동안 남겨 둔 불까지 씬의 Light2D 를 전부 끈다 (플레이어 빛은 옵션으로 남김).
    // 끈 불은 turnedOffLights 에 모아 두므로 나중에 RestoreSceneLights 로 다시 켤 수 있다.
    private void TurnOffAllLightsAfterCutscene()
    {
        Light2D eyeLight = playerEye != null ? playerEye.StoryLight : null;
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

        foreach (Light2D sceneLight in FindObjectsByType<Light2D>(FindObjectsSortMode.None))
        {
            if (sceneLight == null || !sceneLight.enabled)
                continue;
            if (keepPlayerLightAfterFinish &&
                (sceneLight == eyeLight ||
                 (playerObject != null && sceneLight.transform.IsChildOf(playerObject.transform))))
                continue;

            if (sceneLight.lightType == Light2D.LightType.Global)
            {
                if (!dimmedGlobalLights.ContainsKey(sceneLight))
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

    // 들고 있던 촛불도 꺼진 것으로 보고 인벤토리에서 하나 뺀다
    private void RemoveCandleFromInventory()
    {
        ItemSlot slot = FindCandleSlot();
        if (slot == null)
            return;

        slot.RemoveOne();
        InventoryManager.instance.RefreshSlotVisuals();
    }

    private ItemSlot FindCandleSlot()
    {
        InventoryManager inventory = InventoryManager.instance;
        if (inventory == null || inventory.itemSlot == null)
            return null;

        foreach (ItemSlot slot in inventory.itemSlot)
        {
            if (slot == null || slot.itemData == null || slot.quantity <= 0)
                continue;

            bool isCandle = candleItem != null
                ? slot.itemData == candleItem
                : !string.IsNullOrWhiteSpace(candleItemName) && slot.itemData.itemName == candleItemName;
            if (isCandle)
                return slot;
        }
        return null;
    }

    private IEnumerator RespawnStorageCandleAfterDelay()
    {
        yield return new WaitForSeconds(storageCandleRespawnDelay);
        RespawnStorageCandle();
    }

    /// <summary>창고 촛불(ItemGiver)을 원래 자리에 다시 놓아 플레이어가 다시 주울 수 있게 한다</summary>
    public void RespawnStorageCandle()
    {
        ItemGiver candle = storageCandle != null ? storageCandle : FindStorageCandle();
        if (candle == null)
        {
            Debug.LogWarning($"집사 사망 컷신: 창고 촛불({StorageCandleObjectName})을 찾지 못해 다시 놓지 못했습니다. Inspector 의 Storage Candle 에 넣어 주세요.", this);
            return;
        }

        candle.gameObject.SetActive(true);
        // ItemGiver 는 남은 개수만 저장·복원하므로, 불러오기와 같은 방법으로 개수를 되돌린다 (세이브에도 그대로 남음)
        candle.RestoreState(JsonUtility.ToJson(new ItemGiverSaveData_JCY { quantity = storageCandleQuantity }));

        if (!relightStorageCandle)
            return;

        foreach (Light2D candleLight in candle.GetComponentsInChildren<Light2D>(true))
        {
            candleLight.enabled = true;
            turnedOffLights.Remove(candleLight);
        }
    }

    private static ItemGiver FindStorageCandle()
    {
        foreach (ItemGiver giver in FindObjectsByType<ItemGiver>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (giver != null && giver.name == StorageCandleObjectName)
                return giver;
        return null;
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
        else if (notification is CutsceneNoteMarker_JCY note)
            StartCoroutine(NoteRoutine(note));
    }

    // 노트를 주고 대답한 뒤, 플레이어가 인벤토리에서 노트를 열었다 닫을 때까지 타임라인을 멈춘다
    private IEnumerator NoteRoutine(CutsceneNoteMarker_JCY marker)
    {
        runningTalkCount++;
        SetTimelineSpeed(0);

        while (talkBusy)
            yield return null;
        talkBusy = true;

        InventoryManager inventory = InventoryManager.instance;
        LetterItemSO_JCY note = marker.note;
        if (note != null && inventory != null && !inventory.HasItem(note))
        {
            if (inventory.AddItem(note, 1) > 0)
                Debug.LogWarning("집사 사망 컷신: 인벤토리가 가득 차서 노트를 넣지 못했습니다.", this);
        }

        TalkManager talkManager = TalkManager.Instance;
        if (talkManager != null && marker.replyLine != null)
        {
            yield return talkManager.ShowTalkRoutine(marker.replyLine, true);
            yield return talkManager.WaitForNextLine(marker.replyHoldTime);
            talkManager.CloseTalk();
        }

        bool canRead = note != null && inventory != null && inventory.HasItem(note) &&
                       FindFirstObjectByType<LetterUI_JCY>(FindObjectsInactive.Include) != null;
        if (canRead)
        {
            while (LetterUI_JCY.CurrentLetter != note)
                yield return null;
            while (LetterUI_JCY.IsOpen)
                yield return null;
            if (marker.waitInventoryClosed)
                while (inventory != null && inventory.IsMenuOpen)
                    yield return null;
        }
        else
            Debug.LogWarning("집사 사망 컷신: 노트를 읽을 수 없어(노트/인벤토리/편지 화면 없음) 기다리지 않고 넘어갑니다.", this);

        talkBusy = false;
        runningTalkCount--;
        if (runningTalkCount == 0)
            SetTimelineSpeed(1);
    }

    private IEnumerator TalkRoutine(CutsceneTalkMarker_JCY talk)
    {
        runningTalkCount++;
        bool paused = talk.pauseTimeline;
        if (paused)
            SetTimelineSpeed(0);

        // 마커 두 개가 한 프레임에 같이 지나가도 대사창을 같이 쓰지 않게 차례로 띄운다
        while (talkBusy)
            yield return null;
        talkBusy = true;

        TalkManager talkManager = TalkManager.Instance;
        if (talkManager != null)
        {
            yield return talkManager.ShowTalkRoutine(talk.line, true);
            yield return talkManager.WaitForNextLine(talk.holdTime);
            talkManager.CloseTalk();
        }

        talkBusy = false;
        runningTalkCount--;
        if (runningTalkCount == 0)
            SetTimelineSpeed(1);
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
            AnyPlaying = false;
        }
        runningTalkCount = 0;
        talkBusy = false;
    }
}

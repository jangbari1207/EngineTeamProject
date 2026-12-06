using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// JsonUtility 기반 세이브 매니저.
/// - Save(slot) : 씬 안의 모든 ISaveable_JCY 상태를 모아서 JSON 파일로 저장
/// - Load(slot) : JSON 파일을 읽어서 (필요하면 저장된 씬으로 이동 후) 각 ISaveable_JCY 에 상태 복원
/// 저장 위치 : Application.persistentDataPath/save_{slot}.json
/// </summary>
public class SaveManager_JCY : MonoSingleton<SaveManager_JCY>
{
    private const int SaveVersion = 1;
    private const string FilePrefix = "save_";
    private const string FileExtension = ".json";

    [Header("설정")]
    [Tooltip("JSON 을 사람이 읽기 좋게 줄바꿈해서 저장")]
    [SerializeField] private bool prettyPrint = true;
    [Tooltip("불러올 때 저장된 씬을 새로 로드한 뒤 복원 (같은 씬이어도 다시 로드 → 처음 상태에서 깨끗하게 복원)\n" +
             "끄면 현재 씬 그대로 값만 덮어씀 (퀘스트로 켜고 끈 오브젝트가 꼬일 수 있음)")]
    [SerializeField] private bool reloadSceneOnLoad = true;

    [Header("자동 저장 / 이어하기")]
    [Tooltip("AutoSave 는 아래 때에만 한다 (시작·씬 로드·종료·사망·일정 시간마다. 세이브창·F5 로는 덮어쓰지 않음).\n" +
             "플레이어가 없는 씬(타이틀/사망 화면)에서는 저장 안 함")]
    [SerializeField] private bool autoSaveOnStart = true;
    [Tooltip("씬을 로드할 때마다 (문으로 이동, 세이브 불러오기 포함) 로드가 끝난 뒤 자동 저장")]
    [SerializeField] private bool autoSaveOnSceneLoad = true;
    [Tooltip("게임(플레이)을 끌 때 자동 저장")]
    [SerializeField] private bool autoSaveOnQuit = true;
    [Tooltip("플레이하는 동안 일정 시간마다 자동 저장 (설정창·세이브창처럼 게임이 멈춘 시간은 세지 않는다)")]
    [SerializeField] private bool autoSaveOnInterval = true;
    [Tooltip("자동 저장 간격 (초). 60 = 1분")]
    [SerializeField, Min(5f)] private float autoSaveIntervalSeconds = 60f;
    [Tooltip("플레이어가 죽는 순간(사망 씬으로 넘어가기 직전) 자동 저장.\n" +
             "이때 플레이어를 잡은 Enemy 도 같이 기록해서, 이 AutoSave 로 이어하면 그 Enemy 를 지운다 (DeathRespawn_JCY)")]
    [SerializeField] private bool autoSaveOnDeath = true;
    [Tooltip("(체력 소진처럼 Enemy 에게 직접 잡히지 않은 사망) 이 거리 안에 있는 Enemy 만 범인으로 본다")]
    [SerializeField, Min(0f)] private float indirectKillerRange = 8f;
    [Tooltip("게임을 켤 때 세이브 파일이 하나라도 있으면 세이브창(시작 모드)을 띄워 이어하기 / 처음부터 를 고르게 한다.\n" +
             "끄면 아래 Auto Load On Start 대로 AutoSave 를 바로 이어한다")]
    [SerializeField] private bool askOnStart = true;
    [Tooltip("(Ask On Start 를 껐을 때) 게임을 켤 때 자동 저장 파일이 있으면 저장된 씬으로 이동 후 끄기 전 상태로 복원")]
    [SerializeField] private bool autoLoadOnStart = true;
    [SerializeField, Min(0)] private int autoSaveSlot = 0;

    [Header("층 이동 (다른 씬으로 넘어갈 때)")]
    [Tooltip("층을 옮길 때 인벤토리 아이템을 새 씬으로 가지고 간다.\n" +
             "씬을 넘기는 코드에서 LoadScene 전에 PrepareSceneChange() 를 불러야 한다 (SceneMoveManager, LadderFor3F)")]
    [SerializeField] private bool carryInventoryOnSceneChange = true;

    [Header("디버그 (F5 저장 / F9 불러오기)")]
    [SerializeField] private bool debugHotkeys = true;
    [Tooltip("AutoSave 슬롯과 같으면 F5 저장은 막힌다 (AutoSave 는 시작·씬 로드·종료 때만)")]
    [SerializeField, Min(0)] private int debugSlot = 1;

    // 마지막으로 불러오거나 저장한 데이터 (id → json). 다른 씬 오브젝트 데이터도 유지된다.
    private readonly Dictionary<string, string> cachedStates = new Dictionary<string, string>();
    private float playTime;
    private Coroutine applyRoutine;
    private Coroutine sceneAutoSaveRoutine;
    // 세이브 불러오기로 씬을 바꾸는 중 (이때는 복원이 끝난 뒤 저장해야 해서 일반 씬 로드 저장을 건너뜀)
    private bool loadInProgress;
    // PrepareSceneChange 로 떠나기 전 인벤토리를 기억해 둠 → 다음 씬이 로드되면 넣어 준다
    private bool carryOverPending;
    private const string InventorySaveId = "Inventory"; // InventoryManager.SaveId

    /// <summary>세이브를 불러와 복원하는 중인지 (복원이 끝나면 false)</summary>
    public bool IsLoading => loadInProgress;

    public float PlayTime => playTime;
    public int AutoSaveSlot => autoSaveSlot;

    /// <summary>게임 시작 창에서 이어하기 / 처음부터 를 아직 안 골랐는지</summary>
    public bool WaitingForStartChoice { get; private set; }

    public static event Action<int> OnSaved;  // 저장 완료 (slot)
    public static event Action<int> OnLoaded; // 불러오기 + 복원 완료 (slot)

    // 게임 실행 후 자동 불러오기는 한 번만 (불러오기로 씬을 다시 로드해도 반복 안 되게)
    private static bool startupLoadHandled;

    // Enter Play Mode 옵션으로 도메인 리로드를 꺼도 플레이마다 초기화되게
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        startupLoadHandled = false;
    }

    protected override void Awake()
    {
        // 씬 이동 후에도 복원해야 하므로 항상 유지
        isDontDestroy = true;
        base.Awake();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoadedForAutoSave;
        EnemyDirector.PlayerCaught += HandlePlayerCaught;
        IOrgansEffects_JCY.OnOrganExhausted += HandleOrganExhausted;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoadedForAutoSave;
        EnemyDirector.PlayerCaught -= HandlePlayerCaught;
        IOrgansEffects_JCY.OnOrganExhausted -= HandleOrganExhausted;
    }

    // ── AutoSave 는 게임 시작 / 씬 로드 / 종료 / 사망 / 일정 시간마다(기본 1분) ──

    // ── 사망 : 사망 씬으로 넘어가기 직전에 지금 상태를 AutoSave 에 저장 ──
    // PlayerHealth.Die 가 LoadScene 을 불러도 현재 씬은 이번 프레임이 끝날 때까지 남아 있어서 여기서 저장할 수 있다.

    // 한 번 죽으면 같은 씬에서 또 저장하지 않음 (잡힘 + 체력 소진이 겹쳐도 한 번만). 다음 씬 로드 때 풀림
    private bool deathSaved;

    // 주기 자동 저장용 (플레이한 시간)
    private float intervalTimer;

    private void HandlePlayerCaught()
    {
        SaveOnDeath("사망(잡힘)", float.PositiveInfinity);
    }

    private void HandleOrganExhausted(IOrgansEffects_JCY cause)
    {
        // 기력이 0 인 채로 저장하면 이어하자마자 또 죽으므로, 이 사망만 기력을 가득 채워서 저장한다
        SaveOnDeath("사망(체력 소진)", indirectKillerRange, true);
    }

    /// <summary>
    /// 되돌릴 수 없는 사망 함정(예: 앰플을 그냥 여는 것) 을 실행하기 "직전" 에 부른다.
    /// 지금 상태를 AutoSave 에 저장해 두고, 이 씬에서는 죽는 순간의 사망 저장을 막는다
    /// → 죽은 뒤 이어하기를 하면 함정을 건드리기 전 상태로 돌아간다. (씬을 다시 로드하면 풀림)
    /// </summary>
    public void SaveBeforeDeathTrap(string reason)
    {
        if (!autoSaveOnDeath || deathSaved || loadInProgress || WaitingForStartChoice)
            return;
        if (Instance != this)
            return;

        // 이 시점엔 아직 아무도 플레이어를 잡지 않았으므로 지난 범인 기록은 지운다
        cachedStates.Remove(DeathRespawn_JCY.SaveId);
        AutoSave(reason);
        deathSaved = true;
    }

    private void SaveOnDeath(string reason, float killerRange, bool refillStamina = false)
    {
        if (!autoSaveOnDeath || deathSaved || loadInProgress || WaitingForStartChoice)
            return;
        if (Instance != this)
            return;
        if (GameObject.FindGameObjectWithTag("Player") == null)
            return;

        deathSaved = true;

        // 저장되는 기력(장기 상태에 같이 들어감)을 먼저 채운다. 이 값이 AutoSave 에 그대로 기록된다
        if (refillStamina)
            IOrgansEffects_JCY.ResetSharedStamina();

        // 플레이어를 잡은 Enemy 를 AutoSave 에 같이 넣는다 (이어하면 그 Enemy 를 지움)
        try
        {
            string killer = DeathRespawn_JCY.CaptureKiller(killerRange);
            if (killer != null)
                cachedStates[DeathRespawn_JCY.SaveId] = killer;
            else
                cachedStates.Remove(DeathRespawn_JCY.SaveId);
        }
        catch (Exception e)
        {
            cachedStates.Remove(DeathRespawn_JCY.SaveId);
            Debug.LogError($"[SaveManager_JCY] 플레이어를 잡은 Enemy 기록 실패 : {e}");
        }

        AutoSave(reason);
    }

    // 불러오기로 되살아난 직후, 기록된 범인 Enemy 를 지운다 (한 번만 — 이어서 저장하는 AutoSave 에는 남지 않음)
    private void RemoveDeathKiller()
    {
        if (!cachedStates.TryGetValue(DeathRespawn_JCY.SaveId, out string killerJson))
            return;

        cachedStates.Remove(DeathRespawn_JCY.SaveId);
        try
        {
            DeathRespawn_JCY.RemoveKiller(killerJson);
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager_JCY] 플레이어를 잡은 Enemy 제거 실패 : {e}");
        }
    }

    private void Start()
    {
        if (startupLoadHandled)
            return;
        startupLoadHandled = true;

        // 타이틀처럼 플레이어가 없는 씬에서는 아무것도 띄우지 않는다
        // (타이틀의 Play 는 새 게임, Continue 는 SaveMenuUI_JCY.OpenTitleLoadMenu 로 파일을 고른다)
        if (loadInProgress || GameObject.FindGameObjectWithTag("Player") == null)
            return;

        // 세이브 파일이 하나라도 있으면 이어하기 / 처음부터 를 물어본다 (고를 때까지 자동 저장 안 함)
        if (askOnStart && HasAnySaveFile())
        {
            Debug.Log("[SaveManager_JCY] 세이브 파일이 있어 시작 창을 띄웁니다 (이어하기 / 처음부터)");
            WaitingForStartChoice = true;
            SaveMenuUI_JCY.OpenStartMenu();
            return;
        }

        if (autoLoadOnStart && HasSave(autoSaveSlot))
        {
            Debug.Log($"[SaveManager_JCY] 자동 이어하기 (slot {autoSaveSlot})");
            // 방금 켠 씬은 이미 처음 상태라서, 저장된 씬과 같으면 다시 로드하지 않고 바로 복원
            // (복원이 끝나면 ApplyNextFrame 에서 시작 자동 저장)
            if (Load(autoSaveSlot, false))
                return;
        }

        // 이어할 세이브가 없으면 오브젝트 초기화가 끝난 다음 프레임에 시작 상태를 저장
        startupAutoSaveDone = true;
        if (autoSaveOnStart)
            StartSceneAutoSave("게임 시작");
    }

    private void HandleSceneLoadedForAutoSave(Scene scene, LoadSceneMode mode)
    {
        deathSaved = false;

        // 게임을 켰을 때의 첫 씬은 Start 에서, 세이브 불러오기는 복원이 끝난 뒤에 따로 저장한다
        if (!startupLoadHandled || loadInProgress || mode == LoadSceneMode.Additive)
            return;
        if (Instance != this)
            return;

        bool carry = carryOverPending;
        carryOverPending = false;
        if (!carry && !autoSaveOnSceneLoad)
            return;

        // 인벤토리를 먼저 넣고 나서 저장해야 AutoSave 에 빈 인벤토리가 들어가지 않는다
        StartSceneAutoSave("씬 로드", carry, autoSaveOnSceneLoad);
    }

    private void StartSceneAutoSave(string reason, bool carryInventory = false, bool save = true)
    {
        if (sceneAutoSaveRoutine != null)
            StopCoroutine(sceneAutoSaveRoutine);
        sceneAutoSaveRoutine = StartCoroutine(AutoSaveNextFrame(reason, carryInventory, save));
    }

    // 새 씬 오브젝트들의 Awake/Start 가 끝난 뒤에 넣고 저장해야 처음 상태가 제대로 들어간다
    private IEnumerator AutoSaveNextFrame(string reason, bool carryInventory, bool save)
    {
        yield return null;
        sceneAutoSaveRoutine = null;

        if (carryInventory)
            RestoreCarriedInventory();
        if (save)
            AutoSave(reason);
    }

    // ── 층 이동 때 아이템 유지 ──

    /// <summary>
    /// 다른 씬으로 넘어가기 직전에 부른다 (LoadScene 바로 전).
    /// 지금 씬 상태를 기억해 두고, 다음 씬이 로드되면 인벤토리 아이템을 그대로 넣어 준다.
    /// </summary>
    public void PrepareSceneChange()
    {
        // 타이틀(플레이어가 없는 씬)에서 [Play] 로 넘어가면 새 게임: 이전 데이터 없이 처음 상태로 시작
        if (GameObject.FindGameObjectWithTag("Player") == null)
        {
            BeginNewGameFromTitle();
            return;
        }

        // 층 이동은 이미 플레이 중이라는 뜻. 층 씬에서 바로 플레이하면 SaveManager 가 이 순간 처음 만들어지는데,
        // 그대로 두면 '게임 시작' 처리로 여겨 새 씬에 아이템을 안 넣거나 시작 창을 띄운다
        startupLoadHandled = true;
        startupAutoSaveDone = true;

        try
        {
            CaptureSceneToCache();
            carryOverPending = carryInventoryOnSceneChange;
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager_JCY] 씬 이동 전 상태 기억 실패 : {e}");
        }
    }

    private void RestoreCarriedInventory()
    {
        InventoryManager inventory = InventoryManager.instance;
        if (inventory == null)
            return; // 사망 화면처럼 인벤토리가 없는 씬 (기억한 아이템은 캐시에 그대로 남는다)

        if (!cachedStates.TryGetValue(InventorySaveId, out string json) || string.IsNullOrEmpty(json))
            return;

        try
        {
            InventorySaveData_JCY data = JsonUtility.FromJson<InventorySaveData_JCY>(json);
            // 바닥에 버린 아이템은 이전 층 자리라서 새 층에는 만들지 않는다 (가진 아이템만)
            data.droppedItems = new List<DroppedItemSaveData_JCY>();
            ((ISaveable_JCY)inventory).RestoreState(JsonUtility.ToJson(data));
            Debug.Log($"[SaveManager_JCY] 층 이동: 인벤토리 아이템 {data.items?.Count ?? 0}칸 유지");
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager_JCY] 층 이동 후 인벤토리 넣기 실패 : {e}");
        }
    }

    // ── 시작 창 (SaveMenuUI_JCY 시작 모드) 에서 고른 결과 ──

    /// <summary>시작 창에서 파일을 골랐을 때: 그 세이브로 이어하기</summary>
    public bool ContinueFromStart(int slot)
    {
        WaitingForStartChoice = false;
        // 방금 켠 씬은 처음 상태라서, 저장된 씬과 같으면 다시 로드하지 않고 바로 복원
        if (Load(slot, false))
            return true;

        WaitingForStartChoice = true;
        return false;
    }

    /// <summary>시작 창에서 [처음부터] 를 골랐을 때: 지금 씬 그대로 새로 시작하고 시작 상태를 AutoSave 에 저장</summary>
    public void StartNewGame()
    {
        WaitingForStartChoice = false;
        ClearCache();
        startupAutoSaveDone = true;
        Time.timeScale = 1f;
        if (autoSaveOnStart)
            StartSceneAutoSave("게임 시작 (처음부터)");
    }

    /// <summary>
    /// 타이틀에서 [Play] 를 눌러 새 게임을 시작할 때 (씬을 넘기기 직전).
    /// 불러온 데이터·아이템을 비우고, 다음 씬에서 시작 창을 띄우지 않는다.
    /// 다음 씬이 로드되면 처음 상태가 AutoSave 에 저장된다.
    /// </summary>
    public void BeginNewGameFromTitle()
    {
        startupLoadHandled = true;
        startupAutoSaveDone = true;
        WaitingForStartChoice = false;
        carryOverPending = false;
        ClearCache();
        Time.timeScale = 1f;
        Debug.Log("[SaveManager_JCY] 타이틀에서 새 게임 시작");
    }

    /// <summary>
    /// 타이틀의 [Continue] 세이브창에서 파일을 골랐을 때: 저장된 씬으로 이동해서
    /// 플레이어 위치·아이템·문 상태 등을 그대로 복원한다.
    /// </summary>
    public bool ContinueFromTitle(int slot)
    {
        startupLoadHandled = true;
        WaitingForStartChoice = false;
        carryOverPending = false;
        return Load(slot, true);
    }

    /// <summary>save_*.json 이 하나라도 있는지</summary>
    public bool HasAnySaveFile()
    {
        try
        {
            return Directory.Exists(Application.persistentDataPath) &&
                   Directory.GetFiles(Application.persistentDataPath, FilePrefix + "*" + FileExtension).Length > 0;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SaveManager_JCY] 세이브 폴더 확인 실패 : {e.Message}");
            return false;
        }
    }

    protected override void OnApplicationQuit()
    {
        // 시작 창에서 아직 안 골랐으면 처음 상태로 AutoSave 를 덮어쓰지 않는다
        if (autoSaveOnQuit && !WaitingForStartChoice)
            AutoSave("종료");
        base.OnApplicationQuit();
    }

    private void AutoSave(string reason)
    {
        if (GameObject.FindGameObjectWithTag("Player") == null)
        {
            Debug.Log($"[SaveManager_JCY] {reason} 자동 저장 건너뜀: 현재 씬에 플레이어가 없음");
            return;
        }

        Debug.Log($"[SaveManager_JCY] {reason} 자동 저장");
        intervalTimer = 0f;
        Save(autoSaveSlot);
    }

    // 플레이하는 동안 autoSaveIntervalSeconds 마다 AutoSave (게임이 멈춰 있는 동안은 세지 않음)
    private void UpdateIntervalAutoSave()
    {
        if (!autoSaveOnInterval || !startupLoadHandled || loadInProgress || WaitingForStartChoice || deathSaved)
        {
            intervalTimer = 0f;
            return;
        }

        // 설정창·세이브창·대화 등으로 시간이 멈춘 동안에는 세지 않는다
        if (Time.timeScale <= 0f || SaveMenuUI_JCY.IsOpen)
            return;

        intervalTimer += Time.deltaTime;
        if (intervalTimer < autoSaveIntervalSeconds)
            return;

        // 새 씬을 막 열었거나 플레이어가 없는 씬(타이틀·사망 화면)이면 조용히 다음 기회로
        if (sceneAutoSaveRoutine != null || GameObject.FindGameObjectWithTag("Player") == null)
        {
            intervalTimer = 0f;
            return;
        }

        AutoSave("주기");
    }

    private void Update()
    {
        playTime += Time.unscaledDeltaTime;
        UpdateIntervalAutoSave();

        if (!debugHotkeys || Keyboard.current == null)
            return;

        if (Keyboard.current.f5Key.wasPressedThisFrame)
        {
            if (debugSlot == autoSaveSlot)
                Debug.LogWarning($"[SaveManager_JCY] F5 저장 건너뜀: slot {debugSlot} 은 AutoSave 칸이라 시작·씬 로드·종료 때만 저장됩니다. Debug Slot 을 바꿔 주세요.");
            else
                Save(debugSlot);
        }

        if (Keyboard.current.f9Key.wasPressedThisFrame)
            Load(debugSlot);
    }

    protected override void OnDestroy()
    {
        SceneManager.sceneLoaded -= HandleSceneLoadedForLoad;
        base.OnDestroy();
    }

    // ───────────────────────── 저장 ─────────────────────────

    public bool Save(int slot = 0)
    {
        // 1) 현재 씬의 ISaveable_JCY 상태를 캐시에 덮어쓰기 (다른 씬 데이터는 그대로 유지)
        CaptureSceneToCache();

        // 2) 루트 구조체 만들기
        Scene activeScene = SceneManager.GetActiveScene();
        SaveData_JCY data = new SaveData_JCY
        {
            version = SaveVersion,
            sceneIndex = activeScene.buildIndex,
            sceneName = activeScene.name,
            savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            playTime = playTime,
            entries = new List<SaveEntry_JCY>(cachedStates.Count)
        };

        foreach (KeyValuePair<string, string> pair in cachedStates)
            data.entries.Add(new SaveEntry_JCY { id = pair.Key, json = pair.Value });

        // 3) 파일로 쓰기 (임시 파일에 먼저 쓰고 교체 → 쓰다가 꺼져도 기존 세이브 보존)
        string path = GetSavePath(slot);
        string tempPath = path + ".tmp";
        try
        {
            string json = JsonUtility.ToJson(data, prettyPrint);
            File.WriteAllText(tempPath, json);
            if (File.Exists(path))
                File.Delete(path);
            File.Move(tempPath, path);
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager_JCY] 저장 실패 (slot {slot}) : {e}");
            return false;
        }

        Debug.Log($"[SaveManager_JCY] 저장 완료 (slot {slot}, {data.entries.Count}개) → {path}");
        OnSaved?.Invoke(slot);
        return true;
    }

    /// <summary>현재 씬에 있는 ISaveable_JCY 상태만 캐시에 기록 (파일은 안 씀)</summary>
    public void CaptureSceneToCache()
    {
        HashSet<string> usedIds = new HashSet<string>();

        foreach (ISaveable_JCY saveable in FindSaveables())
        {
            string id = saveable.SaveId;
            if (id == null)
                continue; // 저장 안 하는 오브젝트 (런타임 생성 등)

            if (id.Length == 0)
            {
                Debug.LogWarning($"[SaveManager_JCY] SaveId 가 비어 있어 저장에서 제외 (Tools > Save JCY > SaveId 중복 정리): {saveable}", saveable as UnityEngine.Object);
                continue;
            }

            if (!usedIds.Add(id))
            {
                Debug.LogWarning($"[SaveManager_JCY] SaveId 중복 '{id}' → 나중 것은 제외: {saveable}", saveable as UnityEngine.Object);
                continue;
            }

            try
            {
                cachedStates[id] = saveable.CaptureState();
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager_JCY] '{id}' CaptureState 실패 : {e}", saveable as UnityEngine.Object);
            }
        }
    }

    // ───────────────────────── 불러오기 ─────────────────────────

    public bool Load(int slot = 0)
    {
        return Load(slot, reloadSceneOnLoad);
    }

    /// <param name="reloadSameScene">저장된 씬이 지금 씬과 같을 때도 다시 로드할지</param>
    /// <returns>불러오기를 시작했으면 true. 파일이 없거나 깨졌거나 도중에 예외가 나면 false</returns>
    public bool Load(int slot, bool reloadSameScene)
    {
        try
        {
            return LoadInternal(slot, reloadSameScene);
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager_JCY] 불러오기 실패 (slot {slot}) : {e}");
            // 반쯤 진행된 상태가 남지 않게 되돌린다
            SceneManager.sceneLoaded -= HandleSceneLoadedForLoad;
            loadInProgress = false;
            return false;
        }
    }

    private bool LoadInternal(int slot, bool reloadSameScene)
    {
        if (!TryReadSaveFile(slot, out SaveData_JCY data))
            return false;

        if (data.version != SaveVersion)
            Debug.LogWarning($"[SaveManager_JCY] 세이브 버전이 다름 (파일 {data.version} / 현재 {SaveVersion})");

        // 어느 씬으로 갈지 먼저 결정 (갈 수 없으면 아무것도 바꾸지 않고 중단)
        Scene activeScene = SceneManager.GetActiveScene();
        bool sameScene = string.IsNullOrEmpty(data.sceneName) || data.sceneName == activeScene.name;
        bool canLoadScene = TryGetSceneToLoad(data, out int loadIndex, out string loadName);

        if (!sameScene && !canLoadScene)
        {
            Debug.LogWarning($"[SaveManager_JCY] 저장된 씬 '{data.sceneName}'(번호 {data.sceneIndex}) 이 Build Settings 에 없어 불러올 수 없습니다. " +
                             "File > Build Profiles 의 Scene List 에 추가해 주세요.");
            return false;
        }

        // 새 값을 먼저 다 모은 뒤에 바꿔 넣는다 (도중에 예외가 나도 지금 캐시는 그대로)
        Dictionary<string, string> loadedStates = new Dictionary<string, string>();
        if (data.entries != null)
        {
            foreach (SaveEntry_JCY entry in data.entries)
            {
                if (!string.IsNullOrEmpty(entry.id))
                    loadedStates[entry.id] = entry.json;
            }
        }

        cachedStates.Clear();
        foreach (KeyValuePair<string, string> pair in loadedStates)
            cachedStates[pair.Key] = pair.Value;
        playTime = data.playTime;

        // 인벤토리 / UI 가 열린 채로 불러오면 timeScale 0 이 남을 수 있음
        Time.timeScale = 1f;

        bool needLoad = !sameScene || (reloadSameScene && canLoadScene);

        // 다른 씬 로드 자동 저장이 대기 중이면 불러온 상태를 덮어쓰지 않게 취소
        if (sceneAutoSaveRoutine != null)
        {
            StopCoroutine(sceneAutoSaveRoutine);
            sceneAutoSaveRoutine = null;
        }
        loadInProgress = true;
        // 세이브를 불러오면 세이브 안의 인벤토리가 맞으므로 층 이동 때 기억한 것은 버린다
        carryOverPending = false;

        if (needLoad)
        {
            pendingLoadSlot = slot;
            SceneManager.sceneLoaded -= HandleSceneLoadedForLoad;
            SceneManager.sceneLoaded += HandleSceneLoadedForLoad;
            if (loadIndex >= 0)
                SceneManager.LoadScene(loadIndex);
            else
                SceneManager.LoadScene(loadName);
            return true;
        }

        if (reloadSameScene && !canLoadScene)
            Debug.LogWarning($"[SaveManager_JCY] 씬 '{activeScene.name}' 이 Build Settings 에 없어 다시 로드하지 않고 현재 씬에 바로 적용합니다.");

        StartApply(slot);
        return true;
    }

    // 씬 번호로 먼저 찾고, 씬 순서가 바뀌어서 번호의 씬 이름이 다르면 이름으로 찾는다
    private static bool TryGetSceneToLoad(SaveData_JCY data, out int index, out string sceneName)
    {
        index = -1;
        sceneName = data.sceneName;

        if (data.sceneIndex >= 0 && data.sceneIndex < SceneManager.sceneCountInBuildSettings)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(data.sceneIndex);
            if (string.IsNullOrEmpty(data.sceneName) || Path.GetFileNameWithoutExtension(path) == data.sceneName)
            {
                index = data.sceneIndex;
                return true;
            }
        }

        return !string.IsNullOrEmpty(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName);
    }

    private int pendingLoadSlot;

    private void HandleSceneLoadedForLoad(Scene scene, LoadSceneMode mode)
    {
        SceneManager.sceneLoaded -= HandleSceneLoadedForLoad;
        try
        {
            StartApply(pendingLoadSlot);
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager_JCY] 씬 로드 후 복원 시작 실패 (slot {pendingLoadSlot}) : {e}");
            loadInProgress = false;
        }
    }

    private void StartApply(int slot)
    {
        if (applyRoutine != null)
            StopCoroutine(applyRoutine);
        applyRoutine = StartCoroutine(ApplyNextFrame(slot));
    }

    // 오브젝트들의 Awake/Start 가 끝난 뒤에 복원해야 초기화 코드가 값을 덮어쓰지 않는다
    private IEnumerator ApplyNextFrame(int slot)
    {
        yield return null;

        bool restored = false;
        try
        {
            ApplyCachedStates();
            restored = true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager_JCY] 불러온 상태 복원 실패 (slot {slot}) : {e}");
        }
        finally
        {
            applyRoutine = null;
            loadInProgress = false;
        }

        if (!restored)
            yield break;

        Debug.Log($"[SaveManager_JCY] 불러오기 완료 (slot {slot})");
        RemoveDeathKiller();
        try
        {
            OnLoaded?.Invoke(slot);
        }
        catch (Exception e)
        {
            // 불러오기를 기다리던 다른 스크립트에서 난 오류 (불러오기 자체는 끝났음)
            Debug.LogError($"[SaveManager_JCY] OnLoaded 처리 중 오류 (slot {slot}) : {e}");
        }

        // 불러오기도 씬 로드라서 복원이 끝난 지금 상태를 AutoSave 에 기록 (게임 시작 때 이어하기도 여기서 저장)
        bool fromStartup = slot == autoSaveSlot && !startupAutoSaveDone;
        startupAutoSaveDone = true;
        if (fromStartup ? autoSaveOnStart : autoSaveOnSceneLoad)
            AutoSave(fromStartup ? "게임 시작" : "씬 로드(불러오기)");
    }

    private bool startupAutoSaveDone;

    /// <summary>캐시에 있는 값을 현재 씬의 ISaveable_JCY 들에게 RestoreOrder 순서대로 적용</summary>
    public void ApplyCachedStates()
    {
        List<ISaveable_JCY> saveables = FindSaveables();
        // List.Sort 는 순서가 안정적이지 않아서 원래 순서를 같이 비교
        List<KeyValuePair<int, ISaveable_JCY>> ordered = new List<KeyValuePair<int, ISaveable_JCY>>(saveables.Count);
        for (int i = 0; i < saveables.Count; i++)
            ordered.Add(new KeyValuePair<int, ISaveable_JCY>(i, saveables[i]));
        ordered.Sort((a, b) =>
        {
            int order = a.Value.RestoreOrder.CompareTo(b.Value.RestoreOrder);
            return order != 0 ? order : a.Key.CompareTo(b.Key);
        });

        foreach (KeyValuePair<int, ISaveable_JCY> pair in ordered)
        {
            ISaveable_JCY saveable = pair.Value;
            string id = saveable.SaveId;
            if (string.IsNullOrEmpty(id) || !cachedStates.TryGetValue(id, out string json))
                continue;

            try
            {
                saveable.RestoreState(json);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager_JCY] '{id}' RestoreState 실패 : {e}", saveable as UnityEngine.Object);
            }
        }
    }

    /// <summary>나중에 생성되는 오브젝트가 스스로 자기 데이터를 가져갈 때 사용</summary>
    public bool TryGetState(string id, out string json)
    {
        return cachedStates.TryGetValue(id, out json);
    }

    public bool TryGetState<T>(string id, out T data)
    {
        data = default;
        if (!cachedStates.TryGetValue(id, out string json) || string.IsNullOrEmpty(json))
            return false;

        try
        {
            data = JsonUtility.FromJson<T>(json);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager_JCY] '{id}' 데이터 변환 실패 : {e}");
            return false;
        }
    }

    // ───────────────────────── 파일 관리 ─────────────────────────

    public string GetSavePath(int slot)
    {
        return Path.Combine(Application.persistentDataPath, $"{FilePrefix}{slot}{FileExtension}");
    }

    public bool HasSave(int slot = 0)
    {
        return File.Exists(GetSavePath(slot));
    }

    public void DeleteSave(int slot = 0)
    {
        string path = GetSavePath(slot);
        if (File.Exists(path))
        {
            File.Delete(path);
            Debug.Log($"[SaveManager_JCY] 세이브 삭제 (slot {slot})");
        }
    }

    /// <summary>슬롯 UI 등에서 씬 이름 / 저장 시각 / 플레이 시간만 보고 싶을 때</summary>
    public bool TryGetSaveInfo(int slot, out SaveData_JCY info)
    {
        return TryReadSaveFile(slot, out info);
    }

    /// <summary>새 게임 시작할 때 이전에 불러온 데이터 비우기</summary>
    public void ClearCache()
    {
        cachedStates.Clear();
        playTime = 0f;
    }

    private bool TryReadSaveFile(int slot, out SaveData_JCY data)
    {
        data = default;
        string path = GetSavePath(slot);

        if (!File.Exists(path))
        {
            Debug.LogWarning($"[SaveManager_JCY] 세이브 파일 없음 (slot {slot}) : {path}");
            return false;
        }

        try
        {
            string json = File.ReadAllText(path);
            data = JsonUtility.FromJson<SaveData_JCY>(json);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager_JCY] 세이브 파일 읽기 실패 (slot {slot}) : {e}");
            return false;
        }
    }

    private static List<ISaveable_JCY> FindSaveables()
    {
        // 플레이어 위치 저장 컴포넌트는 씬마다 직접 붙이지 않아도 되게 자동으로 붙인다
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null && !player.TryGetComponent(out PlayerSaveable_JCY _))
            player.AddComponent<PlayerSaveable_JCY>();

        List<ISaveable_JCY> result = new List<ISaveable_JCY>();
        MonoBehaviour[] behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (MonoBehaviour behaviour in behaviours)
        {
            if (behaviour is ISaveable_JCY saveable)
                result.Add(saveable);
        }
        return result;
    }
}

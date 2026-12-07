using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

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

    private readonly Dictionary<string, string> cachedStates = new Dictionary<string, string>();
    private float playTime;
    private Coroutine applyRoutine;
    private Coroutine sceneAutoSaveRoutine;
    private bool loadInProgress;
    private bool carryOverPending;
    private const string InventorySaveId = "Inventory";

    public bool IsLoading => loadInProgress;

    public float PlayTime => playTime;
    public int AutoSaveSlot => autoSaveSlot;

    public bool WaitingForStartChoice { get; private set; }

    public static event Action<int> OnSaved;
    public static event Action<int> OnLoaded;

    private static bool startupLoadHandled;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        startupLoadHandled = false;
    }

    protected override void Awake()
    {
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

    private bool deathSaved;

    private float intervalTimer;

    private void HandlePlayerCaught()
    {
        SaveOnDeath("사망(잡힘)", float.PositiveInfinity);
    }

    private void HandleOrganExhausted(IOrgansEffects_JCY cause)
    {
        SaveOnDeath("사망(체력 소진)", indirectKillerRange, true);
    }

    public void SaveBeforeDeathTrap(string reason)
    {
        if (!autoSaveOnDeath || deathSaved || loadInProgress || WaitingForStartChoice)
            return;
        if (Instance != this)
            return;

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

        if (refillStamina)
            IOrgansEffects_JCY.ResetSharedStamina();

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

        if (loadInProgress || GameObject.FindGameObjectWithTag("Player") == null)
            return;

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
            if (Load(autoSaveSlot, false))
                return;
        }

        startupAutoSaveDone = true;
        if (autoSaveOnStart)
            StartSceneAutoSave("게임 시작");
    }

    private void HandleSceneLoadedForAutoSave(Scene scene, LoadSceneMode mode)
    {
        deathSaved = false;

        if (!startupLoadHandled || loadInProgress || mode == LoadSceneMode.Additive)
            return;
        if (Instance != this)
            return;

        bool carry = carryOverPending;
        carryOverPending = false;
        if (!carry && !autoSaveOnSceneLoad)
            return;

        StartSceneAutoSave("씬 로드", carry, autoSaveOnSceneLoad);
    }

    private void StartSceneAutoSave(string reason, bool carryInventory = false, bool save = true)
    {
        if (sceneAutoSaveRoutine != null)
            StopCoroutine(sceneAutoSaveRoutine);
        sceneAutoSaveRoutine = StartCoroutine(AutoSaveNextFrame(reason, carryInventory, save));
    }

    private IEnumerator AutoSaveNextFrame(string reason, bool carryInventory, bool save)
    {
        yield return null;
        sceneAutoSaveRoutine = null;

        if (carryInventory)
            RestoreCarriedInventory();
        if (save)
            AutoSave(reason);
    }

    public void PrepareSceneChange()
    {
        if (GameObject.FindGameObjectWithTag("Player") == null)
        {
            BeginNewGameFromTitle();
            return;
        }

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
            return;

        if (!cachedStates.TryGetValue(InventorySaveId, out string json) || string.IsNullOrEmpty(json))
            return;

        try
        {
            InventorySaveData_JCY data = JsonUtility.FromJson<InventorySaveData_JCY>(json);
            data.droppedItems = new List<DroppedItemSaveData_JCY>();
            ((ISaveable_JCY)inventory).RestoreState(JsonUtility.ToJson(data));
            Debug.Log($"[SaveManager_JCY] 층 이동: 인벤토리 아이템 {data.items?.Count ?? 0}칸 유지");
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager_JCY] 층 이동 후 인벤토리 넣기 실패 : {e}");
        }
    }

    public bool ContinueFromStart(int slot)
    {
        WaitingForStartChoice = false;
        if (Load(slot, false))
            return true;

        WaitingForStartChoice = true;
        return false;
    }

    public void StartNewGame()
    {
        WaitingForStartChoice = false;
        ClearCache();
        startupAutoSaveDone = true;
        Time.timeScale = 1f;
        if (autoSaveOnStart)
            StartSceneAutoSave("게임 시작 (처음부터)");
    }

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

    public bool ContinueFromTitle(int slot)
    {
        startupLoadHandled = true;
        WaitingForStartChoice = false;
        carryOverPending = false;
        return Load(slot, true);
    }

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

    private void UpdateIntervalAutoSave()
    {
        if (!autoSaveOnInterval || !startupLoadHandled || loadInProgress || WaitingForStartChoice || deathSaved)
        {
            intervalTimer = 0f;
            return;
        }

        if (Time.timeScale <= 0f || SaveMenuUI_JCY.IsOpen)
            return;

        intervalTimer += Time.deltaTime;
        if (intervalTimer < autoSaveIntervalSeconds)
            return;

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

    public bool Save(int slot = 0)
    {
        CaptureSceneToCache();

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

    public void CaptureSceneToCache()
    {
        HashSet<string> usedIds = new HashSet<string>();

        foreach (KeyValuePair<ISaveable_JCY, string> entry in GetEffectiveIds(FindSaveables()))
        {
            ISaveable_JCY saveable = entry.Key;
            string id = entry.Value;
            if (!usedIds.Add(id))
                continue;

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

    public bool Load(int slot = 0)
    {
        return Load(slot, reloadSceneOnLoad);
    }

    public bool Load(int slot, bool reloadSameScene)
    {
        try
        {
            return LoadInternal(slot, reloadSameScene);
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager_JCY] 불러오기 실패 (slot {slot}) : {e}");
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

        Scene activeScene = SceneManager.GetActiveScene();
        bool sameScene = string.IsNullOrEmpty(data.sceneName) || data.sceneName == activeScene.name;
        bool canLoadScene = TryGetSceneToLoad(data, out int loadIndex, out string loadName);

        if (!sameScene && !canLoadScene)
        {
            Debug.LogWarning($"[SaveManager_JCY] 저장된 씬 '{data.sceneName}'(번호 {data.sceneIndex}) 이 Build Settings 에 없어 불러올 수 없습니다. " +
                             "File > Build Profiles 의 Scene List 에 추가해 주세요.");
            return false;
        }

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

        Time.timeScale = 1f;

        bool needLoad = !sameScene || (reloadSameScene && canLoadScene);

        if (sceneAutoSaveRoutine != null)
        {
            StopCoroutine(sceneAutoSaveRoutine);
            sceneAutoSaveRoutine = null;
        }
        loadInProgress = true;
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
            Debug.LogError($"[SaveManager_JCY] OnLoaded 처리 중 오류 (slot {slot}) : {e}");
        }

        bool fromStartup = slot == autoSaveSlot && !startupAutoSaveDone;
        startupAutoSaveDone = true;
        if (fromStartup ? autoSaveOnStart : autoSaveOnSceneLoad)
            AutoSave(fromStartup ? "게임 시작" : "씬 로드(불러오기)");
    }

    private bool startupAutoSaveDone;

    public void ApplyCachedStates()
    {
        List<ISaveable_JCY> saveables = FindSaveables();
        List<KeyValuePair<int, ISaveable_JCY>> ordered = new List<KeyValuePair<int, ISaveable_JCY>>(saveables.Count);
        for (int i = 0; i < saveables.Count; i++)
            ordered.Add(new KeyValuePair<int, ISaveable_JCY>(i, saveables[i]));
        ordered.Sort((a, b) =>
        {
            int order = a.Value.RestoreOrder.CompareTo(b.Value.RestoreOrder);
            return order != 0 ? order : a.Key.CompareTo(b.Key);
        });

        Dictionary<ISaveable_JCY, string> effectiveIds = GetEffectiveIds(saveables);
        foreach (KeyValuePair<int, ISaveable_JCY> pair in ordered)
        {
            ISaveable_JCY saveable = pair.Value;
            if (!effectiveIds.TryGetValue(saveable, out string id) || !cachedStates.TryGetValue(id, out string json))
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

    public bool TryGetSaveInfo(int slot, out SaveData_JCY info)
    {
        return TryReadSaveFile(slot, out info);
    }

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

    private static Dictionary<ISaveable_JCY, string> GetEffectiveIds(List<ISaveable_JCY> saveables)
    {
        Dictionary<string, int> counts = new Dictionary<string, int>();
        foreach (ISaveable_JCY s in saveables)
        {
            string id = s.SaveId;
            if (string.IsNullOrEmpty(id)) continue;
            counts.TryGetValue(id, out int c);
            counts[id] = c + 1;
        }

        Dictionary<ISaveable_JCY, string> result = new Dictionary<ISaveable_JCY, string>();
        foreach (ISaveable_JCY s in saveables)
        {
            string id = s.SaveId;
            if (id == null)
                continue;

            bool needAuto = id.Length == 0 || counts[id] > 1;
            if (needAuto)
            {
                string auto = MakePathId(s);
                if (auto == null)
                    continue;
                id = auto;
            }
            result[s] = id;
        }
        return result;
    }

    private static string MakePathId(ISaveable_JCY saveable)
    {
        Component comp = saveable as Component;
        if (comp == null)
            return null;

        System.Text.StringBuilder path = new System.Text.StringBuilder();
        for (Transform t = comp.transform; t != null; t = t.parent)
            path.Insert(0, "/" + t.name + "[" + t.GetSiblingIndex() + "]");

        Component[] same = comp.GetComponents(comp.GetType());
        int index = Array.IndexOf(same, comp);

        return "auto:" + comp.gameObject.scene.name + path + "#" + comp.GetType().Name + index;
    }

    private static List<ISaveable_JCY> FindSaveables()
    {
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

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

    [Header("디버그 (F5 저장 / F9 불러오기)")]
    [SerializeField] private bool debugHotkeys = true;
    [SerializeField, Min(0)] private int debugSlot = 0;

    // 마지막으로 불러오거나 저장한 데이터 (id → json). 다른 씬 오브젝트 데이터도 유지된다.
    private readonly Dictionary<string, string> cachedStates = new Dictionary<string, string>();
    private float playTime;
    private Coroutine applyRoutine;

    public float PlayTime => playTime;

    public static event Action<int> OnSaved;  // 저장 완료 (slot)
    public static event Action<int> OnLoaded; // 불러오기 + 복원 완료 (slot)

    protected override void Awake()
    {
        // 씬 이동 후에도 복원해야 하므로 항상 유지
        isDontDestroy = true;
        base.Awake();
    }

    private void Update()
    {
        playTime += Time.unscaledDeltaTime;

        if (!debugHotkeys || Keyboard.current == null)
            return;

        if (Keyboard.current.f5Key.wasPressedThisFrame)
            Save(debugSlot);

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
        SaveData_JCY data = new SaveData_JCY
        {
            version = SaveVersion,
            sceneName = SceneManager.GetActiveScene().name,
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
        if (!TryReadSaveFile(slot, out SaveData_JCY data))
            return false;

        if (data.version != SaveVersion)
            Debug.LogWarning($"[SaveManager_JCY] 세이브 버전이 다름 (파일 {data.version} / 현재 {SaveVersion})");

        cachedStates.Clear();
        if (data.entries != null)
        {
            foreach (SaveEntry_JCY entry in data.entries)
            {
                if (!string.IsNullOrEmpty(entry.id))
                    cachedStates[entry.id] = entry.json;
            }
        }
        playTime = data.playTime;

        // 인벤토리 / UI 가 열린 채로 불러오면 timeScale 0 이 남을 수 있음
        Time.timeScale = 1f;

        if (reloadSceneOnLoad)
        {
            string sceneToLoad = string.IsNullOrEmpty(data.sceneName) ? SceneManager.GetActiveScene().name : data.sceneName;
            if (Application.CanStreamedLevelBeLoaded(sceneToLoad))
            {
                pendingLoadSlot = slot;
                SceneManager.sceneLoaded -= HandleSceneLoadedForLoad;
                SceneManager.sceneLoaded += HandleSceneLoadedForLoad;
                SceneManager.LoadScene(sceneToLoad);
                return true;
            }

            Debug.LogWarning($"[SaveManager_JCY] 씬 '{sceneToLoad}' 이 Build Settings 에 없어 현재 씬에 바로 적용합니다.");
        }

        StartApply(slot);
        return true;
    }

    private int pendingLoadSlot;

    private void HandleSceneLoadedForLoad(Scene scene, LoadSceneMode mode)
    {
        SceneManager.sceneLoaded -= HandleSceneLoadedForLoad;
        StartApply(pendingLoadSlot);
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
        ApplyCachedStates();
        applyRoutine = null;
        Debug.Log($"[SaveManager_JCY] 불러오기 완료 (slot {slot})");
        OnLoaded?.Invoke(slot);
    }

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

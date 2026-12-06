using System;
using System.Collections;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// 사망 저장 점검 (임시 테스트 도구 — 다 쓰면 지워도 된다)
// 플레이 중에 메뉴를 누르면 사망을 일으키고 → AutoSave 파일 내용을 읽고 → 이어하기(Load) 까지 해서 결과를 Console 에 요약한다.
//  Tools > JCY > 사망 저장 점검 (기력 소진) : 기력을 0 으로 만들어 죽이고, 저장된 기력과 이어한 뒤 기력을 확인
//  Tools > JCY > 사망 저장 점검 (앰플)      : 앰플을 그냥 열어 죽게 하고, 저장이 앰플을 열기 "전" 상태인지 확인
// 주의: 저장 파일(save_0.json)을 실제로 덮어쓴다. 쓰기 전에 백업해 둘 것.
[InitializeOnLoad]
public static class DeathSaveTest_JCY
{
    private static IEnumerator _routine;
    private static readonly StringBuilder Log = new StringBuilder();

    // ── 자동 실행: 프로젝트 Temp 폴더에 신호 파일(death_test_trigger.txt, 내용 stamina 또는 ample)이 생기면
    //    스스로 플레이 모드에 들어가 점검을 돌린다 (화면 조작 없이 돌릴 때 쓴다)
    private const string PendingKey = "DeathSaveTest_JCY.Pending";
    private static string TriggerPath => Path.Combine(Application.dataPath, "..", "Temp", "death_test_trigger.txt");
    private static double _pendingStart;

    static DeathSaveTest_JCY()
    {
        EditorApplication.update -= Poll;
        EditorApplication.update += Poll;
    }

    private static void Poll()
    {
        // 1) 신호 파일 → 플레이 시작 예약
        if (!EditorApplication.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode && File.Exists(TriggerPath))
        {
            string mode = File.ReadAllText(TriggerPath).Trim();
            File.Delete(TriggerPath);
            SessionState.SetString(PendingKey, mode);
            _pendingStart = 0;
            EditorApplication.EnterPlaymode();
            return;
        }

        // 2) 플레이가 시작되고 6초 지나면 예약된 점검을 시작
        string pending = SessionState.GetString(PendingKey, "");
        if (pending.Length == 0 || !EditorApplication.isPlaying || _routine != null)
            return;

        if (_pendingStart == 0)
            _pendingStart = EditorApplication.timeSinceStartup;
        if (EditorApplication.timeSinceStartup - _pendingStart < 6.0)
            return;

        SessionState.SetString(PendingKey, "");
        _pendingStart = 0;
        if (pending == "stamina") StaminaTest();
        else if (pending == "ample") AmpleTest();
    }

    [MenuItem("Tools/JCY/사망 저장 점검 (기력 소진)")]
    private static void StaminaTest() => Begin(StaminaRoutine(), "기력 소진");

    [MenuItem("Tools/JCY/사망 저장 점검 (앰플)")]
    private static void AmpleTest() => Begin(AmpleRoutine(), "앰플");

    private static void Begin(IEnumerator routine, string name)
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("사망 저장 점검", "플레이 모드에서 눌러 주세요.", "확인");
            return;
        }
        Log.Clear();
        Log.AppendLine($"[사망 저장 점검: {name}]");
        _routine = routine;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    private static void Tick()
    {
        try
        {
            if (_routine != null && _routine.MoveNext())
                return;
        }
        catch (Exception e)
        {
            Log.AppendLine("  ! 예외: " + e);
        }
        Finish();
    }

    private static void Finish()
    {
        EditorApplication.update -= Tick;
        _routine = null;
        Debug.Log(Log.ToString());
        // 결과를 Temp 폴더 파일로도 남기고, 자동 실행으로 시작한 경우를 위해 플레이를 끈다
        File.WriteAllText(Path.Combine(Application.dataPath, "..", "Temp", "death_test_result.txt"), Log.ToString());
        EditorApplication.isPlaying = false;
    }

    private static IEnumerator Wait(float seconds)
    {
        double end = EditorApplication.timeSinceStartup + seconds;
        while (EditorApplication.timeSinceStartup < end)
            yield return null;
    }

    private static string SavePath => Path.Combine(Application.persistentDataPath, "save_0.json");

    // 저장 파일에서 기력과 플레이어 위치, 저장 시각을 읽어 적는다
    private static void DescribeSave(string title)
    {
        if (!File.Exists(SavePath)) { Log.AppendLine($"  {title}: 저장 파일 없음"); return; }

        string text = File.ReadAllText(SavePath);
        SaveData_JCY data = JsonUtility.FromJson<SaveData_JCY>(text);
        Log.AppendLine($"  {title}: 씬={data.sceneName}, 저장시각={data.savedAt}, 항목 {data.entries?.Count}개");

        foreach (SaveEntry_JCY entry in data.entries)
        {
            Match m = Regex.Match(entry.json ?? "", "\"stamina\":([0-9.]+)");
            if (m.Success)
                Log.AppendLine($"    기력 {m.Groups[1].Value}  ({entry.id})");
            if (entry.id == DeathRespawn_JCY.SaveId)
                Log.AppendLine($"    범인 기록: {entry.json}");
            if (entry.id.IndexOf("Player", StringComparison.OrdinalIgnoreCase) >= 0)
                Log.AppendLine($"    {entry.id}: {entry.json}");
        }
    }

    private static string Where()
    {
        GameObject p = GameObject.FindWithTag("Player");
        return $"씬={SceneManager.GetActiveScene().name}, 플레이어={(p != null ? p.transform.position.ToString("F2") : "없음")}";
    }

    // ───────── 기력 소진 ─────────

    private static IEnumerator StaminaRoutine()
    {
        SaveManager_JCY manager = SaveManager_JCY.Instance;   // 없으면 만들어진다
        yield return Wait(3f);                                // 게임 시작 자동 저장이 끝나도록

        Log.AppendLine($"  시작: {Where()}, 기력 {IOrgansEffects_JCY.SharedStamina:0.0}");
        DescribeSave("죽기 전 저장");

        Log.AppendLine("  → 기력을 0 으로 깎는다");
        IOrgansEffects_JCY.DamageSharedStamina(10000f);
        yield return Wait(4f);

        Log.AppendLine($"  사망 후: {Where()}");
        DescribeSave("사망 저장");

        Log.AppendLine("  → 이어하기(Load slot 0)");
        bool started = manager.Load(0, true);
        Log.AppendLine($"  Load 시작 = {started}");
        yield return Wait(30f);

        Log.AppendLine($"  이어한 뒤: {Where()}, 기력 {IOrgansEffects_JCY.SharedStamina:0.0}, 불러오는 중={manager.IsLoading}");
    }

    // ───────── 앰플 ─────────

    private static IEnumerator AmpleRoutine()
    {
        SaveManager_JCY manager = SaveManager_JCY.Instance;
        yield return Wait(3f);

        Ample ample = UnityEngine.Object.FindFirstObjectByType<Ample>(FindObjectsInactive.Include);
        GameObject player = GameObject.FindWithTag("Player");
        if (ample == null || player == null)
        {
            Log.AppendLine("  ! 앰플이나 플레이어를 못 찾음");
            yield break;
        }

        Vector3 pos = ample.transform.position + new Vector3(0f, -1.5f, 0f);
        pos.z = player.transform.position.z;
        if (player.TryGetComponent(out Rigidbody2D rb)) rb.position = pos;
        player.transform.position = pos;
        yield return Wait(1.5f);

        Vector3 before = player.transform.position;
        DateTime openTime = DateTime.Now;
        Log.AppendLine($"  앰플 열기 직전: {Where()} (시각 {openTime:HH:mm:ss})");

        ample.OpenPlain();
        yield return Wait(2f);
        DescribeSave("앰플을 연 직후 저장");

        // 컷신이 끝나 사망 씬으로 넘어갈 때까지 기다린다 (최대 150초)
        double deadline = EditorApplication.timeSinceStartup + 150.0;
        while (SceneManager.GetActiveScene().name != PlayerHealth.DeathSceneName && EditorApplication.timeSinceStartup < deadline)
            yield return null;

        Log.AppendLine($"  사망 씬 도착 = {SceneManager.GetActiveScene().name == PlayerHealth.DeathSceneName} (시각 {DateTime.Now:HH:mm:ss})");
        yield return Wait(1f);
        DescribeSave("사망 후 저장");

        Log.AppendLine("  → 이어하기(Load slot 0)");
        manager.Load(0, true);
        yield return Wait(30f);

        Ample again = UnityEngine.Object.FindFirstObjectByType<Ample>(FindObjectsInactive.Include);
        GameObject p2 = GameObject.FindWithTag("Player");
        float moved = p2 != null ? Vector3.Distance(before, p2.transform.position) : -1f;
        Log.AppendLine($"  이어한 뒤: {Where()}");
        Log.AppendLine($"  앰플 열기 직전 위치와의 거리 = {moved:0.00}, 앰플 오브젝트 살아 있음 = {(again != null && again.gameObject.activeInHierarchy)}");
    }
}

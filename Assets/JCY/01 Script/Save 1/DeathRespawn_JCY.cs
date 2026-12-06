using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>
/// 플레이어가 죽는 순간 "플레이어를 잡은 Enemy" 를 기억해 두었다가,
/// 그 AutoSave 로 이어할 때 그 Enemy 를 지워서 되살아나자마자 또 잡히지 않게 한다.
/// - 기록 : SaveManager_JCY 가 죽는 순간 CaptureKiller() 결과를 AutoSave 에 같이 저장
/// - 제거 : SaveManager_JCY 가 불러오기 복원을 끝낸 뒤 RemoveKiller() 로 한 번만 지운다
///   (지운 뒤 다시 저장하는 AutoSave 에는 기록이 남지 않는다)
/// 지운다는 건 그 Enemy 오브젝트를 꺼 두는 것이고, 씬을 다시 로드하면(층 이동 등) 원래대로 돌아온다.
/// </summary>
public static class DeathRespawn_JCY
{
    /// <summary>세이브 파일 안에서 쓰는 이름</summary>
    public const string SaveId = "DeathKiller";

    [Serializable]
    private class KillerData
    {
        public string sceneName;
        public string path;      // "루트#번호/자식#번호" (이름 + 형제 순서)
    }

    /// <summary>
    /// 지금 플레이어와 가장 가까운 Enemy 를 범인으로 기록한 JSON. 없으면 null.
    /// </summary>
    /// <param name="maxDistance">이 거리 안의 Enemy 만 범인으로 본다 (잡힘은 제한 없음, 체력 소진 같은 간접 사망은 가까운 것만)</param>
    public static string CaptureKiller(float maxDistance = float.PositiveInfinity)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
            return null;

        Vector2 playerPosition = player.transform.position;
        float maxSqr = float.IsPositiveInfinity(maxDistance) ? float.MaxValue : maxDistance * maxDistance;

        Enemy killer = null;
        float bestSqr = maxSqr;
        foreach (Enemy enemy in Object.FindObjectsByType<Enemy>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            // 숨어 있는(Inactive 상태) Enemy 는 범인이 아님
            if (!enemy.IsVisibleNow)
                continue;

            float sqr = ((Vector2)enemy.transform.position - playerPosition).sqrMagnitude;
            if (sqr <= bestSqr)
            {
                bestSqr = sqr;
                killer = enemy;
            }
        }

        if (killer == null)
            return null;

        Debug.Log($"[DeathRespawn_JCY] 플레이어를 잡은 Enemy 기록: {killer.name}", killer);
        return JsonUtility.ToJson(new KillerData
        {
            sceneName = SceneManager.GetActiveScene().name,
            path = GetPath(killer.transform, true)
        });
    }

    /// <summary>기록된 범인 Enemy 를 지금 씬에서 찾아 꺼 둔다. 지웠으면 true</summary>
    public static bool RemoveKiller(string json)
    {
        if (string.IsNullOrEmpty(json))
            return false;

        KillerData data = JsonUtility.FromJson<KillerData>(json);
        if (data == null || string.IsNullOrEmpty(data.path))
            return false;

        if (data.sceneName != SceneManager.GetActiveScene().name)
            return false;

        Enemy target = FindEnemy(data.path);
        if (target == null)
        {
            Debug.LogWarning($"[DeathRespawn_JCY] 플레이어를 잡은 Enemy '{data.path}' 를 이 씬에서 찾지 못했습니다.");
            return false;
        }

        // 이 Enemy 를 부리는 EnemyDirector 가 꺼진 Enemy 를 계속 만지지 않게 같이 멈춘다
        foreach (EnemyDirector director in Object.FindObjectsByType<EnemyDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (director.enemy == target)
                director.enabled = false;
        }

        target.gameObject.SetActive(false);
        Debug.Log($"[DeathRespawn_JCY] 플레이어를 잡은 Enemy 제거: {target.name}");
        return true;
    }

    // 먼저 이름+순서가 모두 같은 것을 찾고, 순서가 달라졌으면 이름만 같은 게 하나뿐일 때 그것을 쓴다
    private static Enemy FindEnemy(string pathWithIndex)
    {
        Enemy[] all = Object.FindObjectsByType<Enemy>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Enemy enemy in all)
        {
            if (GetPath(enemy.transform, true) == pathWithIndex)
                return enemy;
        }

        string nameOnly = StripIndex(pathWithIndex);
        Enemy found = null;
        foreach (Enemy enemy in all)
        {
            if (GetPath(enemy.transform, false) != nameOnly)
                continue;
            if (found != null)
                return null; // 이름이 같은 게 여러 개라 어느 것인지 모름
            found = enemy;
        }
        return found;
    }

    private static string GetPath(Transform target, bool withIndex)
    {
        string path = "";
        for (Transform t = target; t != null; t = t.parent)
        {
            string part = withIndex ? $"{t.name}#{t.GetSiblingIndex()}" : t.name;
            path = path.Length == 0 ? part : part + "/" + path;
        }
        return path;
    }

    private static string StripIndex(string pathWithIndex)
    {
        string[] parts = pathWithIndex.Split('/');
        for (int i = 0; i < parts.Length; i++)
        {
            int hash = parts[i].LastIndexOf('#');
            if (hash >= 0)
                parts[i] = parts[i].Substring(0, hash);
        }
        return string.Join("/", parts);
    }
}

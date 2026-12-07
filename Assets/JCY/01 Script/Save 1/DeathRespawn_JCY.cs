using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class DeathRespawn_JCY
{
    public const string SaveId = "DeathKiller";

    [Serializable]
    private class KillerData
    {
        public string sceneName;
        public string path;
    }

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

        foreach (EnemyDirector director in Object.FindObjectsByType<EnemyDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (director.enemy == target)
                director.enabled = false;
        }

        target.gameObject.SetActive(false);
        Debug.Log($"[DeathRespawn_JCY] 플레이어를 잡은 Enemy 제거: {target.name}");
        return true;
    }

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
                return null;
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

using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class PlayerSaveable_JCY : MonoBehaviour, ISaveable_JCY
{
    public string SaveId => "Player";
    public int RestoreOrder => SaveOrder_JCY.Player;

    public string CaptureState()
    {
        PlayerSaveData_JCY data = new PlayerSaveData_JCY
        {
            position = transform.position,
            cameraBoundsPath = ""
        };

        CinemachineConfiner2D confiner = FindFirstObjectByType<CinemachineConfiner2D>();
        if (confiner != null && confiner.BoundingShape2D != null)
            data.cameraBoundsPath = GetPath(confiner.BoundingShape2D.transform);

        return JsonUtility.ToJson(data);
    }

    public void RestoreState(string json)
    {
        PlayerSaveData_JCY data = JsonUtility.FromJson<PlayerSaveData_JCY>(json);

        Rigidbody2D body = GetComponent<Rigidbody2D>();
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.position = data.position;
        }
        transform.position = data.position;
        Physics2D.SyncTransforms();

        if (!string.IsNullOrEmpty(data.cameraBoundsPath))
        {
            CinemachineConfiner2D confiner = FindFirstObjectByType<CinemachineConfiner2D>();
            Transform bounds = FindByPath(data.cameraBoundsPath);
            if (confiner != null && bounds != null && bounds.TryGetComponent(out Collider2D boundsCollider))
                confiner.BoundingShape2D = boundsCollider;
            else if (confiner != null)
                Debug.LogWarning($"[PlayerSaveable_JCY] 카메라 범위 '{data.cameraBoundsPath}' 를 찾지 못함", this);
        }

        Helper butlerHelper = FindFirstObjectByType<Helper>();
        if (butlerHelper != null && butlerHelper.enabled)
            butlerHelper.transform.position = data.position;
        ButlerTrailFollow_JCY.FindActive()?.WarpTo(data.position);

        foreach (CinemachineCamera cam in FindObjectsByType<CinemachineCamera>(FindObjectsSortMode.None))
            cam.PreviousStateIsValid = false;
    }

    private static string GetPath(Transform target)
    {
        string path = target.name;
        for (Transform t = target.parent; t != null; t = t.parent)
            path = t.name + "/" + path;
        return path;
    }

    private static Transform FindByPath(string path)
    {
        int slash = path.IndexOf('/');
        string rootName = slash < 0 ? path : path.Substring(0, slash);
        string rest = slash < 0 ? null : path.Substring(slash + 1);

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded) continue;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name != rootName) continue;
                Transform found = rest == null ? root.transform : root.transform.Find(rest);
                if (found != null)
                    return found;
            }
        }
        return null;
    }
}

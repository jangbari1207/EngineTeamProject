using UnityEngine;

public static class SaveIdUtility_JCY
{
    public static string NewId(Component owner)
    {
        string sceneName = owner.gameObject.scene.IsValid() ? owner.gameObject.scene.name : "NoScene";
        return $"{sceneName}_{owner.gameObject.name}_{System.Guid.NewGuid().ToString("N").Substring(0, 8)}";
    }

#if UNITY_EDITOR
    public static void EnsureId(Component owner, ref string saveId)
    {
        if (!string.IsNullOrEmpty(saveId) || Application.isPlaying || owner == null)
            return;

        if (UnityEditor.PrefabUtility.IsPartOfPrefabAsset(owner))
            return;
        if (UnityEditor.SceneManagement.PrefabStageUtility.GetPrefabStage(owner.gameObject) != null)
            return;

        saveId = NewId(owner);
        UnityEditor.EditorUtility.SetDirty(owner);
    }
#endif
}

using UnityEngine;

/// <summary>
/// 씬에 놓이는 ISaveable_JCY 의 saveId 를 에디터에서 자동으로 채워주는 도우미.
/// 각 스크립트의 OnValidate 에서 SaveIdUtility_JCY.EnsureId(this, ref saveId) 로 호출.
/// (오브젝트를 Ctrl+D 로 복제하면 ID 도 복제되므로 메뉴 Tools > Save JCY > SaveId 중복 정리 를 실행)
/// </summary>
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

        // 프리팹 원본(에셋)이나 프리팹 편집 화면에서는 만들지 않는다 → 인스턴스마다 따로 생성되게
        if (UnityEditor.PrefabUtility.IsPartOfPrefabAsset(owner))
            return;
        if (UnityEditor.SceneManagement.PrefabStageUtility.GetPrefabStage(owner.gameObject) != null)
            return;

        saveId = NewId(owner);
        UnityEditor.EditorUtility.SetDirty(owner);
    }
#endif
}

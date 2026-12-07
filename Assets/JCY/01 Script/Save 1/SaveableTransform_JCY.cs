using UnityEngine;

public class SaveableTransform_JCY : MonoBehaviour, ISaveable_JCY
{
    [Tooltip("씬 전체에서 겹치지 않는 ID. 비어 있으면 자동 생성 (오브젝트 복제 시 Tools > Save JCY > SaveId 중복 정리)")]
    [SerializeField] private string saveId;
    [SerializeField] private bool savePosition = true;
    [SerializeField] private bool saveActive = true;

    public string SaveId => saveId;
    public int RestoreOrder => SaveOrder_JCY.WorldObject;

    public string CaptureState()
    {
        TransformSaveData_JCY data = new TransformSaveData_JCY
        {
            position = transform.position,
            active = gameObject.activeSelf
        };
        return JsonUtility.ToJson(data);
    }

    public void RestoreState(string json)
    {
        TransformSaveData_JCY data = JsonUtility.FromJson<TransformSaveData_JCY>(json);

        if (savePosition)
            transform.position = data.position;
        if (saveActive)
            gameObject.SetActive(data.active);
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        SaveIdUtility_JCY.EnsureId(this, ref saveId);
    }
#endif
}

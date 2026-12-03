using UnityEngine;

/// <summary>
/// ISaveable_JCY 예제 + 바로 쓸 수 있는 컴포넌트.
/// 붙이기만 하면 위치 / 활성 상태가 저장된다. (치운 물건, 옮긴 상자 등)
/// 주의: 퀘스트(turnOnIds / turnOffIds)가 켜고 끄는 오브젝트에는 saveActive 를 끄거나 붙이지 말 것.
/// </summary>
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

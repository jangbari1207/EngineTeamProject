/// <summary>
/// 저장이 필요한 MonoBehaviour 에 붙이는 인터페이스.
/// SaveManager_JCY 가 씬 안의 ISaveable_JCY 를 전부 찾아서 저장/불러오기 한다.
///
/// 사용 예)
/// public class Door_JCY : MonoBehaviour, ISaveable_JCY
/// {
///     [SerializeField] private string saveId;   // 이름을 꼭 saveId 로 (ID 자동 생성/중복 정리 툴이 이 이름으로 찾음)
///     public string SaveId => saveId;
///     public int RestoreOrder => SaveOrder_JCY.WorldObject;
///
///     public string CaptureState()
///         => JsonUtility.ToJson(new DoorSaveData_JCY { isLocked = _isKey });
///
///     public void RestoreState(string json)
///     {
///         var data = JsonUtility.FromJson&lt;DoorSaveData_JCY&gt;(json);
///         _isKey = data.isLocked;
///     }
///
/// #if UNITY_EDITOR
///     private void OnValidate() => SaveIdUtility_JCY.EnsureId(this, ref saveId);
/// #endif
/// }
/// </summary>
public interface ISaveable_JCY
{
    /// <summary>
    /// 세이브 파일 안에서 이 오브젝트를 구분하는 고유 ID (씬 전체에서 겹치면 안 됨).
    /// null 을 반환하면 저장 대상에서 조용히 빠진다 (런타임에 생성된 오브젝트 등).
    /// </summary>
    string SaveId { get; }

    /// <summary>불러올 때 복원 순서. 작은 값부터 복원된다. SaveOrder_JCY 상수 사용.</summary>
    int RestoreOrder { get; }

    /// <summary>현재 상태를 구조체로 만들어 JsonUtility.ToJson 한 문자열을 반환</summary>
    string CaptureState();

    /// <summary>CaptureState 로 저장했던 문자열을 JsonUtility.FromJson 으로 되돌려 적용</summary>
    void RestoreState(string json);
}

/// <summary>
/// 복원 순서. 앞 단계가 먼저 적용되고, 뒤 단계가 그 결과를 덮어쓸 수 있다.
/// 인벤토리 → 퀘스트(오브젝트 켜고 끄기 재적용) → 개별 오브젝트(문, 주운 아이템 등) → 플레이어 위치
/// </summary>
public static class SaveOrder_JCY
{
    public const int Inventory = -100;
    public const int Quest = 0;
    public const int WorldObject = 100;
    public const int AfterWorldObject = 150; // 다른 오브젝트 복원 결과를 덮어써야 할 때 (예: 사다리 설치 → 주운 사다리를 다시 켬)
    public const int Player = 200;
}

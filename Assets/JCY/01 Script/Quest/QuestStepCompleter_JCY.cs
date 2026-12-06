using UnityEngine;

/// <summary>
/// 단계가 진행 중일 때 조건을 매 프레임 확인해서 만족하면 그 단계를 완료한다.
/// 조건을 미리 만족해 둔 상태(예: 사다리를 먼저 놓음)여도 단계가 오는 순간 바로 완료되므로 진행이 막히지 않는다.
/// 아이템 획득만으로 끝나는 단계는 QuestStepData 의 requiredItem 을 쓰면 되고, 이 컴포넌트는 필요 없다.
/// </summary>
public class QuestStepCompleter_JCY : MonoBehaviour
{
    public enum Condition
    {
        [Tooltip("플레이어가 이 오브젝트의 트리거 콜라이더에 들어가면")]
        PlayerEnter,
        [Tooltip("target 이 꺼지면 (예: 사다리를 놓으면 사라지는 끊긴 길)")]
        TargetInactive,
        [Tooltip("target 이 켜지면 (예: 퍼즐을 풀면 나타나는 입구)")]
        TargetActive,
        [Tooltip("door 의 잠금이 풀리면")]
        DoorUnlocked,
        [Tooltip("item 을 가지고 있으면")]
        HasItem,
        [Tooltip("wall 에 페놀프탈레인을 뿌렸으면 (Wait For Text Reveal 이 켜져 있으면 눈 변형으로 글자까지 확인해야)")]
        WallApplied,
        [Tooltip("다른 스크립트·UnityEvent 에서 Complete() 를 부를 때만")]
        Manual
    }

    [SerializeField] private QuestStepData step;
    [SerializeField] private Condition condition = Condition.PlayerEnter;

    [Header("조건 대상 (고른 조건에 맞는 것만 채운다)")]
    [SerializeField] private GameObject target;
    [SerializeField] private Door_JCY door;
    [SerializeField] private ItemSO item;
    [SerializeField] private PhenolphthaleinWall_JCY wall;
    [Tooltip("WallApplied 조건: 켜면 벽에 뿌린 것만으로는 안 끝나고, 그 근처에서 눈 변형으로 글자(Reveal Targets)를 확인해야 완료")]
    [SerializeField] private bool waitForTextReveal = true;
    [SerializeField] private string actorTag = "Player";

    private bool playerInRange;

    private void Update()
    {
        if (condition == Condition.Manual || !QuestStepUtil_JCY.IsCurrent(step))
            return;

        if (IsSatisfied())
            QuestStepUtil_JCY.Complete(step);
    }

    private bool IsSatisfied()
    {
        switch (condition)
        {
            case Condition.PlayerEnter:
                return playerInRange;
            case Condition.TargetInactive:
                return target != null && !target.activeInHierarchy;
            case Condition.TargetActive:
                return target != null && target.activeInHierarchy;
            case Condition.DoorUnlocked:
                return door != null && !door.IsLocked;
            case Condition.WallApplied:
                return wall != null && wall.IsApplied && (!waitForTextReveal || wall.IsTextRevealed);
            case Condition.HasItem:
                return item != null && InventoryManager.instance != null && InventoryManager.instance.HasItem(item);
            default:
                return false;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag(actorTag))
            playerInRange = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag(actorTag))
            playerInRange = false;
    }

    /// <summary>UnityEvent 등에서 직접 완료시킬 때</summary>
    public void Complete()
    {
        QuestStepUtil_JCY.Complete(step);
    }
}

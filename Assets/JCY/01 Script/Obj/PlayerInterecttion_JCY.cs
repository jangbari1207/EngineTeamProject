using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInterecttion_JCY : MonoBehaviour
{
    [SerializeField] private QuestStepData panjaAndLadderQuest;
    [SerializeField] private ItemSO panjaItem;
    [SerializeField] private ItemSO ladderItem;
    [SerializeField] private FadePanel_JCY _fade;
    [SerializeField] private float _diectRange = 1f;
    [SerializeField] private Key interactKey = Key.E;
    [SerializeField] private Key descriptionKey = Key.F;
    public LayerMask _whatIsObj;

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position , _diectRange);
    }

    public void Update()
    {
        Collider2D col = Physics2D.OverlapCircle(transform.position, _diectRange, _whatIsObj);
        if (col == null)
        {
            return;
        }
        
        if (Keyboard.current == null) return;

        if (Keyboard.current[interactKey].wasPressedThisFrame && col.TryGetComponent(out IObject_JCY obj))
        {
            // 이름이 "Ladder (1)"처럼 번호가 붙어도 인식되게 앞부분으로 비교
            string interactedName = col.gameObject.name;
            bool interactedWithPanjaOrLadder = interactedName.StartsWith("Panja") || interactedName.StartsWith("Ladder");

            QuestMaidDarknessSequence_JCY maidSequence = FindFirstObjectByType<QuestMaidDarknessSequence_JCY>();
            maidSequence?.TryHandleDeskInteraction(col.gameObject);

            obj.Interaction(this, _fade);

            // ViewObject 등 다른 상호작용과 같이 붙어 있어도 문 잠금 해제는 따로 실행
            if (col.TryGetComponent(out DoorUnlockInteraction_JCY doorUnlock) && !ReferenceEquals(doorUnlock, obj))
                doorUnlock.Interaction(this, _fade);

            // 2.01(가짜 초상화 찾기)은 Quest_01의 requiredItem(ArtKey)을 얻으면 QuestManager가 자동 완료한다
            QuestManager manager = QuestManager.instance;

            if (interactedWithPanjaOrLadder && panjaAndLadderQuest != null &&
                manager != null && manager.steps != null &&
                manager.currentStep >= 0 && manager.currentStep < manager.steps.Count &&
                manager.steps[manager.currentStep] == panjaAndLadderQuest &&
                InventoryManager.instance != null && panjaItem != null && ladderItem != null &&
                InventoryManager.instance.HasItem(panjaItem) &&
                InventoryManager.instance.HasItem(ladderItem))
                manager.ReportSignal(panjaAndLadderQuest);
        }

        if (Keyboard.current[descriptionKey].wasPressedThisFrame && col.TryGetComponent(out IObjectDescription_JCY description))
            description.ShowDescription();
    }
}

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
            bool interactedWithPanjaOrLadder = col.gameObject.name == "Panja" || col.gameObject.name == "Ladder";
            bool advanceQuestForView = col.GetComponent<ViewObject>() != null &&
                                       !ViewObject.IsOpen && Time.timeScale != 0f;

            QuestMaidDarknessSequence_JCY maidSequence = FindFirstObjectByType<QuestMaidDarknessSequence_JCY>();
            maidSequence?.TryHandleDeskInteraction(col.gameObject);

            obj.Interaction(this, _fade);

            QuestManager manager = QuestManager.instance;
            if (advanceQuestForView && manager != null && manager.steps != null &&
                manager.currentStep >= 0 && manager.currentStep < manager.steps.Count &&
                manager.steps[manager.currentStep] != null &&
                manager.steps[manager.currentStep].questCode == "2.01")
                manager.CompleteStep();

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

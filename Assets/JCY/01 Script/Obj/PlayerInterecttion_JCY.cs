using System;
using System.Collections.Generic;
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

    // 범위 안 콜라이더를 매 프레임 새로 만들지 않도록 재사용
    private readonly List<Collider2D> _hits = new List<Collider2D>();

    public void Update()
    {
        if (Keyboard.current == null) return;

        bool interactPressed = Keyboard.current[interactKey].wasPressedThisFrame;
        bool descriptionPressed = Keyboard.current[descriptionKey].wasPressedThisFrame;
        if (!interactPressed && !descriptionPressed)
            return;

        // 범위 안 오브젝트 전부 받기
        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(_whatIsObj);
        filter.useTriggers = Physics2D.queriesHitTriggers; // 기존 OverlapCircle 과 같은 트리거 처리
        _hits.Clear();
        if (Physics2D.OverlapCircle(transform.position, _diectRange, filter, _hits) == 0)
            return;

        if (interactPressed)
        {
            Collider2D col = FindNearest<IObject_JCY>(out IObject_JCY obj);
            if (col != null)
                Interact(col, obj);
        }

        if (descriptionPressed)
        {
            Collider2D col = FindNearest<IObjectDescription_JCY>(out IObjectDescription_JCY description);
            if (col != null)
                description.ShowDescription();
        }
    }

    // 범위 안에서 T 컴포넌트를 가진 것 중 가장 가까운 콜라이더
    private Collider2D FindNearest<T>(out T target) where T : class
    {
        target = null;
        Collider2D nearest = null;
        float bestEdgeDist = float.MaxValue;
        float bestCenterDist = float.MaxValue;
        Vector2 myPos = transform.position;

        foreach (Collider2D hit in _hits)
        {
            if (hit == null || !hit.TryGetComponent(out T component))
                continue;

            // 콜라이더 테두리까지 거리 (큰 문 같은 것도 공정하게 비교), 같으면 중심 거리로 비교
            float edgeDist = Vector2.Distance(myPos, hit.ClosestPoint(myPos));
            float centerDist = Vector2.Distance(myPos, hit.bounds.center);

            bool closer = edgeDist < bestEdgeDist - 0.001f ||
                          (Mathf.Abs(edgeDist - bestEdgeDist) <= 0.001f && centerDist < bestCenterDist);
            if (!closer)
                continue;

            nearest = hit;
            target = component;
            bestEdgeDist = edgeDist;
            bestCenterDist = centerDist;
        }

        return nearest;
    }

    private void Interact(Collider2D col, IObject_JCY obj)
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
}

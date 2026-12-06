using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInterecttion_JCY : MonoBehaviour
{
    [SerializeField] private QuestStepData panjaAndLadderQuest;
    [SerializeField] private ItemSO panjaItem;
    [SerializeField] private ItemSO ladderItem;
    [Tooltip("판자·사다리와 함께 챙겨야 하는 아이템 (비우면 판자·사다리만 확인)")]
    [SerializeField] private ItemSO matchItem;
    [SerializeField] private FadePanel_JCY _fade;
    [SerializeField] private float _diectRange = 1f;
    [Tooltip("상호작용 / 설명 보기 공용 키")]
    [SerializeField] private Key interactKey = Key.E;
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
        // 판자·사다리·성냥은 어떤 방법으로 얻든 다 모이면 바로 퀘스트 완료
        CheckGatherQuest();

        if (Keyboard.current == null) return;

        if (!Keyboard.current[interactKey].wasPressedThisFrame)
            return;

        // 선택지를 고르는 중에는 다른 오브젝트와 상호작용하지 않는다
        if (TalkManager.AnySelecting)
            return;

        // 세이브창이 열려 있으면 뒤에 있는 오브젝트와 상호작용하지 않는다
        if (SaveMenuUI_JCY.IsOpen)
            return;

        // 범위 안 오브젝트 전부 받기
        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(_whatIsObj);
        filter.useTriggers = Physics2D.queriesHitTriggers; // 기존 OverlapCircle 과 같은 트리거 처리
        _hits.Clear();
        if (Physics2D.OverlapCircle(transform.position, _diectRange, filter, _hits) == 0)
            return;

        // 한 키로 처리: 가장 가까운 오브젝트가 상호작용 가능하면 상호작용, 설명만 있으면 설명 출력
        Collider2D col = FindNearest();
        if (col == null)
            return;

        if (col.TryGetComponent(out IObject_JCY obj))
            Interact(col, obj);
        else if (col.TryGetComponent(out ItemTalk_JCY itemTalk))
            itemTalk.ShowDescription();   // 독백(ItemTalk)이 있으면 다른 설명보다 먼저
        else if (col.TryGetComponent(out IObjectDescription_JCY description))
            description.ShowDescription();
    }

    // ───────── 아이템 독백 ─────────

    // 상호작용 전 인벤토리에 아이템별로 몇 개 있었는지
    private readonly Dictionary<ItemSO, int> _inventoryBefore = new Dictionary<ItemSO, int>();

    private void SnapshotInventory()
    {
        _inventoryBefore.Clear();
        InventoryManager inventory = InventoryManager.instance;
        if (inventory == null || inventory.itemSlot == null)
            return;

        foreach (ItemSlot slot in inventory.itemSlot)
        {
            if (slot == null || slot.itemData == null || slot.quantity <= 0)
                continue;

            _inventoryBefore.TryGetValue(slot.itemData, out int count);
            _inventoryBefore[slot.itemData] = count + slot.quantity;
        }
    }

    // 상호작용하는 동안 새로 늘어난 아이템 (없으면 null)
    private ItemSO FindGainedItem()
    {
        InventoryManager inventory = InventoryManager.instance;
        if (inventory == null || inventory.itemSlot == null)
            return null;

        Dictionary<ItemSO, int> after = new Dictionary<ItemSO, int>();
        foreach (ItemSlot slot in inventory.itemSlot)
        {
            if (slot == null || slot.itemData == null || slot.quantity <= 0)
                continue;

            after.TryGetValue(slot.itemData, out int count);
            after[slot.itemData] = count + slot.quantity;
        }

        foreach (KeyValuePair<ItemSO, int> pair in after)
        {
            _inventoryBefore.TryGetValue(pair.Key, out int before);
            if (pair.Value > before)
                return pair.Key;
        }

        return null;
    }

    // 아이템을 얻었으면: 그 오브젝트 전용 독백이 있으면 그것, 없으면 기본 문구 "{아이템명}을/를 얻었다."
    // 아이템을 안 얻었으면: 오브젝트 독백 (문은 잠겼을 때 Door_JCY 가 직접 띄운다)
    private void ShowItemTalk(Collider2D col, ItemSO gainedItem)
    {
        col.TryGetComponent(out ItemTalk_JCY itemTalk);

        if (gainedItem != null)
        {
            // 이 독백이 "얻었다" 알림을 대신하므로 ItemChangeNotice_JCY 가 또 띄우지 않게 한다
            ItemChangeNotice_JCY.MarkGainHandled(gainedItem);

            // 아이템을 얻는 그 순간은 완료 처리와 겹쳐도 전용 독백을 보여준다
            if (itemTalk != null && itemTalk.HasLine(true))
                itemTalk.ShowWhenReady(true);
            else
                ItemTalk_JCY.ShowGetItem(gainedItem);
            return;
        }

        if (itemTalk != null && !col.TryGetComponent(out Door_JCY _))
            itemTalk.ShowDescription();
    }

    // 범위 안에서 상호작용 또는 설명 컴포넌트를 가진 것 중 가장 가까운 콜라이더
    private Collider2D FindNearest()
    {
        Collider2D nearest = null;
        float bestEdgeDist = float.MaxValue;
        float bestCenterDist = float.MaxValue;
        Vector2 myPos = transform.position;

        foreach (Collider2D hit in _hits)
        {
            if (hit == null ||
                (!hit.TryGetComponent(out IObject_JCY _) && !hit.TryGetComponent(out IObjectDescription_JCY _)))
                continue;

            // 콜라이더 테두리까지 거리 (큰 문 같은 것도 공정하게 비교), 같으면 중심 거리로 비교
            float edgeDist = Vector2.Distance(myPos, hit.ClosestPoint(myPos));
            float centerDist = Vector2.Distance(myPos, hit.bounds.center);

            bool closer = edgeDist < bestEdgeDist - 0.001f ||
                          (Mathf.Abs(edgeDist - bestEdgeDist) <= 0.001f && centerDist < bestCenterDist);
            if (!closer)
                continue;

            nearest = hit;
            bestEdgeDist = edgeDist;
            bestCenterDist = centerDist;
        }

        return nearest;
    }

    private void Interact(Collider2D col, IObject_JCY obj)
    {
        QuestMaidDarknessSequence_JCY maidSequence = FindFirstObjectByType<QuestMaidDarknessSequence_JCY>();
        maidSequence?.TryHandleDeskInteraction(col.gameObject);

        SnapshotInventory();

        obj.Interaction(this, _fade);

        // ViewObject 등 다른 상호작용과 같이 붙어 있어도 문 잠금 해제는 따로 실행
        if (col.TryGetComponent(out DoorUnlockInteraction_JCY doorUnlock) && !ReferenceEquals(doorUnlock, obj))
            doorUnlock.Interaction(this, _fade);

        ShowItemTalk(col, FindGainedItem());

        CheckGatherQuest();
    }

    // 2.01(가짜 초상화 찾기)은 Quest_01의 requiredItem(ArtKey)을 얻으면 QuestManager가 자동 완료한다.
    // 2.02(미술관 창고 둘러보기)는 판자 + 사다리 + 성냥을 모두 가지고 있을 때만 완료된다.
    private void CheckGatherQuest()
    {
        QuestManager manager = QuestManager.instance;
        InventoryManager inventory = InventoryManager.instance;

        if (panjaAndLadderQuest == null || manager == null || inventory == null ||
            manager.steps == null || manager.currentStep < 0 || manager.currentStep >= manager.steps.Count ||
            manager.steps[manager.currentStep] != panjaAndLadderQuest)
            return;

        if (panjaItem == null || ladderItem == null ||
            !inventory.HasItem(panjaItem) || !inventory.HasItem(ladderItem) ||
            (matchItem != null && !inventory.HasItem(matchItem)))
            return;

        manager.ReportSignal(panjaAndLadderQuest);
    }
}

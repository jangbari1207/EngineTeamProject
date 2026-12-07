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

    private readonly List<Collider2D> _hits = new List<Collider2D>();

    public void Update()
    {
        CheckGatherQuest();

        if (Keyboard.current == null) return;

        if (!Keyboard.current[interactKey].wasPressedThisFrame)
            return;

        if (TalkManager.AnySelecting)
            return;

        if (SaveMenuUI_JCY.IsOpen)
            return;

        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(_whatIsObj);
        filter.useTriggers = Physics2D.queriesHitTriggers;
        _hits.Clear();
        if (Physics2D.OverlapCircle(transform.position, _diectRange, filter, _hits) == 0)
            return;

        Collider2D col = FindNearest();
        if (col == null)
            return;

        if (col.TryGetComponent(out IObject_JCY obj))
            Interact(col, obj);
        else if (col.TryGetComponent(out ItemTalk_JCY itemTalk))
            itemTalk.ShowDescription();
        else if (col.TryGetComponent(out IObjectDescription_JCY description))
            description.ShowDescription();
    }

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

    private void ShowItemTalk(Collider2D col, ItemSO gainedItem)
    {
        col.TryGetComponent(out ItemTalk_JCY itemTalk);

        if (gainedItem != null)
        {
            ItemChangeNotice_JCY.MarkGainHandled(gainedItem);

            if (itemTalk != null && itemTalk.HasLine(true))
                itemTalk.ShowWhenReady(true);
            else
                ItemTalk_JCY.ShowGetItem(gainedItem);
            return;
        }

        if (itemTalk != null && !col.TryGetComponent(out Door_JCY _))
            itemTalk.ShowDescription();
    }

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

        if (col.TryGetComponent(out DoorUnlockInteraction_JCY doorUnlock) && !ReferenceEquals(doorUnlock, obj))
            doorUnlock.Interaction(this, _fade);

        ShowItemTalk(col, FindGainedItem());

        CheckGatherQuest();
    }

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

using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 인벤토리 슬롯에 편지가 들어오면 그 슬롯에 Button 을 달고 "편지 열기" 이벤트를 넣는다.
/// InventoryManager 가 아이템을 넣을 때 / 인벤토리를 열 때 SyncAll 을 불러 준다.
/// 편지가 아닌 아이템이 들어오면 이벤트를 뺀다.
/// </summary>
[DisallowMultipleComponent]
public class LetterSlotButton_JCY : MonoBehaviour
{
    private ItemSlot slot;
    private Button button;

    public static void SyncAll(ItemSlot[] slots)
    {
        if (slots == null) return;
        for (int i = 0; i < slots.Length; i++)
            Sync(slots[i]);
    }

    public static void Sync(ItemSlot slot)
    {
        if (slot == null) return;

        KeepIconAspect(slot);

        bool isLetter = slot.itemData is LetterItemSO_JCY && slot.quantity > 0;
        LetterSlotButton_JCY binder = slot.GetComponent<LetterSlotButton_JCY>();

        if (isLetter)
        {
            if (binder == null) binder = slot.gameObject.AddComponent<LetterSlotButton_JCY>();
            binder.Bind(slot);
        }
        else if (binder != null)
        {
            binder.Unbind();
        }
    }

    // ItemSlot 의 아이콘 Image (private 필드라 이름으로 찾는다)
    private static readonly FieldInfo ItemImageField =
        typeof(ItemSlot).GetField("itemImage", BindingFlags.NonPublic | BindingFlags.Instance);

    /// <summary>
    /// 아이템 스프라이트가 정사각형이 아니어도(예: 편지 50×32) 슬롯 칸에 맞춰 늘어나지 않게 비율을 지킨다.
    /// </summary>
    private static void KeepIconAspect(ItemSlot slot)
    {
        if (ItemImageField != null && ItemImageField.GetValue(slot) is Image icon && icon != null)
            icon.preserveAspect = true;

        if (slot.itemDescriptionImage != null)
            slot.itemDescriptionImage.preserveAspect = true;
    }

    private void Bind(ItemSlot target)
    {
        slot = target;

        if (button == null)
        {
            button = GetComponent<Button>();
            if (button == null)
            {
                // 슬롯 모양은 그대로 두고 클릭만 받도록 색 변화·키보드 이동은 끈다
                button = gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                Navigation nav = button.navigation;
                nav.mode = Navigation.Mode.None;
                button.navigation = nav;
            }
        }

        button.onClick.RemoveListener(OnClick);
        button.onClick.AddListener(OnClick);
    }

    private void Unbind()
    {
        if (button != null) button.onClick.RemoveListener(OnClick);
    }

    private void OnClick()
    {
        if (slot == null) return;

        // 오브젝트에 쓸 아이템을 고르는 중에는 편지를 열지 않는다 (선택만 된다)
        if (InventoryManager.instance != null && InventoryManager.instance.IsRequesting) return;

        // 버리거나 다른 아이템으로 바뀐 뒤 남아 있는 이벤트가 열지 않도록 한 번 더 확인
        if (slot.itemData is LetterItemSO_JCY letter && slot.quantity > 0)
            LetterUI_JCY.Open(letter);
    }
}

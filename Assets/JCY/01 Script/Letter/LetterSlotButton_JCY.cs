using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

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

    private static readonly FieldInfo ItemImageField =
        typeof(ItemSlot).GetField("itemImage", BindingFlags.NonPublic | BindingFlags.Instance);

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

        if (InventoryManager.instance != null && InventoryManager.instance.IsRequesting) return;

        if (slot.itemData is LetterItemSO_JCY letter && slot.quantity > 0)
            LetterUI_JCY.Open(letter);
    }
}

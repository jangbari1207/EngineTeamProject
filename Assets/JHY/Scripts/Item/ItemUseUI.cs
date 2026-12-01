using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ItemUseUI : MonoBehaviour
{
    public static ItemUseUI instance;
    public static bool IsOpen { get; private set; }

    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Image displayImage;
    [SerializeField, Min(0f)] private float afterUseHoldTime = 0.8f;
    [SerializeField] private string askMessage = "아이템을 사용하시겠습니까?";

    private ItemSO _item;
    private Action _onUse;
    private ChoiceVisual _visual;
    private bool _busy;

    private void Awake()
    {
        instance = this;
        IsOpen = false;
        panel.SetActive(false);
    }

    private void OnDisable()
    {
        _busy = false;
    }

    public void Open(ItemSO item, Action onUse)
    {
        Open(item, onUse, null);
    }
    public void Open(ItemSO item, Action onUse, ChoiceVisual visual)
    {
        _item = item;
        _onUse = onUse;
        _visual = visual;
        _busy = false;

        // 어떤 아이템이 필요한지는 플레이어가 직접 찾아야 하므로 아이템 이름은 보여 주지 않는다
        messageText.text = askMessage;
        SetImage(visual != null ? visual.before : null);

        IsOpen = true;
        panel.SetActive(true);
    }

    // 버튼: "사용한다" → 인벤토리를 열고 플레이어가 직접 아이템을 고르게 한다
    public void Use()
    {
        if (_busy) return;

        if (_item == null || InventoryManager.instance == null)
        {
            Close();
            return;
        }

        panel.SetActive(false);   // IsOpen 은 유지해서 오브젝트가 다시 열리지 않게 한다
        InventoryManager.instance.BeginItemRequest(_item, OnCorrectItemUsed, Close);
    }

    // 버튼: "사용하지 않는다"
    public void Cancel()
    {
        if (_busy) return;
        Close();
    }

    // 인벤토리에서 맞는 아이템을 골라 [사용]을 눌렀을 때
    private void OnCorrectItemUsed()
    {
        if (_visual != null && _visual.afterUse != null && displayImage != null)
        {
            panel.SetActive(true);
            StartCoroutine(UseRoutine());
        }
        else
        {
            Finish();
        }
    }

    private IEnumerator UseRoutine()
    {
        _busy = true;
        SetImage(_visual.afterUse);
        yield return new WaitForSecondsRealtime(afterUseHoldTime);
        _busy = false;
        Finish();
    }

    private void Finish()
    {
        Action action = _onUse;
        Close();
        action?.Invoke();
    }

    private void Close()
    {
        _item = null;
        _onUse = null;
        _visual = null;
        IsOpen = false;
        panel.SetActive(false);
        SetImage(null);
    }

    private void SetImage(Sprite sprite)
    {
        if (displayImage == null) return;
        displayImage.sprite = sprite;
        displayImage.enabled = sprite != null;
    }
}

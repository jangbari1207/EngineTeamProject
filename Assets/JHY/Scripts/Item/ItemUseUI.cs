using System;
using TMPro;
using UnityEngine;

public class ItemUseUI : MonoBehaviour
{
    public static ItemUseUI instance;
    public static bool IsOpen { get; private set; }

    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text messageText;

    private Action _onUse;

    private void Awake()
    {
        instance = this;
        IsOpen = false;
        panel.SetActive(false);
    }

    public void Open(ItemSO item, Action onUse)
    {
        _onUse = onUse;

        messageText.text = $"{item.itemName}을/를 사용하시겠습니까?";

        IsOpen = true;
        panel.SetActive(true);
    }

    public void Use()    
    {
        Action action = _onUse;
        Cancel();
        action?.Invoke();
    }

    public void Cancel()   
    {
        _onUse = null;
        IsOpen = false;
        panel.SetActive(false);
    }
}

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
        _onUse = onUse;
        _visual = visual;
        _busy = false;

        messageText.text = $"{item.itemName}을/를 사용하시겠습니까?";
        SetImage(visual != null ? visual.before : null);

        IsOpen = true;
        panel.SetActive(true);
    }

    public void Use()
    {
        if (_busy) return;

        if (_visual != null && _visual.afterUse != null && displayImage != null)
            StartCoroutine(UseRoutine());
        else
            Finish();
    }

    public void Cancel()
    {
        if (_busy) return;
        Close();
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

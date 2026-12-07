using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class UIClickSound : MonoBehaviour
{
    public AudioClip clickSound;
    [Range(0f, 1f)] public float volume = 0.8f;
    [Tooltip("인벤토리·설정창을 열고 닫을 때도 소리")]
    public bool playOnPanelToggle = true;

    private readonly List<RaycastResult> _hits = new List<RaycastResult>();
    private PointerEventData _pointer;
    private AudioSource _source;
    private bool _lastInventoryOpen;
    private bool _lastSettingOpen;
    private InventoryManager _inventory;
    private float _lastPlayTime = -1f;

    private void Start()
    {
        _source = gameObject.AddComponent<AudioSource>();
        _source.playOnAwake = false;
        _source.spatialBlend = 0f;
        _source.ignoreListenerPause = true;

        _inventory = FindFirstObjectByType<InventoryManager>();
        _lastInventoryOpen = _inventory != null && _inventory.IsMenuOpen;
        _lastSettingOpen = SettingOnoff.AnyOn;
    }

    private void Update()
    {
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && IsOverClickableUI())
            Play();

        if (!playOnPanelToggle) return;

        if (_inventory == null) _inventory = FindFirstObjectByType<InventoryManager>();
        bool invOpen = _inventory != null && _inventory.IsMenuOpen;
        bool setOpen = SettingOnoff.AnyOn;
        if (invOpen != _lastInventoryOpen || setOpen != _lastSettingOpen)
            Play();
        _lastInventoryOpen = invOpen;
        _lastSettingOpen = setOpen;
    }

    private bool IsOverClickableUI()
    {
        EventSystem es = EventSystem.current;
        if (es == null) return false;

        if (_pointer == null) _pointer = new PointerEventData(es);
        _pointer.position = Mouse.current.position.ReadValue();
        _hits.Clear();
        es.RaycastAll(_pointer, _hits);
        if (_hits.Count == 0) return false;

        GameObject top = _hits[0].gameObject;
        UnityEngine.UI.Selectable sel = top.GetComponentInParent<UnityEngine.UI.Selectable>();
        if (sel != null) return sel.IsInteractable();
        return ExecuteEvents.GetEventHandler<IPointerClickHandler>(top) != null
            || ExecuteEvents.GetEventHandler<IPointerDownHandler>(top) != null;
    }

    private void Play()
    {
        if (clickSound == null) return;
        if (Time.unscaledTime - _lastPlayTime < 0.08f) return;
        _lastPlayTime = Time.unscaledTime;
        float v = volume;
        if (SoundManager.Instance != null) v *= SoundManager.Instance.MasterVolume * SoundManager.Instance.SFXVolume;
        _source.PlayOneShot(clickSound, v);
    }
}

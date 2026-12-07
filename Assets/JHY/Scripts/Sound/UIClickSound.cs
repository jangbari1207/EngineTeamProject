using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// 층 씬의 UI 클릭음.
// - 버튼, 인벤토리 칸 등 클릭할 수 있는 UI 를 마우스로 누르면 클릭음을 낸다 (버튼마다 따로 연결할 필요 없음)
// - 인벤토리(Tab)나 설정창(Esc)이 열리거나 닫힐 때도 클릭음을 낸다
// 씬에 하나만 두면 된다.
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

    // 마우스 아래에 클릭 가능한 UI(버튼, 슬롯 등)가 있는지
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
        // 버튼 클릭으로 창이 열리면 같은 순간 두 번 울리지 않게
        if (Time.unscaledTime - _lastPlayTime < 0.08f) return;
        _lastPlayTime = Time.unscaledTime;
        float v = volume;
        if (SoundManager.Instance != null) v *= SoundManager.Instance.MasterVolume * SoundManager.Instance.SFXVolume;
        _source.PlayOneShot(clickSound, v);
    }
}

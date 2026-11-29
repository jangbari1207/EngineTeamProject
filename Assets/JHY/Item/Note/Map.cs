using UnityEngine;
using UnityEngine.InputSystem;

// 집사의 노트를 얻으면 미니맵이 열리고, M 키로 켜고 끈다.
public class Map : MonoBehaviour
{
    [SerializeField] private ItemSO note;
    [SerializeField] private GameObject minimap;   // MinimapView가 붙은 패널
    [SerializeField] private Key toggleKey = Key.M;

    private bool unlocked;

    private void Start()
    {
        minimap.SetActive(false);
    }

    private void Update()
    {
        if (!unlocked)
        {
            if (InventoryManager.instance == null || !InventoryManager.instance.HasItem(note)) return;
            unlocked = true;
            minimap.SetActive(true);
            return;
        }

        if (Time.timeScale == 0 || Keyboard.current == null) return;
        if (Keyboard.current[toggleKey].wasPressedThisFrame)
            minimap.SetActive(!minimap.activeSelf);
    }
}

using UnityEngine;
using UnityEngine.InputSystem;

public class Map : MonoBehaviour
{
    [SerializeField] private ItemSO note;
    [SerializeField] private GameObject minimap;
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

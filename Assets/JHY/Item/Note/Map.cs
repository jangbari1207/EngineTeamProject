using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class Map : MonoBehaviour
{
    [SerializeField] private ItemSO note;
    [SerializeField] private GameObject minimap;

    private void Update()
    {
        //minimap.SetActive(InventoryManager.instance.HasItem(note));
    }
}

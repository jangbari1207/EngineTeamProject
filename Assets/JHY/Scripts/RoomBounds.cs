using Unity.Cinemachine;
using UnityEngine;

public class RoomBounds : MonoBehaviour
{
    [SerializeField] private GameObject roomCamera;

    private void Awake()
    {
        roomCamera.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
            roomCamera.SetActive(true);
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
            roomCamera.SetActive(false);
    }
}

using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class RoomCameraZone : MonoBehaviour
{
    [SerializeField] private RoomCameraController controller;  

    private Collider2D area;
    private CameraSection[] sections;

    private void Awake()
    {
        area = GetComponent<Collider2D>();
        sections = GetComponentsInChildren<CameraSection>(true);
    }

    public Vector2 GetCameraPoint(Vector2 playerPos)
    {
        if (sections.Length == 0)
            return area.bounds.center;

        CameraSection nearest = null;
        float best = float.MaxValue;
        foreach (CameraSection s in sections)
        {
            if (s.Contains(playerPos))
                return s.transform.position;

            float d = ((Vector2)s.transform.position - playerPos).sqrMagnitude;
            if (d < best)
            {
                best = d;
                nearest = s;
            }
        }
        return nearest.transform.position;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            controller.EnterRoom(this);
    }
}

using UnityEngine;

public class CameraSection : MonoBehaviour
{
    public Vector2 size = new Vector2(21.3f, 12f);

    public bool Contains(Vector2 point)
    {
        Vector2 c = transform.position;
        return Mathf.Abs(point.x - c.x) <= size.x * 0.5f &&
               Mathf.Abs(point.y - c.y) <= size.y * 0.5f;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0f, 1f, 1f, 0.8f);
        Gizmos.DrawWireCube(transform.position, new Vector3(size.x, size.y, 0f));
        Gizmos.DrawSphere(transform.position, 0.2f);
    }
}

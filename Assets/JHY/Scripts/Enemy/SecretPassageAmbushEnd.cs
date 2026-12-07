using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class SecretPassageAmbushEnd : MonoBehaviour
{
    public SecretPassageAmbush ambush;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (ambush != null) ambush.EndAmbush();
    }
}

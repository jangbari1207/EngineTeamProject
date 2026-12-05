using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class EnemyUnlockTrigger : MonoBehaviour
{
    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        EnemyUnlock.Unlock();
    }
}

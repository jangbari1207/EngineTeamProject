using UnityEngine;

public class LegUnlockTrigger : MonoBehaviour
{
    [SerializeField] private OragansManager_JCY organsManager;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<Player>() == null) return;
        Unlock();
    }

    public void Unlock()
    {
        if (organsManager == null) organsManager = FindFirstObjectByType<OragansManager_JCY>();
        if (organsManager != null) organsManager.UnlockLeg();
        else Debug.LogWarning("[LegUnlockTrigger] OragansManager_JCY 를 찾지 못했습니다.", this);
    }
}

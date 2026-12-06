using UnityEngine;

// 3스테이지 입구 등에 트리거 콜라이더와 함께 두면, 플레이어가 들어올 때 다리 변형을 해금한다.
// 다른 스크립트에서 직접 해금하려면: FindFirstObjectByType<OragansManager_JCY>().UnlockLeg();
// UnityEvent(버튼, 타임라인 시그널 등)에서는 이 컴포넌트의 Unlock()을 연결하면 된다.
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

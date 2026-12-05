using UnityEngine;

// (나중에 3층으로 가는 문을 달면 문 스크립트에서 ambush.EndAmbush()를 직접 불러도 된다)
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

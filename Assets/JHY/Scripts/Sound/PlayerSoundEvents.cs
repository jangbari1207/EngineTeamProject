using UnityEngine;

// 플레이어 오브젝트에 붙인다. 기존 코드의 static 이벤트를 구독해서 소리를 낸다.
// - InvisibleEnemy.PlayerHit  → 피격음
// - EnemyDirector.PlayerCaught → 잡힘(즉사) 효과음
// SoundManager는 씬이 바뀌어도 살아있으므로 Death 씬으로 넘어가도 소리가 끊기지 않는다.
public class PlayerSoundEvents : MonoBehaviour
{
    public SoundSO hitSFX;
    public SoundSO caughtSFX;

    private void OnEnable()
    {
        InvisibleEnemy.PlayerHit += OnHit;
        EnemyDirector.PlayerCaught += OnCaught;
    }

    private void OnDisable()
    {
        InvisibleEnemy.PlayerHit -= OnHit;
        EnemyDirector.PlayerCaught -= OnCaught;
    }

    private void OnHit(int damage)
    {
        if (hitSFX != null && SoundManager.Instance != null) SoundManager.Instance.PlaySFX(hitSFX);
    }

    private void OnCaught()
    {
        if (caughtSFX != null && SoundManager.Instance != null) SoundManager.Instance.PlaySFX(caughtSFX);
    }
}

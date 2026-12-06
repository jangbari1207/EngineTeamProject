using UnityEngine;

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

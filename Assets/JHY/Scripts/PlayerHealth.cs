using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

public class PlayerHealth : MonoBehaviour
{
    public static PlayerHealth instance;

    public int currentHealth;
    public int maxHealth = 20;
    public TMP_Text health;

    private void Awake()
    {
        instance = this;
    }
    private void Start()
    {
        currentHealth = maxHealth;
        health.text = "Health : " + currentHealth;
    }
    public const string DeathSceneName = "Death";
    private bool _dead;

    private void OnEnable()
    {
        InvisibleEnemy.PlayerHit += TakeDamage;   // 투명 적: HP 감소
        EnemyDirector.PlayerCaught += Die;        // 추적/광란형 적: 닿으면 즉사
    }
    private void OnDisable()
    {
        InvisibleEnemy.PlayerHit -= TakeDamage;
        EnemyDirector.PlayerCaught -= Die;
    }
    private void Update()
    {
        health.text = "Health : " + currentHealth;
    }
    public void TakeDamage(int damage)
    {
        if (_dead) return;
        currentHealth = Mathf.Max(currentHealth - damage, 0);
        health.text = "Health : " + currentHealth;
        if (currentHealth <= 0) Die();
    }
    public void Die()
    {
        if (_dead) return;
        _dead = true;
        SceneManager.LoadScene(DeathSceneName);
    }
    public void RestoreHealth(int heal)
    {
        currentHealth = Mathf.Min(currentHealth + heal, maxHealth);
        health.text = "Health : " + currentHealth;
    }
}

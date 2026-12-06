using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

public class PlayerHealth : MonoBehaviour
{
    public static PlayerHealth instance;

    public int currentHealth;
    public int maxHealth = 20;
    public TMP_Text health;                // 비워 둬도 됨

    private void Awake()
    {
        instance = this;
    }
    private void Start()
    {
        currentHealth = maxHealth;
        UpdateHealthText();
    }
    public const string DeathSceneName = "Death";
    private bool _dead;

    private void OnEnable()
    {
        InvisibleEnemy.PlayerHit += TakeDamage;   // 투명 적: HP 감소
        EnemyDirector.PlayerCaught += Die;        // 추적/광란형 적: 닿으면 즉사
        IOrgansEffects_JCY.OnOrganExhausted += OnStaminaExhausted;
    }
    private void OnDisable()
    {
        InvisibleEnemy.PlayerHit -= TakeDamage;
        EnemyDirector.PlayerCaught -= Die;
        IOrgansEffects_JCY.OnOrganExhausted -= OnStaminaExhausted;
    }

    private void OnStaminaExhausted(IOrgansEffects_JCY cause)
    {
        Die();
    }
    private void Update()
    {
        UpdateHealthText();
    }
    public void TakeDamage(int damage)
    {
        if (_dead) return;
        currentHealth = Mathf.Max(currentHealth - damage, 0);
        UpdateHealthText();
        if (currentHealth <= 0) Die();
    }
    public void Die()
    {
        if (_dead) return;
        _dead = true;
        SceneManager.LoadScene(DeathSceneName);
    }
    // 체력 텍스트가 연결돼 있을 때만 갱신한다 (없어도 동작)
    private void UpdateHealthText()
    {
        if (health != null) health.text = "Health : " + currentHealth;
    }
    public void RestoreHealth(int heal)
    {
        currentHealth = Mathf.Min(currentHealth + heal, maxHealth);
        UpdateHealthText();
    }
}

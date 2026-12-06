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
        UpdateHealthText();
    }
    public const string DeathSceneName = "Death";
    private bool _dead;

    private void OnEnable()
    {
        InvisibleEnemy.PlayerHit += OnInvisibleHit;  
        EnemyDirector.PlayerCaught += Die;      
        IOrgansEffects_JCY.OnOrganExhausted += OnStaminaExhausted;
    }
    private void OnDisable()
    {
        InvisibleEnemy.PlayerHit -= OnInvisibleHit;
        EnemyDirector.PlayerCaught -= Die;
        IOrgansEffects_JCY.OnOrganExhausted -= OnStaminaExhausted;
    }

    private void OnInvisibleHit(int damage)
    {
        if (_dead) return;
        IOrgansEffects_JCY.DamageSharedStamina(damage);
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

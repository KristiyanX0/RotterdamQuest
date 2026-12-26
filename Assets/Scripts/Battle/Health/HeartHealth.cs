using System;
using UnityEngine;

public class HeartHealth : MonoBehaviour
{
    [SerializeField]
    private HeartBar healthBar;

    public float currentHealth; // public so it can be watched in the Inspector

    [SerializeField]
    private HealthSettings healthSettings;

    private float shieldDefense; // zero until the shield is raised

    /// <summary>Called with the health before and after every change.</summary>
    public event Action<float, float> Changed;

    /// <summary>The raised shield stopped a hit.</summary>
    public event Action Blocked;

    public bool IsEmpty => currentHealth <= 0f;
    public float Max => healthSettings.maxHealthAmount;

    // Awake, because the enemy checks the health in its first frame.
    void Awake()
    {
        currentHealth = healthSettings.maxHealthAmount;
    }

    public void TakeDamage(float damage)
    {
        if (damage > 0f && damage <= shieldDefense) Blocked?.Invoke();
        setHealth(currentHealth - Mathf.Max(damage - shieldDefense, 0f));
    }

    public void TakeDamage() => TakeDamage(healthSettings.singleHit);

    public void Heal(float healAmount) => setHealth(currentHealth + Mathf.Max(healAmount, 0f));

    public void Heal() => Heal(healthSettings.singleHeal);

    public void SetShieldDefense(float defense) => shieldDefense = defense;

    private void setHealth(float health)
    {
        float before = currentHealth;
        currentHealth = Mathf.Clamp(health, 0f, healthSettings.maxHealthAmount);
        healthBar.SetHealth(currentHealth);
        if (currentHealth != before) Changed?.Invoke(before, currentHealth);
    }
}

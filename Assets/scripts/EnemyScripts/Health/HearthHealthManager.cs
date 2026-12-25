using System;
using UnityEngine;

public class HearthHealthManager : MonoBehaviour
{
    [SerializeField]
    private HearthHealthBar healthBar;

    public float currentHealth; // public so it can be watched in the Inspector

    [SerializeField]
    private HealthSerializableConst healthSerializableConst;

    private float shieldDefense; // zero until the shield is raised

    /// <summary>Called with the health before and after every change.</summary>
    public event Action<float, float> Changed;

    /// <summary>The raised shield stopped a hit.</summary>
    public event Action Blocked;

    public bool IsEmpty => currentHealth <= 0f;
    public float Max => healthSerializableConst.maxHealthAmount;

    // Awake, because the enemy checks the health in its first frame.
    void Awake()
    {
        currentHealth = healthSerializableConst.maxHealthAmount;
    }

    public void TakeDamage(float damage)
    {
        if (damage > 0f && damage <= shieldDefense) Blocked?.Invoke();
        setHealth(currentHealth - Mathf.Max(damage - shieldDefense, 0f));
    }

    public void TakeDamage() => TakeDamage(healthSerializableConst.singleHit);

    public void Heal(float healAmount) => setHealth(currentHealth + Mathf.Max(healAmount, 0f));

    public void Heal() => Heal(healthSerializableConst.singleHeal);

    public void SetShieldDefense(float defense) => shieldDefense = defense;

    private void setHealth(float health)
    {
        float before = currentHealth;
        currentHealth = Mathf.Clamp(health, 0f, healthSerializableConst.maxHealthAmount);
        healthBar.SetHealth(currentHealth);
        if (currentHealth != before) Changed?.Invoke(before, currentHealth);
    }
}

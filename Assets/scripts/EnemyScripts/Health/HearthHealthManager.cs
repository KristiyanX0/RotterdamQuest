using UnityEngine;

public class HearthHealthManager : MonoBehaviour
{
    [SerializeField]
    private HearthHealthBar healthBar;

    public float currentHealth; // public so it can be watched in the Inspector

    [SerializeField]
    private HealthSerializableConst healthSerializableConst;

    private float shieldDefense; // zero until the shield is raised

    // Awake, because the enemy checks the health in its first frame.
    void Awake()
    {
        currentHealth = healthSerializableConst.maxHealthAmount;
    }

    public void TakeDamage(float damage)
    {
        setHealth(currentHealth - Mathf.Max(damage - shieldDefense, 0f));
    }

    public void TakeDamage() => TakeDamage(healthSerializableConst.singleHit);

    public void Heal(float healAmount) => setHealth(currentHealth + Mathf.Max(healAmount, 0f));

    public void Heal() => Heal(healthSerializableConst.singleHeal);

    public void SetShieldDefense(float defense) => shieldDefense = defense;

    private void setHealth(float health)
    {
        currentHealth = Mathf.Clamp(health, 0f, healthSerializableConst.maxHealthAmount);
        healthBar.SetHealth(currentHealth);
    }
}

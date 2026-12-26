using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HeartBar : MonoBehaviour
{
    [SerializeField]
    private List<Image> hearts;
    [SerializeField]
    private HealthSettings healthSettings; // sprites go from full to empty

    private float? shownHealth;

    void Start()
    {
        // The bar can be opened after the first hit, so keep the health it already got.
        SetHealth(shownHealth ?? healthSettings.maxHealthAmount);
    }

    public void SetHealth(float currentHealth)
    {
        shownHealth = currentHealth;
        float healthPerHeart = healthSettings.maxHealthAmount / hearts.Count;
        for (int i = 0; i < hearts.Count; i++)
        {
            float fill = Mathf.Clamp01((currentHealth - i * healthPerHeart) / healthPerHeart);
            hearts[i].sprite = healthSettings.hearts[SpriteIndex(fill, healthSettings.hearts.Count)];
        }
    }

    /// <summary>0 is a full heart, the last sprite is an empty one.</summary>
    public static int SpriteIndex(float fill, int spriteCount) =>
        Mathf.Clamp(Mathf.FloorToInt((1f - fill) * spriteCount), 0, spriteCount - 1);
}

using UnityEngine;

/// <summary>Gives every event of the battle its sound.</summary>
[RequireComponent(typeof(BattleManager))]
public class BattleSounds : MonoBehaviour
{
    private const int Hearts = 3;

    [SerializeField] private HearthHealthManager player;
    [SerializeField] private HearthHealthManager enemy;

    [SerializeField] private AudioClip enemyAttack;
    [SerializeField] private AudioClip enemyHit;
    [SerializeField] private AudioClip playerHit;
    [SerializeField] private AudioClip heartLost;
    [SerializeField] private AudioClip healed;
    [SerializeField] private AudioClip potion;
    [SerializeField] private AudioClip shield;
    [SerializeField] private AudioClip won;
    [SerializeField] private AudioClip lost;

    private BattleManager battle;

    private void Awake()
    {
        battle = GetComponent<BattleManager>();
        battle.ShieldRaised += () => SoundManager.Play(shield);
        battle.PotionUsed += () => SoundManager.Play(potion);
        battle.Won += () => SoundManager.Play(won);
        battle.Lost += () => SoundManager.Play(lost);
    }

    private void OnEnable()
    {
        player.Changed += OnPlayerHealth;
        enemy.Changed += OnEnemyHealth;
        PlatformInputHandler.Attacking += OnEnemyAttack;
    }

    private void OnDisable()
    {
        player.Changed -= OnPlayerHealth;
        enemy.Changed -= OnEnemyHealth;
        PlatformInputHandler.Attacking -= OnEnemyAttack; // static, so it outlives the scene
    }

    private void OnEnemyAttack() => SoundManager.Play(enemyAttack);

    private void OnEnemyHealth(float before, float now)
    {
        if (now < before) SoundManager.Play(enemyHit); // he heals quietly
    }

    private void OnPlayerHealth(float before, float now)
    {
        if (now > before)
        {
            SoundManager.Play(healed);
            return;
        }
        SoundManager.Play(playerHit);
        if (FullHearts(now) < FullHearts(before)) SoundManager.Play(heartLost);
    }

    private int FullHearts(float health) => Mathf.CeilToInt(health * Hearts / player.Max);
}

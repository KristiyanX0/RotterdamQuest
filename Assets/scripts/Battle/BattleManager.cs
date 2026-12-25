using System;
using System.Collections;
using Solo.MOST_IN_ONE;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>The weapons of the player and the end of the battle.</summary>
public class BattleManager : MonoBehaviour
{
    // How long a raised shield protects the player.
    private const float ShieldSeconds = 1f;
    private const float SecondsUntilNextShield = 0.7f; // it is heavy, so it cannot stay up all the time
    private const float SecondsOfPerfectBlock = 0.4f;
    private const float SecondsBeforeDefeatMessage = 1.2f;

    [SerializeField] private GameObject gameShield;
    [SerializeField] public GameObject sword;

    public static BattleManager Instance { get; private set; }

    [SerializeField] private HearthHealthManager PlayerHealth;
    [SerializeField] private HearthHealthManager EnemyHealth;
    [SerializeField] private HealthSerializableConst healthSerializableConst;

    private Coroutine shieldRoutine;
    private float shieldRaisedAt;

    /// <summary>Someone has won. Nobody can hit any more.</summary>
    public bool IsOver { get; private set; }

    /// <summary>There is one bottle. It is full again when the battle is tried again.</summary>
    public bool PotionDrunk { get; private set; }

    public event Action ShieldRaised;

    /// <summary>The shield went up in the last moment before the hit.</summary>
    public event Action PerfectBlock;
    public event Action PotionUsed;
    public event Action Won;
    public event Action Lost;

    // Each battle has its own manager. Keeping the old one after a restart left it
    // pointing at destroyed objects, so the second try could not be won.
    private void Awake() => Instance = this;

    private void OnEnable()
    {
        PlayerHealth.Changed += OnPlayerHealth;
        PlayerHealth.Blocked += OnBlocked;
        EnemyHealth.Changed += OnEnemyHealth;
    }

    private void OnDisable()
    {
        PlayerHealth.Changed -= OnPlayerHealth;
        PlayerHealth.Blocked -= OnBlocked;
        EnemyHealth.Changed -= OnEnemyHealth;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Puts the shield in the hands of the player. It protects only while it is raised.</summary>
    public void EquipShield(Shield shield) => gameShield.SetActive(true);

    public void StartCheckDefence()
    {
        if (gameShield.GetComponent<ObjectToggle>().isHidden) return;
        if (shieldRoutine != null) StopCoroutine(shieldRoutine);
        shieldRoutine = StartCoroutine(RaiseShield());
    }

    private IEnumerator RaiseShield()
    {
        shieldRaisedAt = Time.time;
        ShieldRaised?.Invoke();
        PlayerHealth.SetShieldDefense(healthSerializableConst.shieldDefense);
        yield return new WaitForSeconds(ShieldSeconds);
        PlayerHealth.SetShieldDefense(0f);
        if (gameShield.activeInHierarchy) gameShield.GetComponent<ObjectToggle>().Hide();
        var button = gameShield.GetComponent<Button>();
        button.interactable = false;
        yield return new WaitForSeconds(SecondsUntilNextShield);
        button.interactable = true;
        shieldRoutine = null;
    }

    private void OnBlocked()
    {
        if (Time.time - shieldRaisedAt <= SecondsOfPerfectBlock) PerfectBlock?.Invoke();
    }

    /// <summary>Drinks the potion. A healthy player keeps it for later.</summary>
    public bool HealPlayer(float healAmount)
    {
        if (IsOver || PotionDrunk || PlayerHealth.currentHealth >= PlayerHealth.Max) return false;
        PotionDrunk = true;
        PlayerHealth.Heal(healAmount);
        PotionUsed?.Invoke();
        return true;
    }

    public void EquipWeapon(Weapon weapon) => sword.SetActive(true);

    private void OnEnemyHealth(float before, float now)
    {
        if (now > 0f || IsOver) return;
        IsOver = true;
        Won?.Invoke();
    }

    private void OnPlayerHealth(float before, float now)
    {
        if (now < before) Most_HapticFeedback.Generate(Most_HapticFeedback.HapticTypes.HeavyImpact);
        if (now > 0f || IsOver) return;
        IsOver = true;
        Lost?.Invoke();
        StartCoroutine(OfferAnotherTry());
    }

    private IEnumerator OfferAnotherTry()
    {
        yield return new WaitForSeconds(SecondsBeforeDefeatMessage);
        GameDialog.Show("You have fallen!",
            "The Forsaken Scholar was stronger this time. Raise your shield when he attacks. Take a photo during a special move to daze him, then strike.",
            "Try again", () => SceneFade.Load(SceneManager.GetActiveScene().name),
            "Rest for now", () => SceneFade.Load("WelcomeScreen"));
    }
}

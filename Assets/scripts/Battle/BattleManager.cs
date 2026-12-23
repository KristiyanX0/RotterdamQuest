using System.Collections;
using UnityEngine;

public class BattleManager : MonoBehaviour
{
    // How long a raised shield protects the player.
    private const float ShieldSeconds = 1f;

    [SerializeField] private GameObject gameShield;
    [SerializeField] public GameObject sword;

    public static BattleManager Instance { get; private set; }

    [SerializeField] private HearthHealthManager PlayerHealth;
    [SerializeField] private HearthHealthManager EnemyHealth;
    [SerializeField] private HealthSerializableConst healthSerializableConst;

    private Coroutine shieldRoutine;

    // Each battle has its own manager. Keeping the old one after a restart left it
    // pointing at destroyed objects, so the second try could not be won.
    private void Awake() => Instance = this;

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Puts the shield in the hands of the player. It protects only while it is raised.</summary>
    public void EquipShield(Shield shield) => gameShield.SetActive(!gameShield.activeSelf);

    public void StartCheckDefence()
    {
        if (gameShield.GetComponent<ObjectToggle>().isHidden) return;
        if (shieldRoutine != null) StopCoroutine(shieldRoutine);
        shieldRoutine = StartCoroutine(RaiseShield());
    }

    private IEnumerator RaiseShield()
    {
        PlayerHealth.SetShieldDefense(healthSerializableConst.shieldDefense);
        yield return new WaitForSeconds(ShieldSeconds);
        PlayerHealth.SetShieldDefense(0f);
        if (gameShield.activeInHierarchy) gameShield.GetComponent<ObjectToggle>().Hide();
        shieldRoutine = null;
    }

    public void HealPlayer(float healAmount) => PlayerHealth.Heal(healAmount);

    public void EquipWeapon(Weapon weapon) => sword.SetActive(true);
}

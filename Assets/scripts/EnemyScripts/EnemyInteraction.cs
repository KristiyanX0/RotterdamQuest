using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>
/// The Forsaken Scholar: attacks, gets dazed by the special moves and takes hits of the sword.
/// The names of the private methods are used by the animation events.
/// </summary>
[RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
public class PlatformInputHandler : MonoBehaviour
{
    private const float SecondsToPrepare = 8f; // to take the sword and the shield out of the bag
    private const float SecondsBetweenHeals = 4f;
    private const float SecondsDazed = 5f;
    private const float SecondsOfImpact = 0.2f;

    private static readonly int AttackTrigger = Animator.StringToHash("attack");
    private static readonly int DisappearState = Animator.StringToHash("disappear");
    private static readonly int DazedFlag = Animator.StringToHash("Dazed");
    private static readonly int LeaveTrigger = Animator.StringToHash("leave");

    [SerializeField] private Animator cloudAnimator;
    [SerializeField] private Animator InEnemyAnimator;
    [SerializeField] private HealthSerializableConst EnemyhealthSerializableConst;
    [SerializeField] private HealthSerializableConst PlayerhealthSerializableConst;
    [SerializeField] private Sprite ImpactSprite;
    public int enemyDazeHits = 1;

    private static readonly List<RaycastResult> TouchedUI = new List<RaycastResult>();

    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private HearthHealthManager enemyHealth;
    private HearthHealthManager playerHealth;
    private int hitsWhileDazed;
    private float nextAttackTime;
    private float nextHealTime;
    private bool leaving;

    /// <summary>He opens his mouth: the moment to raise the shield.</summary>
    public static event Action Attacking;

    public bool EnemycanBeAttacked { get; private set; }

    private static bool BattleIsOver => BattleManager.Instance == null || BattleManager.Instance.IsOver;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        enemyHealth = GameObject.Find("EnemyManagerBar").GetComponent<HearthHealthManager>();
        playerHealth = GameObject.Find("PlayerManagerBar").GetComponent<HearthHealthManager>();
    }

    private void Start()
    {
        HandleDaze.instance.onDaze += GetDazed;
        nextAttackTime = Time.time + SecondsToPrepare;
        nextHealTime = Time.time + SecondsBetweenHeals;
    }

    private void Update()
    {
        // The animator is off for a moment while the last hit is shown.
        if (enemyHealth.IsEmpty && animator.enabled) Leave();
        if (BattleIsOver) return;

        if (TryGetTouch(out Vector2 position) && !IsOverButton(position) && IsOverEnemy(position)) OnInteraction();

        if (!HandleDaze.instance.isDazed && Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + SecondsToNextAttack();
            animator.SetTrigger(AttackTrigger);
            Attacking?.Invoke();
        }

        if (Time.time >= nextHealTime)
        {
            nextHealTime = Time.time + SecondsBetweenHeals;
            enemyHealth.Heal();
        }
    }

    // He gets a little faster when half of his health is gone. The attack itself lasts 3.35 seconds.
    private float SecondsToNextAttack() =>
        enemyHealth.currentHealth > enemyHealth.Max / 2f ? Random.Range(4f, 5f) : Random.Range(3.5f, 4.2f);

    private static bool TryGetTouch(out Vector2 position)
    {
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            position = touch.position;
            return touch.phase == TouchPhase.Began;
        }
        position = Input.mousePosition;
        return Input.GetMouseButtonDown(0);
    }

    // A button in front of the enemy must not swing the sword. Pictures without a button may be touched through.
    private static bool IsOverButton(Vector2 position)
    {
        if (EventSystem.current == null) return false;
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, TouchedUI);
        return TouchedUI.Exists(hit => hit.gameObject.GetComponentInParent<Selectable>() != null);
    }

    private bool IsOverEnemy(Vector2 position) =>
        Physics.Raycast(Camera.main.ScreenPointToRay(position), out RaycastHit hit) && hit.collider.gameObject == gameObject;

    private void OnInteraction()
    {
        GameObject sword = BattleManager.Instance.sword;
        if (BattleIsOver || !sword.activeSelf) return; // bare hands do nothing

        if (EnemycanBeAttacked)
        {
            StartCoroutine(ShowImpact());
            sword.GetComponent<ObjectToggle>().ShowHide();
            enemyHealth.TakeDamage(PlayerhealthSerializableConst.singleHit);
            hitsWhileDazed++;
        }
        else if (CanSwingSword())
        {
            InEnemyAnimator.Play("defenceIn");
            sword.GetComponent<ObjectToggle>().ShowHide();
        }
    }

    private bool CanSwingSword()
    {
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        return state.IsName("idle") || state.IsName("dazed") || state.IsName("EntryDazed");
    }

    private IEnumerator ShowImpact()
    {
        if (ImpactSprite == null) yield break;
        Sprite before = spriteRenderer.sprite;
        animator.enabled = false; // it would change the picture back at once
        spriteRenderer.sprite = ImpactSprite;
        yield return new WaitForSeconds(SecondsOfImpact);
        spriteRenderer.sprite = before;
        animator.enabled = true;
    }

    // At once: without hearts he must not start another spell.
    private void Leave()
    {
        if (leaving) return;
        leaving = true;
        animator.ResetTrigger(AttackTrigger);
        animator.CrossFadeInFixedTime(DisappearState, 0.25f);
        cloudAnimator.SetTrigger(LeaveTrigger);
    }

    private void GetDazed() => animator.SetBool(DazedFlag, true);

    private IEnumerator WakeUp()
    {
        float end = Time.time + SecondsDazed;
        while (Time.time < end && hitsWhileDazed < enemyDazeHits) yield return null;
        EnemycanBeAttacked = false;
        animator.SetBool(DazedFlag, false);
        HandleDaze.instance.stopDaze();
        hitsWhileDazed = 0;
    }

    // ---- Animation events ----

    public void Dazed()
    {
        hitsWhileDazed = 0;
        StartCoroutine(WakeUp());
    }

    private void canBeAttacked() => EnemycanBeAttacked = true;

    private void Attack()
    {
        if (!BattleIsOver) playerHealth.TakeDamage(EnemyhealthSerializableConst.singleHit);
    }

    // The idle animation still calls it. Update does not wait for that animation any more.
    public void leaveTheScene() { }

    public void OnDefeatedAnimationComplete()
    {
        GameProgress.Finish(); // the adventure is over, the next one starts from the beginning
        SceneFade.Load("EPILOGUE");
    }

    // The idle animation still calls it. BattleManager offers another try after a defeat.
    private void Restart() { }
}

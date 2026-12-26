using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>
/// The Forsaken Scholar: attacks, moves around the player, gets dazed by a photo of a special move and
/// takes hits of the sword. When he wakes up he is furious: no magic
/// works on him until his next spell is over, so the shield is needed. With every heart he loses he gets
/// faster, and with the last one he may attack twice in a row. The names of the private methods are used by the animation events.
/// </summary>
[RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
public class Scholar : MonoBehaviour
{
    private const float SecondsToPrepare = 8f; // to take the sword and the shield out of the bag
    private const float SecondsBetweenHeals = 4f;
    private const float SecondsOfImpact = 0.2f;
    private const float SecondsToFall = 0.25f; // from the photo until the sword can hit him
    private const float SecondsBetweenStrikes = 0.55f;
    private const float SecondsOfAttack = 3.35f; // of the animation, before he gets faster
    private const float SecondsToAnswer = 0.8f; // after a strike that he has stopped
    private const float SecondsBeforeSecondAttack = 0.3f;
    private const float ChanceOfSecondAttack = 0.4f;
    private const float SecondsOutOfSight = 1.5f;
    private const float SecondsUntilRevenge = 0.9f;

    // From three hearts to one
    private static readonly float[] Pace = { 1f, 1.2f, 1.4f };
    private static readonly Vector2[] Pause = { new Vector2(1.8f, 2.8f), new Vector2(1.3f, 2.2f), new Vector2(0.9f, 1.7f) };

    private static readonly int AttackState = Animator.StringToHash("atack");
    private static readonly int IdleState = Animator.StringToHash("idle");
    private static readonly int EntryDazedState = Animator.StringToHash("EntryDazed");
    private static readonly int DisappearState = Animator.StringToHash("disappear");
    private static readonly int DazedFlag = Animator.StringToHash("Dazed");
    private static readonly int LeaveTrigger = Animator.StringToHash("leave");

    [SerializeField] private Animator cloudAnimator;
    [SerializeField] private Animator defenceAnimator;
    [SerializeField] private HealthSettings enemySettings;
    [SerializeField] private HealthSettings playerSettings;
    [SerializeField] private Sprite impactPicture;

    private static readonly List<RaycastResult> TouchedUI = new List<RaycastResult>();

    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private ScholarSteps steps;
    private HeartHealth enemyHealth;
    private HeartHealth playerHealth;
    private Coroutine daze;
    private int hitsWhileDazed;
    private float nextAttackTime;
    private float attackEnds;
    private float nextStrikeTime;
    private float nextHealTime;
    private float seenAt;
    private bool attackedTwice;
    private float furyEnds;
    private bool leaving;

    public static Scholar Instance { get; private set; }

    /// <summary>He opens his mouth: the moment to raise the shield.</summary>
    public static event Action Attacking;

    public bool EnemycanBeAttacked { get; private set; }
    public bool IsDazed => daze != null;

    /// <summary>He has just woken up. The special moves wait until he has attacked.</summary>
    public bool IsFurious { get; private set; }

    public bool IsAttacking => Time.time < attackEnds;

    private static bool BattleIsOver => BattleManager.Instance == null || BattleManager.Instance.IsOver;

    /// <summary>0 with three hearts, 2 with the last one.</summary>
    public static int StageOf(float health, float max) => Mathf.Clamp(Mathf.FloorToInt((1f - health / max) * 3f + 0.001f), 0, 2);

    private int Stage => StageOf(enemyHealth.currentHealth, enemyHealth.Max);

    private void Awake()
    {
        Instance = this;
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        enemyHealth = GameObject.Find("EnemyManagerBar").GetComponent<HeartHealth>();
        playerHealth = GameObject.Find("PlayerManagerBar").GetComponent<HeartHealth>();
    }

    private void Start()
    {
        steps = GetComponentInParent<ScholarSteps>();
        SpecialMoves.Instance.Dazed += GetDazed;
        nextAttackTime = Time.time + SecondsToPrepare;
        nextHealTime = Time.time + SecondsBetweenHeals;
        seenAt = Time.time;
        BattleCall.Say("Open the <color=#C2185B>chest</color> and take your weapons!", 4f);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (SpecialMoves.Instance != null) SpecialMoves.Instance.Dazed -= GetDazed;
    }

    private void Update()
    {
        // The animator is off for a moment while the last hit is shown.
        if (enemyHealth.IsEmpty && animator.enabled) Leave();
        if (BattleIsOver) return;

        if (TryGetTouch(out Vector2 position) && !IsOverButton(position) && IsOverEnemy(position)) OnInteraction();

        if (!IsAttacking) animator.speed = 1f;
        if (IsFurious && Time.time > furyEnds) IsFurious = false;
        if (!IsDazed && !IsAttacking && Time.time >= nextAttackTime) BeginAttack();

        if (Time.time >= nextHealTime)
        {
            nextHealTime = Time.time + SecondsBetweenHeals;
            enemyHealth.Heal();
        }
        HelpToFindHim();
    }

    private void BeginAttack()
    {
        float pace = Pace[Stage];
        steps.Stop();
        animator.speed = pace;
        animator.CrossFadeInFixedTime(AttackState, 0.15f, 0, 0f);
        attackEnds = Time.time + SecondsOfAttack / pace;
        if (IsFurious) furyEnds = attackEnds;

        attackedTwice = !attackedTwice && Stage == 2 && Random.value < ChanceOfSecondAttack;
        nextAttackTime = attackEnds + (attackedTwice ? SecondsBeforeSecondAttack : Random.Range(Pause[Stage].x, Pause[Stage].y));
        if (!attackedTwice) StartCoroutine(MoveAfterAttack());
        Attacking?.Invoke();
    }

    private IEnumerator MoveAfterAttack()
    {
        yield return new WaitForSeconds(attackEnds - Time.time);
        if (!IsDazed && !BattleIsOver) steps.GoSomewhereElse();
    }

    private void HelpToFindHim()
    {
        int side = BattleGround.SideOf(Camera.main, transform.position);
        if (side == 0) seenAt = Time.time;
        if (Time.time - seenAt < SecondsOutOfSight) return;
        seenAt = Time.time;
        BattleCall.Say(side < 0 ? "He is on your <color=#C2185B>left</color>!" : "He is on your <color=#C2185B>right</color>!", 1.4f);
    }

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
        if (BattleIsOver || !sword.activeSelf || Time.time < nextStrikeTime) return; // bare hands do nothing

        if (EnemycanBeAttacked)
        {
            nextStrikeTime = Time.time + SecondsBetweenStrikes;
            StartCoroutine(ShowImpact());
            sword.GetComponent<WeaponMotion>().ShowHide();
            hitsWhileDazed++;
            enemyHealth.TakeDamage(playerSettings.singleHit);
        }
        else if (!IsDazed && !IsAttacking)
        {
            // He stops the sword with his magic and answers sooner.
            nextStrikeTime = Time.time + SecondsBetweenStrikes;
            nextAttackTime = Mathf.Min(nextAttackTime, Time.time + SecondsToAnswer);
            defenceAnimator.Play("defenceIn");
            sword.GetComponent<WeaponMotion>().ShowHide();
            BattleCall.Say("He blocks! <color=#C2185B>Daze</color> him first");
        }
    }

    private IEnumerator ShowImpact()
    {
        if (impactPicture == null) yield break;
        Sprite before = spriteRenderer.sprite;
        animator.enabled = false; // it would change the picture back at once
        spriteRenderer.sprite = impactPicture;
        yield return new WaitForSeconds(SecondsOfImpact);
        spriteRenderer.sprite = before;
        animator.enabled = true;
    }

    // At once: without hearts he must not start another spell.
    private void Leave()
    {
        if (leaving) return;
        leaving = true;
        steps.Stop();
        animator.speed = 1f;
        animator.CrossFadeInFixedTime(DisappearState, 0.25f);
        cloudAnimator.SetTrigger(LeaveTrigger);
    }

    // Also in the middle of a spell, which is broken then.
    private void GetDazed(SpecialMove move)
    {
        if (BattleIsOver) return;
        BattleCall.Say(IsAttacking ? "His spell is broken! <color=#C2185B>Strike!</color>" : "He is dazed! <color=#C2185B>Strike!</color>");
        if (daze != null) StopCoroutine(daze);
        daze = StartCoroutine(BeDazed(move));
    }

    private IEnumerator BeDazed(SpecialMove move)
    {
        attackEnds = 0f;
        attackedTwice = false;
        hitsWhileDazed = 0;
        steps.Stop();
        animator.speed = 1f;
        animator.SetBool(DazedFlag, true);
        animator.CrossFadeInFixedTime(EntryDazedState, 0.05f, 0, 0f);
        yield return new WaitForSeconds(SecondsToFall);

        EnemycanBeAttacked = true;
        float end = Time.time + move.secondsDazed;
        while (Time.time < end && hitsWhileDazed < move.hits) yield return null;
        EnemycanBeAttacked = false;
        while (!animator.enabled) yield return null; // the last hit is still shown

        animator.SetBool(DazedFlag, false);
        daze = null;
        if (enemyHealth.IsEmpty) yield break;
        animator.CrossFadeInFixedTime(IdleState, 0.2f, 0, 0f);
        IsFurious = true;
        furyEnds = float.PositiveInfinity;
        nextAttackTime = Time.time + SecondsUntilRevenge;
        BattleCall.Say("He is furious! Raise your <color=#C2185B>shield</color>");
    }

    // ---- Animation events ----

    private void Attack()
    {
        if (!IsAttacking) return; // the end of a broken spell must not hurt
        IsFurious = false;
        if (!BattleIsOver) playerHealth.TakeDamage(enemySettings.singleHit);
    }

    public void OnDefeatedAnimationComplete()
    {
        GameProgress.Finish(); // the adventure is over, the next one starts from the beginning
        SceneFade.Load("Epilogue");
    }

    // The animations still call these. The code above does not wait for them any more.
    public void Dazed() { }
    private void canBeAttacked() { }
    public void leaveTheScene() { }
    private void Restart() { }
}

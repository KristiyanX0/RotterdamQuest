using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The camera of the battle, as the tutorial draws it: open the camera, pick a special move and take a
/// photo of the Scholar while the magic is on the screen. That dazes him.
/// </summary>
public class SpecialMoves : MonoBehaviour
{
    public const float SecondsForPhoto = 2.2f;
    public const float SecondsForPerfectBlock = 3f;
    private const float SecondsOfFlash = 0.35f;

    [SerializeField] private SpecialMove[] moves;
    [SerializeField] private Button shutter;
    [SerializeField] private Button openCamera;
    [SerializeField] private GameObject cameraPanel;
    [SerializeField] private GameObject sideButtons;
    [SerializeField] private Sprite nothing; // an effect that does not play

    public static SpecialMoves Instance { get; private set; }

    /// <summary>The photo has caught him under the magic of this move.</summary>
    public event Action<SpecialMove> Dazed;

    public SpecialMove[] Moves => moves;

    /// <summary>The move whose magic is on the screen now.</summary>
    public SpecialMove Current { get; private set; }

    private CooldownClock[] clocks;
    private CooldownClock cameraClock;
    private float photoUntil;
    private bool panelWasOpen;
    private bool hasDazed;
    private Image flash;
    private float flashedAt = float.NegativeInfinity;

    private void Awake()
    {
        Instance = this;
        clocks = moves.Select(move => CooldownClock.Around(move.button, true)).ToArray();
        cameraClock = CooldownClock.Around(openCamera, false);
        foreach (SpecialMove move in moves) move.button.onClick.AddListener(() => Begin(move));
        shutter.onClick.AddListener(TakePhoto);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start() => BattleManager.Instance.PerfectBlock += OnPerfectBlock;

    private void Update()
    {
        float now = Time.time;
        if (Current != null)
        {
            if (now > photoUntil)
            {
                Current = null;
                ClearEffects();
                BattleCall.Say("Too late! Take the photo <color=#C2185B>during</color> the magic");
            }
            else KeepPlaying(Current);
        }

        // Nothing more can daze him while he is dazed, or before he has taken his revenge.
        Scholar enemy = Scholar.Instance;
        bool locked = enemy != null && (enemy.IsDazed || enemy.IsFurious);
        for (int i = 0; i < moves.Length; i++)
        {
            moves[i].button.interactable = Current == null && !locked && moves[i].IsReady(now);
            clocks[i].Show(moves[i].PartLeft(now), moves[i].SecondsLeft(now), locked);
        }
        SpecialMove next = moves.OrderBy(move => move.SecondsLeft(now)).First();
        cameraClock.Show(next.PartLeft(now), next.SecondsLeft(now), false);

        // The button that has to be pressed now cannot be missed.
        shutter.transform.localScale = Vector3.one * (Current == null ? 1f : 1.12f + 0.1f * Mathf.Sin(now * 14f));

        if (cameraPanel.activeInHierarchy != panelWasOpen)
        {
            panelWasOpen = !panelWasOpen;
            if (!panelWasOpen) Close();
            else if (!hasDazed) BattleCall.Say("Pick a <color=#C2185B>special move</color>");
        }
        if (flash != null)
        {
            float left = 1f - (now - flashedAt) / SecondsOfFlash;
            flash.color = new Color(1f, 1f, 1f, Mathf.Clamp01(left));
            flash.gameObject.SetActive(left > 0f);
        }
    }

    private void Begin(SpecialMove move)
    {
        if (BattleManager.Instance.IsOver || Current != null || !move.IsReady(Time.time)) return;
        move.Use(Time.time);
        Current = move;
        photoUntil = Time.time + SecondsForPhoto;
        BattleCall.Say("Take a <color=#C2185B>photo</color> now!", SecondsForPhoto);
    }

    private void TakePhoto()
    {
        if (BattleManager.Instance.IsOver) return;
        Flash();
        if (Current == null)
        {
            if (Scholar.Instance != null && Scholar.Instance.IsFurious) BattleCall.Say("He is furious! Use your <color=#C2185B>shield</color> first");
            else BattleCall.Say(moves.Any(move => move.IsReady(Time.time))
                ? "First pick a <color=#C2185B>special move</color>"
                : "Your special moves are resting");
            return;
        }
        if (!IsInPicture())
        {
            BattleCall.Say("He is not in the photo!", 1f); // there is still time for another one
            return;
        }
        SpecialMove move = Current;
        hasDazed = true;
        sideButtons.SetActive(true);
        cameraPanel.SetActive(false);
        Close();
        Dazed?.Invoke(move);
    }

    private static bool IsInPicture()
    {
        Scholar enemy = Scholar.Instance;
        return enemy != null && BattleGround.SideOf(Camera.main, enemy.transform.position) == 0;
    }

    private void Close()
    {
        panelWasOpen = false;
        Current = null;
        ClearEffects();
    }

    // Some effects are shorter than the time for the photo.
    private static void KeepPlaying(SpecialMove move)
    {
        foreach (SpecialMove.Show show in move.shows)
        {
            if (!show.animator.isActiveAndEnabled || show.animator.IsInTransition(0)) continue;
            if (!show.animator.GetCurrentAnimatorStateInfo(0).IsName(show.state)) show.animator.Play(show.state, 0, 0f);
        }
    }

    // A closed page keeps the last picture of its animations.
    private void ClearEffects()
    {
        foreach (SpecialMove move in moves)
            foreach (SpecialMove.Show show in move.shows)
            {
                if (show.animator.isActiveAndEnabled) show.animator.Rebind();
                show.animator.GetComponent<Image>().sprite = nothing;
            }
    }

    private void OnPerfectBlock()
    {
        foreach (SpecialMove move in moves) move.Hasten(SecondsForPerfectBlock);
        BattleCall.Say("<color=#C2185B>Perfect block!</color> Your moves rest less");
    }

    private void Flash()
    {
        if (flash == null)
        {
            flash = new GameObject("PhotoFlash", typeof(RectTransform)).AddComponent<Image>();
            flash.raycastTarget = false;
            RectTransform rect = flash.rectTransform;
            rect.SetParent(cameraPanel.GetComponentInParent<Canvas>(true).rootCanvas.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
        }
        flashedAt = Time.time;
        flash.gameObject.SetActive(true);
        flash.color = Color.white;
    }
}

using System;
using System.Collections;
using Solo.MOST_IN_ONE;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Moves the sword and the shield: how they are drawn from the bag, the strike and the raised shield.
/// "Hidden" means resting at the edge of the screen, where a part of it stays visible.
/// </summary>
[RequireComponent(typeof(Image))]
public class ObjectToggle : MonoBehaviour
{
    public enum Entrance { SpinUp, SlamDown }

    private struct Pose
    {
        public Vector2 position;
        public float angle;
        public float scale;

        public Pose(float x, float y, float angle, float scale = 1f)
        {
            position = new Vector2(x, y);
            this.angle = angle;
            this.scale = scale;
        }
    }

    [SerializeField] private RectTransform objectRect;

    // Where it rests at the edge of the screen
    public float offscreenPositionX = -300f;
    public float offscreenPositionY = 300f;
    public float animationDuration = 0.3f;
    public float rotationAngle = -33f;
    [SerializeField] private Entrance entrance = Entrance.SpinUp;

    private static readonly Color Cyan = new Color(0.31f, 0.9f, 1f, 0.55f);

    private Image image;
    private Pose shown;
    private Pose rest;
    private Pose now;

    public bool isHidden { get; private set; } = true;

    private void Awake()
    {
        image = GetComponent<Image>();
        if (objectRect == null) objectRect = (RectTransform)transform;
        shown = new Pose(objectRect.anchoredPosition.x, objectRect.anchoredPosition.y, objectRect.eulerAngles.z);
        rest = new Pose(offscreenPositionX, offscreenPositionY, rotationAngle);
    }

    private void OnEnable()
    {
        isHidden = true;
        image.raycastTarget = false; // the bag behind it stays usable while it flies in
        StartCoroutine(entrance == Entrance.SpinUp ? SpinUp() : SlamDown());
    }

    public void Toggle()
    {
        if (isHidden) Show();
        else Hide();
    }

    public void Show()
    {
        isHidden = false;
        Play(Move(shown, animationDuration * 1.4f, BackOut, 2));
    }

    public void Hide()
    {
        isHidden = true;
        Play(Move(rest, animationDuration * 1.6f, SmoothStep));
    }

    /// <summary>One strike: swings back a little, cuts to the other side and returns.</summary>
    public void ShowHide()
    {
        isHidden = true;
        Play(Strike());
    }

    private void Play(IEnumerator animation)
    {
        StopAllCoroutines();
        image.raycastTarget = entrance == Entrance.SlamDown; // only the shield is a button
        StartCoroutine(animation);
    }

    private IEnumerator Strike()
    {
        yield return Move(new Pose(rest.position.x + 30f, rest.position.y + 90f, rest.angle - 25f), 0.07f, SmoothStep);
        yield return Move(new Pose(shown.position.x - 170f, shown.position.y - 40f, shown.angle + 45f, 1.08f), 0.13f, EaseIn, 6);
        yield return new WaitForSeconds(0.05f);
        yield return Move(rest, 0.22f, SmoothStep);
    }

    // The sword flies up from below, turning, stops upright with a flash and goes to the hand.
    private IEnumerator SpinUp()
    {
        Set(new Pose(900f, -700f, 180f - 540f, 0.6f));
        yield return Move(new Pose(540f, 1060f, 180f, 1.15f), 0.42f, EaseOut, 7, true);
        Land();
        yield return Move(new Pose(540f, 1040f, 180f), 0.2f, SmoothStep);
        yield return Move(rest, 0.24f, SmoothStep, 3);
        Play(Move(rest, 0f, SmoothStep));
    }

    // The shield falls from above, big and heavy, hits the ground and goes to the hand.
    private IEnumerator SlamDown()
    {
        Set(new Pose(540f, 2500f, 25f, 1.7f));
        yield return Move(new Pose(540f, 900f, 0f), 0.26f, EaseIn, 5);
        Land();
        for (float time = 0f; time < 0.26f; time += Time.deltaTime)
        {
            float left = 1f - time / 0.26f;
            Set(new Pose(540f + Mathf.Sin(time * 75f) * 22f * left, 900f, Mathf.Sin(time * 60f) * 4f * left, 1f + 0.12f * left));
            yield return null;
        }
        yield return Move(rest, 0.24f, SmoothStep, 3);
        Play(Move(rest, 0f, SmoothStep));
    }

    private void Land()
    {
        WeaponSpark.Flash(image);
        WeaponSpark.Burst(objectRect);
        Most_HapticFeedback.Generate(Most_HapticFeedback.HapticTypes.MediumImpact);
    }

    /// <param name="shadows">How many fading copies it leaves on the way.</param>
    /// <param name="fullTurns">Turn all the way instead of the short way.</param>
    private IEnumerator Move(Pose target, float duration, Func<float, float> ease, int shadows = 0, bool fullTurns = false)
    {
        Pose start = now;
        int left = 0;
        for (float time = 0f; time < duration; time += Time.deltaTime)
        {
            float progress = time / duration;
            float eased = ease(progress);
            Set(new Pose
            {
                position = Vector2.LerpUnclamped(start.position, target.position, eased),
                angle = start.angle + (fullTurns ? target.angle - start.angle : Mathf.DeltaAngle(start.angle, target.angle)) * eased,
                scale = Mathf.LerpUnclamped(start.scale, target.scale, eased),
            });
            if (left < shadows && progress * shadows >= left)
            {
                WeaponSpark.Shadow(image, Cyan);
                left++;
            }
            yield return null;
        }
        Set(target);
    }

    private void Set(Pose pose)
    {
        now = pose;
        objectRect.anchoredPosition = pose.position;
        objectRect.localRotation = Quaternion.Euler(0f, 0f, pose.angle);
        objectRect.localScale = Vector3.one * pose.scale;
    }

    private static float SmoothStep(float t) => t * t * (3f - 2f * t);
    private static float EaseIn(float t) => t * t;
    private static float EaseOut(float t) => 1f - (1f - t) * (1f - t) * (1f - t);

    // Goes a little too far and comes back.
    private static float BackOut(float t)
    {
        t -= 1f;
        return 1f + t * t * (2.7f * t + 1.7f);
    }
}

using System.Collections;
using UnityEngine;

/// <summary>
/// The compass in the corner of the map. A touch opens and hides it, and a finger can pull it out or push
/// it back. It jumps out a little too far and settles, and its needle swings before it finds the north.
/// </summary>
public class CompassToggle : MonoBehaviour
{
    private const float ShowSeconds = 0.5f;
    private const float SmallSize = 0.8f;
    private const float FurthestPull = 1.06f;
    private const float FlickSpeed = 1.5f; // whole ways in a second

    [SerializeField] private RectTransform compassRect;
    public float offscreenPositionX = -500f;
    public float offscreenPositionY = -950f;
    public float animationDuration = 0.3f; // of hiding
    public float rotationAngle = 90f;

    private Vector2 shownPosition;
    private CompassPointerRotator needle;
    private float shown; // 0 is hidden in the corner, 1 is open, a little more is the jump
    private float pullSpeed;
    private float pulledAt;

    /// <summary>Open, or on the way there.</summary>
    public bool IsOpen { get; private set; }

    private Vector2 HiddenPosition => new Vector2(offscreenPositionX, offscreenPositionY);

    void Start()
    {
        if (compassRect == null) compassRect = GetComponent<RectTransform>();
        needle = FindAnyObjectByType<CompassPointerRotator>();
        shownPosition = compassRect.anchoredPosition;
        Place(0f, true);

        var drag = compassRect.gameObject.AddComponent<CompassDrag>();
        drag.Began += OnPullBegan;
        drag.Dragged += OnPulled;
        drag.Ended += OnReleased;
    }

    public void ToggleCompass() => MoveTo(!IsOpen);

    private void OnPullBegan()
    {
        StopAllCoroutines();
        pullSpeed = 0f;
    }

    private void OnPulled(Vector2 pixels)
    {
        Vector2 way = shownPosition - HiddenPosition;
        float step = Vector2.Dot(pixels / compassRect.parent.lossyScale.x, way) / way.sqrMagnitude;
        pullSpeed = Mathf.Lerp(pullSpeed, step / Mathf.Max(Time.unscaledDeltaTime, 0.001f), 0.5f);
        pulledAt = Time.unscaledTime;
        Place(Mathf.Clamp(shown + step, 0f, FurthestPull), false);
    }

    private void OnReleased()
    {
        // A finger that rested before it let go did not flick.
        bool rested = Time.unscaledTime - pulledAt > 0.1f;
        MoveTo(StaysOpen(shown, rested ? 0f : pullSpeed));
    }

    /// <summary>A quick flick decides, otherwise the nearer place.</summary>
    public static bool StaysOpen(float shown, float speed) =>
        Mathf.Abs(speed) > FlickSpeed ? speed > 0f : shown > 0.5f;

    private void MoveTo(bool open)
    {
        if (open && !IsOpen && needle != null) needle.Swing();
        IsOpen = open;
        StopAllCoroutines();
        StartCoroutine(Move(open));
    }

    private IEnumerator Move(bool open)
    {
        float from = shown;
        float seconds = open ? ShowSeconds : animationDuration;
        for (float time = 0f; time < seconds; time += Time.deltaTime)
        {
            float t = time / seconds;
            if (open) Place(Mathf.LerpUnclamped(from, 1f, ObjectToggle.BackOut(t)), from < 0.1f);
            else Place(Mathf.Lerp(from, 0f, Mathf.SmoothStep(0f, 1f, t)), from > 0.9f);
            yield return null;
        }
        Place(open ? 1f : 0f, true);
    }

    /// <param name="shrinks">Smaller on the way between the two places, but not under a finger.</param>
    private void Place(float amount, bool shrinks)
    {
        shown = amount;
        compassRect.anchoredPosition = Vector2.LerpUnclamped(HiddenPosition, shownPosition, amount);
        compassRect.localRotation = Quaternion.Euler(0f, 0f, rotationAngle * (1f - amount));
        float middle = shrinks ? Mathf.Clamp01(amount) * Mathf.Clamp01(1f - amount) * 4f : 0f;
        compassRect.localScale = Vector3.one * Mathf.Lerp(1f, SmallSize, middle);
    }
}

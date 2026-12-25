using UnityEngine;

/// <summary>
/// The picture over the camera in the last quest: the stone stands on the ground and the sword is pulled out of it.
/// The front of the stone hides the part of the blade that is still inside.
/// </summary>
public class SwordFromStone : MonoBehaviour
{
    private const float ShakeSeconds = 0.55f;
    private const float PullSeconds = 0.75f;
    private const float HoldSeconds = 3f; // time to press the camera
    private const float Height = 440f; // the blade is 390 deep
    private const float ShakeWidth = 5f;
    private const float FloatHeight = 14f;

    [SerializeField] private RectTransform sword;

    private Vector2 inStone;
    private float age;

    private void Awake() => inStone = sword.anchoredPosition;

    private void OnEnable() => Show(false);

    /// <summary>Called by the button of the effect.</summary>
    public void Play()
    {
        age = 0f;
        Place();
        Show(true);
    }

    private void Update()
    {
        if (!sword.gameObject.activeSelf) return;
        age += Time.unscaledDeltaTime;
        Place();
        if (age > ShakeSeconds + PullSeconds + HoldSeconds) Show(false);
    }

    private void Show(bool visible)
    {
        foreach (Transform part in transform) part.gameObject.SetActive(visible);
    }

    private void Place() => sword.anchoredPosition = inStone + Offset(age);

    /// <summary>First it is stuck, then it comes out faster and faster, and then it hangs in the air.</summary>
    public static Vector2 Offset(float seconds)
    {
        if (seconds < ShakeSeconds) return new Vector2(Mathf.Sin(seconds * 50f) * ShakeWidth, 0f);
        float pull = (seconds - ShakeSeconds) / PullSeconds;
        if (pull < 1f) return new Vector2(0f, pull * pull * (3f - 2f * pull) * Height);
        return new Vector2(0f, Height + Mathf.Sin((seconds - ShakeSeconds - PullSeconds) * 2.5f) * FloatHeight);
    }
}

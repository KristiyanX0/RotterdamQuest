using UnityEngine;

/// <summary>Turns the needle of the compass to the north.</summary>
public class CompassPointerRotator : MonoBehaviour
{
    private const float FollowSpeed = 2.5f;
    private const float SmallestTurn = 5f; // the sensor trembles

    private const float SwingDegrees = 50f;
    private const float SwingsPerSecond = 1.6f;
    private const float SwingFade = 2.2f;
    private const float SwingSeconds = 2.5f;

    public RectTransform pointerTransform;

    private float heading;
    private float swingAge = SwingSeconds;

    void Start() => Input.compass.enabled = true;

    /// <summary>The needle was shaken: it swings around the north until it rests.</summary>
    public void Swing() => swingAge = 0f;

    void Update()
    {
        float target = Input.compass.enabled ? Input.compass.trueHeading : heading;
        if (Mathf.Abs(Mathf.DeltaAngle(heading, target)) >= SmallestTurn)
            heading = Mathf.LerpAngle(heading, target, Time.deltaTime * FollowSpeed);

        swingAge = Mathf.Min(swingAge + Time.deltaTime, SwingSeconds);
        pointerTransform.localEulerAngles = new Vector3(0f, 0f, heading + SwingAt(swingAge));
    }

    public static float SwingAt(float age) => age >= SwingSeconds ? 0f
        : SwingDegrees * Mathf.Exp(-SwingFade * age) * Mathf.Cos(2f * Mathf.PI * SwingsPerSecond * age);
}

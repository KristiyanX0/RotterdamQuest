using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Added to the Scholar when the battle begins. If AR finds the real ground later than that, or measures
/// it better, he glides to it instead of floating in the air. When the ground is sure, the search is
/// switched off, because it takes much of the battery.
/// </summary>
public class StandOnGround : MonoBehaviour
{
    private const float SmallestStep = 0.04f; // metres; less is not worth a movement
    private const float MetresPerSecond = 1.5f;
    private const float SecondsBetweenLooks = 0.25f;
    private const float SecondsUntilSure = 10f;

    private ARPlaneManager planes;
    private Transform phone;
    private float lift; // of his middle over the ground
    private float target;
    private float nextLook;
    private float foundAt = -1f;

    public void Begin(ARPlaneManager planes, Transform phone, float lift)
    {
        this.planes = planes;
        this.phone = phone;
        this.lift = lift;
        target = transform.position.y;
    }

    private void Update()
    {
        if (planes != null && planes.enabled && Time.unscaledTime >= nextLook)
        {
            nextLook = Time.unscaledTime + SecondsBetweenLooks;
            Look();
        }
        Vector3 position = transform.position;
        if (Mathf.Approximately(position.y, target)) return;
        position.y = Mathf.MoveTowards(position.y, target, MetresPerSecond * Time.unscaledDeltaTime);
        transform.position = position;
    }

    private void Look()
    {
        float? ground = BattleGround.Find(planes, phone.position.y);
        if (!ground.HasValue) return;
        if (Mathf.Abs(ground.Value + lift - target) > SmallestStep) target = ground.Value + lift;

        if (foundAt < 0f) foundAt = Time.unscaledTime;
        else if (Time.unscaledTime - foundAt > SecondsUntilSure) planes.requestedDetectionMode = PlaneDetectionMode.None;
    }
}

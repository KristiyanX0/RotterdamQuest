using UnityEngine;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// The Scholar does not stand still: between his spells he glides to another place around the player.
/// With AR the player has to turn after him. Without it the picture cannot turn, so he stays on the screen.
/// </summary>
public class ScholarSteps : MonoBehaviour
{
    private const float MetresPerSecond = 1.3f;

    private Transform phone;
    private Vector3 ahead; // where he stood in the beginning
    private Vector3 target;

    public bool IsMoving => FlatDistance(transform.position, target) > 0.02f;

    public void Begin(Transform phone)
    {
        this.phone = phone;
        ahead = Vector3.ProjectOnPlane(transform.position - phone.position, Vector3.up).normalized;
        target = transform.position;
    }

    public void GoSomewhereElse()
    {
        bool canTurn = ARSession.state == ARSessionState.SessionTracking;
        target = Place(phone.position, ahead, canTurn, Random.value, Random.value);
    }

    public void Stop() => target = transform.position;

    /// <param name="side">0 is the farthest place on the left, 1 on the right.</param>
    /// <param name="depth">0 is the nearest place, 1 the farthest.</param>
    public static Vector3 Place(Vector3 player, Vector3 ahead, bool canTurn, float side, float depth)
    {
        float angle = Mathf.Lerp(-1f, 1f, side) * (canTurn ? 32f : 3.5f);
        float distance = BattleGround.Distance + Mathf.Lerp(canTurn ? -0.7f : 0f, canTurn ? 1f : 0.6f, depth);
        return player + Quaternion.AngleAxis(angle, Vector3.up) * ahead * distance;
    }

    private void Update()
    {
        if (phone == null) return;
        Vector3 position = transform.position;
        var goal = new Vector3(target.x, position.y, target.z); // the height belongs to StandOnGround
        transform.position = Vector3.MoveTowards(position, goal, MetresPerSecond * Time.deltaTime);
        Vector3 away = Vector3.ProjectOnPlane(transform.position - phone.position, Vector3.up);
        if (away.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(away); // he looks at the player
    }

    private static float FlatDistance(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Where the Scholar stands. The player does not have to aim at a surface and wait: he stands in front
/// of the player at once, on the ground a phone in the hand usually has below it. As soon as AR knows
/// any piece of the real ground, that height is used, wherever on the screen it lies.
/// </summary>
public static class BattleGround
{
    public const float Distance = 4.5f; // metres from the player: he and his cloud fit on the screen
    public const float UsualHeight = 1.4f; // of a phone in the hand

    // A shelf next to the phone or something under a glass floor is not the ground.
    private const float NearestGround = 0.5f;
    private const float FarthestGround = 2.5f;
    private const float SmallestSurface = 0.1f; // square metres
    private const float PartOfBiggest = 0.2f;

    private static readonly List<(float height, float area)> Surfaces = new List<(float, float)>();

    /// <summary>The height of the real ground, or nothing while AR has not found it.</summary>
    public static float? Find(ARPlaneManager planes, float phoneHeight)
    {
        Surfaces.Clear();
        if (planes == null) return null;
        foreach (ARPlane plane in planes.trackables)
        {
            if (plane.alignment != PlaneAlignment.HorizontalUp || plane.subsumedBy != null) continue;
            Surfaces.Add((plane.center.y, plane.size.x * plane.size.y));
        }
        return Pick(Surfaces, phoneHeight);
    }

    /// <summary>The lowest surface that is not a crumb next to the others: under a table lies the floor.</summary>
    public static float? Pick(IReadOnlyList<(float height, float area)> surfaces, float phoneHeight)
    {
        float biggest = 0f;
        foreach ((float height, float area) in surfaces)
            if (CanBeGround(height, phoneHeight)) biggest = Mathf.Max(biggest, area);

        float? ground = null;
        foreach ((float height, float area) in surfaces)
        {
            if (!CanBeGround(height, phoneHeight) || area < Mathf.Max(SmallestSurface, biggest * PartOfBiggest)) continue;
            if (!ground.HasValue || height < ground.Value) ground = height;
        }
        return ground;
    }

    private static bool CanBeGround(float height, float phoneHeight) =>
        phoneHeight - height >= NearestGround && phoneHeight - height <= FarthestGround;

    /// <summary>The way the player faces, without looking up or down. Works for a phone that lies flat too.</summary>
    public static Vector3 Ahead(Transform phone)
    {
        Vector3 ahead = Vector3.ProjectOnPlane(phone.forward, Vector3.up);
        if (ahead.sqrMagnitude < 0.03f) // about 10 degrees from straight down or up
            ahead = Vector3.ProjectOnPlane(phone.forward.y < 0f ? phone.up : -phone.up, Vector3.up);
        return ahead.sqrMagnitude < 0.0001f ? Vector3.forward : ahead.normalized;
    }

    /// <summary>How high the middle of the figure is when its feet are on the ground. The box for the touches ends at the feet.</summary>
    public static float LiftOf(GameObject figure)
    {
        BoxCollider body = figure.GetComponentInChildren<BoxCollider>(true);
        Vector3 feet = body.transform.TransformPoint(body.center + Vector3.down * body.size.y / 2f);
        return figure.transform.position.y - feet.y;
    }

    public static Vector3 InFrontOf(Transform phone, float ground)
    {
        Vector3 place = phone.position + Ahead(phone) * Distance;
        place.y = ground;
        return place;
    }

    /// <summary>Where the player has to turn to see this place: -1 left, 1 right, 0 when it is on the screen.</summary>
    public static int SideOf(Camera camera, Vector3 place)
    {
        Vector3 seen = camera.WorldToViewportPoint(place);
        if (seen.z > 0f && seen.x > 0f && seen.x < 1f && seen.y > 0f && seen.y < 1f) return 0;
        return camera.transform.InverseTransformPoint(place).x < 0f ? -1 : 1;
    }
}

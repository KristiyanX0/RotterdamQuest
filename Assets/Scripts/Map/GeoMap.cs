using UnityEngine;

/// <summary>
/// Converts between GPS coordinates and positions on the drawn map.
/// The player and the markers both use it, so they always agree with each other.
/// </summary>
public readonly struct GeoMap
{
    // The city is drawn slightly north of where the corner coordinates put it.
    // Tuned on location by the authors.
    public const float DrawnNorthShift = 0.025f;

    /// <summary>x is longitude, y is latitude.</summary>
    public readonly Vector2 BottomLeft;
    public readonly Vector2 TopRight;

    public GeoMap(Vector2 cornerA, Vector2 cornerB)
    {
        // Some cities had their corners swapped, which turned the map upside down.
        BottomLeft = Vector2.Min(cornerA, cornerB);
        TopRight = Vector2.Max(cornerA, cornerB);
    }

    public bool IsValid => TopRight.x > BottomLeft.x && TopRight.y > BottomLeft.y;

    public bool Contains(float longitude, float latitude) =>
        longitude >= BottomLeft.x && longitude <= TopRight.x &&
        latitude >= BottomLeft.y && latitude <= TopRight.y;

    /// <summary>Position on the map image: (0,0) is the bottom left corner, (1,1) the top right.</summary>
    public Vector2 ToNormalized(float longitude, float latitude)
    {
        if (!IsValid) return new Vector2(0.5f, 0.5f);
        return new Vector2(
            (longitude - BottomLeft.x) / (TopRight.x - BottomLeft.x),
            (latitude - BottomLeft.y) / (TopRight.y - BottomLeft.y) + DrawnNorthShift);
    }

    /// <summary>Offset from the pivot of a map with the given size.</summary>
    public Vector2 ToLocal(float longitude, float latitude, Vector2 mapSize, Vector2 pivot) =>
        Vector2.Scale(ToNormalized(longitude, latitude) - pivot, mapSize);

    /// <summary>The cities the game was tested in. Unknown numbers fall back to Rotterdam.</summary>
    public static GeoMap ForCity(int city)
    {
        switch (city)
        {
            case 1: // Studentski grad
                return new GeoMap(new Vector2(23.336951f, 42.644877f), new Vector2(23.345809f, 42.654092f));
            case 2: // Rotterdam-West
                return new GeoMap(new Vector2(4.409512f, 51.911768f), new Vector2(4.434574f, 51.922912f));
            case 3: // Plovdiv
                return new GeoMap(new Vector2(24.743331f, 42.126500f), new Vector2(24.751009f, 42.131064f));
            case 4: // Plovdiv 2
                return new GeoMap(new Vector2(24.726873f, 42.135300f), new Vector2(24.739490f, 42.123078f));
            case 5: // FMI
                return new GeoMap(new Vector2(23.326639f, 42.677222f), new Vector2(23.335972f, 42.671500f));
            default:
                if (city != 0) Debug.LogWarning("Unknown city " + city + ", using Rotterdam Center.");
                return new GeoMap(new Vector2(4.4619188983712155f, 51.907064240306546f),
                                  new Vector2(4.494258011211837f, 51.927907343742206f));
        }
    }
}

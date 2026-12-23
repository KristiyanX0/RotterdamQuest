using UnityEngine;

/// <summary>
/// Where each step of the main quest ends, from the authors' document "Coordinates".
/// The index is the step in the SequenceManager of IN_GAME_SCENE.
/// </summary>
public static class QuestRoute
{
    /// <summary>How close to the place counts as being there. Phones are often 10 m off between buildings.</summary>
    public const float ArrivalMeters = 18f;

    /// <summary>x is longitude, y is latitude. Steps without a place (photos, rewards, side quests) return null.</summary>
    public static Vector2? EndOf(int step)
    {
        switch (step)
        {
            case 0: return Place(51.91713103814972, 4.473302878465403);  // Santa statue
            case 1:
            case 2: return Place(51.91661370631506, 4.473901704310592);  // keep to the south-east
            case 3:
            case 4: return Place(51.91630226310168, 4.4741266746023385); // Trash Goblin
            case 11:
            case 12: return Place(51.91585714130731, 4.474589228003611); // keep to the south-east
            case 13:
            case 14: return Place(51.915436085636536, 4.474904387563827); // Baby Basilisks
            case 15: return Place(51.915118016365575, 4.475142205027946); // Forbidden Alley of Taverns
            case 22: return Place(51.91628893703737, 4.480050794825364); // winds from the north-east
            case 23: return Place(51.91627239284326, 4.48012857889695);  // Ladder of Lost Souls
            case 24: return Place(51.916315407735084, 4.4817486331400636); // keep to the north-east
            case 25:
            case 26: return Place(51.916383238825105, 4.48256670689012); // Iron Dragon
            case 33: return Place(51.9122751370563, 4.482714228386267);  // your goal lays in the south
            case 34: return Place(51.911875557357135, 4.483021341317925); // Dragon's Egg
            default: return null;
        }
    }

    private static Vector2 Place(double latitude, double longitude) => new Vector2((float)longitude, (float)latitude);

    public static float MetersBetween(Vector2 a, Vector2 b)
    {
        const float metersPerDegree = 111320f;
        float north = (b.y - a.y) * metersPerDegree;
        float east = (b.x - a.x) * metersPerDegree * Mathf.Cos(a.y * Mathf.Deg2Rad);
        return Mathf.Sqrt(north * north + east * east);
    }
}

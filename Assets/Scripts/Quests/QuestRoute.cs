using UnityEngine;

/// <summary>
/// Where each step of the main quest ends, from the authors' document "Coordinates".
/// The index is the step in the SequenceManager of the scene Adventure.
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

    /// <summary>
    /// Directions may be read again. Finished quests, rewards and side quests may not be opened again.
    /// </summary>
    public static bool MayGoBack(int step) => step > 0 && EndOf(step - 1).HasValue;

    // The step that ends at each place on the way, and the line on the map that the place belongs to.
    // Lines: Santa to the Alley, to the Ladder, to the Iron Dragon, to the Dragon's Egg.
    private static readonly int[] PlaceSteps = { 0, 2, 4, 12, 14, 15, 22, 24, 26, 33, 34 };
    private static readonly int[] LegEnds = { 5, 6, 8, 10 }; // indexes in PlaceSteps
    private const float FarFromRouteMeters = 150f;

    /// <summary>
    /// How much of the route is behind the player: 1.5 is the first line and half of the second.
    /// The finished steps count, and the position between the last place and the next one.
    /// </summary>
    public static float Walked(int step, Vector2? position)
    {
        int last = -1; // the last place the player has reached
        while (last + 1 < PlaceSteps.Length && PlaceSteps[last + 1] < step) last++;
        if (last < 0) return 0f;
        if (last == PlaceSteps.Length - 1) return LegEnds.Length;

        float onTheWay = 0f;
        if (position.HasValue)
        {
            Vector2 from = EndOf(PlaceSteps[last]).Value, to = EndOf(PlaceSteps[last + 1]).Value;
            float squash = Mathf.Cos(from.y * Mathf.Deg2Rad); // a degree of longitude is shorter
            Vector2 way = Vector2.Scale(to - from, new Vector2(squash, 1f));
            Vector2 done = Vector2.Scale(position.Value - from, new Vector2(squash, 1f));
            onTheWay = Mathf.Clamp01(Vector2.Dot(done, way) / way.sqrMagnitude);
            if (MetersBetween(position.Value, Vector2.Lerp(from, to, onTheWay)) > FarFromRouteMeters) onTheWay = 0f;
        }
        return Mathf.Lerp(LineAt(last), LineAt(last + 1), onTheWay);
    }

    /// <summary>What is filled when the player stands at the end of this step.</summary>
    public static float WalkedAtMost(int step)
    {
        for (int i = 0; i < PlaceSteps.Length; i++) if (PlaceSteps[i] >= step) return LineAt(i);
        return LegEnds.Length;
    }

    private static float LineAt(int place)
    {
        int leg = 0;
        while (LegEnds[leg] < place) leg++;
        int start = leg == 0 ? 0 : LegEnds[leg - 1];
        return leg + MetersAlong(start, place) / MetersAlong(start, LegEnds[leg]);
    }

    private static float MetersAlong(int from, int to)
    {
        float meters = 0f;
        for (int i = from; i < to; i++) meters += MetersBetween(EndOf(PlaceSteps[i]).Value, EndOf(PlaceSteps[i + 1]).Value);
        return meters;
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

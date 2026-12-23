using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Saves how far the player got. The walk through the city takes hours and the phone
/// often closes the game in the meantime.
/// </summary>
public static class GameProgress
{
    private const string StepKey = "progress.step";
    private const string ItemsKey = "progress.items";
    private const string MarkersKey = "progress.markers";

    public static int Step => PlayerPrefs.GetInt(StepKey, 0);
    public static bool HasStarted => Step > 0;

    public static void SetStep(int step)
    {
        PlayerPrefs.SetInt(StepKey, step);
        PlayerPrefs.Save();
    }

    public static IReadOnlyList<string> Items => ReadList(ItemsKey);

    public static void SetItems(IEnumerable<string> names)
    {
        PlayerPrefs.SetString(ItemsKey, string.Join("|", names));
        PlayerPrefs.Save();
    }

    public static IReadOnlyList<int> Markers =>
        ReadList(MarkersKey).Select(text => int.TryParse(text, out int id) ? id : -1).Where(id => id >= 0).ToList();

    public static void AddMarker(int id)
    {
        List<int> markers = Markers.ToList();
        if (markers.Contains(id)) return;
        markers.Add(id);
        PlayerPrefs.SetString(MarkersKey, string.Join("|", markers));
        PlayerPrefs.Save();
    }

    /// <summary>Forgets everything, the discovered places too. Settings such as sound are kept.</summary>
    public static void Reset()
    {
        PlayerPrefs.DeleteKey(MarkersKey);
        Finish();
    }

    /// <summary>The next adventure starts from the beginning. The discovered places stay in the Side Quests list.</summary>
    public static void Finish()
    {
        PlayerPrefs.DeleteKey(StepKey);
        PlayerPrefs.DeleteKey(ItemsKey);
        PlayerPrefs.Save();
    }

    private static List<string> ReadList(string key) =>
        PlayerPrefs.GetString(key, "").Split('|').Where(text => text.Length > 0).ToList();
}

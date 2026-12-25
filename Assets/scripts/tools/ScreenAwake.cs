using UnityEngine;

/// <summary>
/// Keeps the screen on while the player walks or looks around without touching it.
/// Android carries the change out a moment later. When the game is closing, Unity is gone by then
/// and the game crashes, so nothing is changed any more: the setting ends with the game anyway.
/// </summary>
public static class ScreenAwake
{
    public static bool Closing { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Begin()
    {
        Closing = false;
        Application.quitting -= OnQuitting;
        Application.quitting += OnQuitting;
    }

    public static void OnQuitting() => Closing = true;

    public static void Keep(bool on)
    {
        if (!Closing) Screen.sleepTimeout = on ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
    }
}

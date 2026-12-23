using UnityEngine;

/// <summary>Settings of the whole game, applied before the first scene.</summary>
public static class AppSetup
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Apply()
    {
        // Without this phones run at 30 frames per second and the animations look choppy.
        Application.targetFrameRate = 60;

        // Every log line on a phone collects a stack trace. Players do not read them.
        if (!Debug.isDebugBuild) Debug.unityLogger.filterLogType = LogType.Warning;
    }
}

using System;
using System.Collections;
using UnityEngine;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

/// <summary>
/// One place for asking the player for access to the camera and the location.
/// Waits for the real answer from the system dialog instead of guessing with a timer.
/// </summary>
public static class DevicePermissions
{
    public enum Kind { Location, Camera }

    // Android shows only one permission dialog at a time and cancels the others.
    private static bool _dialogOpen;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _dialogOpen = false;

    public static bool Has(Kind kind)
    {
#if UNITY_EDITOR
        return true;
#elif UNITY_ANDROID
        if (kind == Kind.Camera)
            return Permission.HasUserAuthorizedPermission(Permission.Camera);
        // From Android 12 the player may allow only the approximate location.
        return Permission.HasUserAuthorizedPermission(Permission.FineLocation)
            || Permission.HasUserAuthorizedPermission(Permission.CoarseLocation);
#elif UNITY_IOS
        // iOS asks for the location by itself when the location service starts.
        return kind == Kind.Location || Application.HasUserAuthorization(UserAuthorization.WebCam);
#else
        return true;
#endif
    }

    /// <summary>Asks for the permission if needed. The callback gets true when access is allowed.</summary>
    public static IEnumerator Request(Kind kind, Action<bool> onAnswer)
    {
        // The screen that asked may have closed before its answer, so do not wait forever.
        float idle = 0f;
        while (_dialogOpen && idle < 3f)
        {
            idle = Application.isFocused ? idle + Time.unscaledDeltaTime : 0f;
            yield return null;
        }
        _dialogOpen = false;

        if (Has(kind))
        {
            onAnswer(true);
            yield break;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        _dialogOpen = true;
        string[] permissions = kind == Kind.Camera
            ? new[] { Permission.Camera }
            : new[] { Permission.FineLocation, Permission.CoarseLocation };

        int answers = 0;
        var callbacks = new PermissionCallbacks();
        callbacks.PermissionGranted += _ => answers++;
        callbacks.PermissionDenied += _ => answers++;
        callbacks.PermissionDeniedAndDontAskAgain += _ => answers++;
        Permission.RequestUserPermissions(permissions, callbacks);

        // If the dialog is dismissed without an answer the callbacks may never come:
        // stop waiting once the game has had the focus back for a moment.
        yield return new WaitForSecondsRealtime(0.5f);
        float focusedFor = 0f;
        while (answers < permissions.Length && focusedFor < 1.5f)
        {
            focusedFor = Application.isFocused ? focusedFor + Time.unscaledDeltaTime : 0f;
            yield return null;
        }
        _dialogOpen = false;
#elif UNITY_IOS && !UNITY_EDITOR
        _dialogOpen = true;
        yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
        _dialogOpen = false;
#endif
        onAnswer(Has(kind));
    }

    /// <summary>Opens the settings page of the game, where a refused permission can be allowed.</summary>
    public static void OpenAppSettings()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        OpenAndroidSettings("android.settings.APPLICATION_DETAILS_SETTINGS", true);
#elif UNITY_IOS && !UNITY_EDITOR
        Application.OpenURL("app-settings:");
#endif
    }

    /// <summary>Opens the page where the location of the whole phone is switched on.</summary>
    public static void OpenLocationSettings()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        OpenAndroidSettings("android.settings.LOCATION_SOURCE_SETTINGS", false);
#else
        OpenAppSettings();
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private static void OpenAndroidSettings(string action, bool forThisApp)
    {
        try
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var intent = new AndroidJavaObject("android.content.Intent", action))
            {
                if (forThisApp)
                {
                    using (var uriClass = new AndroidJavaClass("android.net.Uri"))
                    using (var uri = uriClass.CallStatic<AndroidJavaObject>("parse", "package:" + Application.identifier))
                    using (intent.Call<AndroidJavaObject>("setData", uri)) { }
                }
                activity.Call("startActivity", intent);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Could not open the settings page: " + e.Message);
        }
    }
#endif
}

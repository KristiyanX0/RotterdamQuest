using System.Collections;
using UnityEngine;

/// <summary>
/// Owns the GPS of the phone: asks for access, starts the service, recovers when the player
/// switches the location on later, and switches the GPS off when no screen needs it.
/// </summary>
public class PlayerLocation : MonoBehaviour
{
    public enum State { Off, AskingPermission, PermissionDenied, SwitchedOff, Starting, Running, Failed }

    private const float AccuracyMeters = 5f;
    private const float UpdateDistanceMeters = 2f;
    private const float StartTimeoutSeconds = 30f;
    private const float RetrySeconds = 10f;

    private static PlayerLocation _instance;

    public static State Status { get; private set; } = State.Off;

    /// <summary>Position used in the Editor, where there is no GPS. x is longitude, y is latitude.</summary>
    public static Vector2? Simulated { get; set; }

    private int _users;
    private bool _askedPlayer;
    private Coroutine _loop;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
        Status = State.Off;
        Simulated = null;
    }

    /// <summary>Call when a screen that shows the location opens. Pair it with <see cref="Release"/>.</summary>
    public static void Acquire()
    {
        if (_instance == null)
        {
            var host = new GameObject("PlayerLocation");
            DontDestroyOnLoad(host);
            _instance = host.AddComponent<PlayerLocation>();
        }
        _instance._users++;
        if (_instance._loop == null) _instance._loop = _instance.StartCoroutine(_instance.Run());
    }

    public static void Release()
    {
        if (_instance == null || _instance._users == 0) return;
        if (--_instance._users == 0) _instance.Shutdown();
    }

    /// <summary>How many metres the phone may be away from the position it gives.</summary>
    public static float Accuracy => Simulated.HasValue ? 0f : Input.location.lastData.horizontalAccuracy;

    public static bool TryGet(out float longitude, out float latitude)
    {
        if (Simulated.HasValue)
        {
            longitude = Simulated.Value.x;
            latitude = Simulated.Value.y;
            return true;
        }

        longitude = latitude = 0f;
        if (Input.location.status != LocationServiceStatus.Running) return false;

        LocationInfo info = Input.location.lastData;
        if (info.timestamp <= 0) return false; // running, but no position yet
        longitude = info.longitude;
        latitude = info.latitude;
        return true;
    }

    private void Shutdown()
    {
        if (_loop != null) StopCoroutine(_loop);
        _loop = null;
        Input.location.Stop();
        Status = State.Off;
    }

    private IEnumerator Run()
    {
        var retry = new WaitForSecondsRealtime(1f);

        while (true)
        {
            if (Application.isEditor)
            {
                Status = State.Running;
                yield return null;
                continue;
            }

            bool allowed = DevicePermissions.Has(DevicePermissions.Kind.Location);
            if (!allowed && !_askedPlayer)
            {
                _askedPlayer = true;
                Status = State.AskingPermission;
                yield return DevicePermissions.Request(DevicePermissions.Kind.Location, ok => allowed = ok);
                if (!allowed) ExplainPermission();
            }
            if (!allowed)
            {
                Status = State.PermissionDenied;
                yield return retry; // notices when the player allows it from the settings
                continue;
            }

            if (!Input.location.isEnabledByUser)
            {
                if (Status != State.SwitchedOff) ExplainSwitchedOff();
                Status = State.SwitchedOff;
                yield return retry;
                continue;
            }

            Status = State.Starting;
            Input.location.Start(AccuracyMeters, UpdateDistanceMeters);
            float waited = 0f;
            while (Input.location.status == LocationServiceStatus.Initializing && waited < StartTimeoutSeconds)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            if (Input.location.status == LocationServiceStatus.Running)
            {
                Status = State.Running;
                while (Input.location.status == LocationServiceStatus.Running && Input.location.isEnabledByUser)
                    yield return retry;
            }
            else
            {
                Status = State.Failed;
                Debug.LogWarning("The location service did not start: " + Input.location.status);
                Input.location.Stop();
                yield return new WaitForSecondsRealtime(RetrySeconds);
            }
        }
    }

    private static void ExplainPermission()
    {
        GameDialog.Show("Where are you, traveller?",
            "The map needs your location to guide you through Rotterdam. You can allow it in the settings of the game.",
            "Open settings", DevicePermissions.OpenAppSettings,
            "Play without it", null,
            () => DevicePermissions.Has(DevicePermissions.Kind.Location));
    }

    private static void ExplainSwitchedOff()
    {
        GameDialog.Show("Location is off",
            "Turn on the location of your phone to see yourself on the map.",
            "Open settings", DevicePermissions.OpenLocationSettings,
            "Play without it", null,
            () => Input.location.isEnabledByUser);
    }
}

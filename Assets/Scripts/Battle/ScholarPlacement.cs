using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// The moment before the battle: shows as a shadow where the Scholar will stand, and puts him there.
/// The battle can begin at once, also without AR. AR only makes the height of the ground better, see <see cref="BattleGround"/>.
/// </summary>
public class ScholarPlacement : MonoBehaviour
{
    public GameObject prefab; // Prefab to instantiate
    public GameObject placementIndicator; // Placement indicator
    public Camera arCamera; // Assign the AR camera in the Inspector
    [SerializeField] private TMP_Text advice; // the sign under the shadow

    private const float GroundMetresPerSecond = 3f;
    private const float SecondsBeforeAdvice = 1.5f; // every phone needs a moment to begin

    private ARPlaneManager planes;
    private SpriteRenderer shadow;
    private float? ground;
    private float lift; // of the middle of the figure over the ground
    private string instruction;
    private float lostSince;

    // Black alone is not seen in the evening, when the game is played.
    private static readonly Color Dark = new Color(0f, 0f, 0f, 0.55f);
    private static readonly Color Glow = new Color(0.31f, 0.9f, 1f, 0.5f);
    private const float SecondsOfGlow = 2f;

    private static readonly Color NightSky = new Color(0.02f, 0.11f, 0.2f);

    private GameObject placedPrefab;
    private static bool toldAboutCamera;

    void Start() 
    {
        // Google no longer has AR for 32-bit games: starting it closes the quick test build.
        if (Application.platform == RuntimePlatform.Android && System.IntPtr.Size == 4) StopAR();
        else StartCoroutine(CheckCameraAccess());
        arCamera.backgroundColor = NightSky; // seen only when the camera is closed
        ScreenAwake.Keep(true); // the player looks around without touching the screen
        placementIndicator.SetActive(true);
        shadow = placementIndicator.GetComponent<SpriteRenderer>();
        lift = BattleGround.LiftOf(prefab);
        planes = FindAnyObjectByType<ARPlaneManager>();
        if (advice != null) instruction = advice.text;
        lostSince = Time.unscaledTime;
        FollowThePlayer();
    }

    void OnDestroy() => ScreenAwake.Keep(false);

    void Update()
    {
        if (placedPrefab != null)
        {
            placementIndicator.SetActive(false);
            return;
        }

        GiveAdvice();
        shadow.color = Color.Lerp(Dark, Glow, 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime * 2f * Mathf.PI / SecondsOfGlow));
        FollowThePlayer();
    }

    private void FollowThePlayer()
    {
        Transform phone = arCamera.transform;
        float found = BattleGround.Find(planes, phone.position.y) ?? phone.position.y - BattleGround.UsualHeight;
        ground = ground.HasValue ? Mathf.MoveTowards(ground.Value, found, GroundMetresPerSecond * Time.unscaledDeltaTime) : found;

        placementIndicator.transform.SetPositionAndRotation(
            BattleGround.InFrontOf(phone, ground.Value) + Vector3.up * lift,
            Quaternion.LookRotation(BattleGround.Ahead(phone)));
    }

    // What the player can do when AR has lost its way. The battle may begin all the same.
    private void GiveAdvice()
    {
        if (advice == null) return;
        bool lost = ARSession.state == ARSessionState.SessionInitializing;
        if (!lost) lostSince = Time.unscaledTime;
        string text = lost && Time.unscaledTime - lostSince > SecondsBeforeAdvice ? AdviceFor(ARSession.notTrackingReason) : instruction;
        if (advice.text != text) advice.text = text;
    }

    public static string AdviceFor(NotTrackingReason reason)
    {
        switch (reason)
        {
            case NotTrackingReason.InsufficientLight: return "It is too dark for his magic. Find a <color=#4FE6FF>brighter</color> spot";
            case NotTrackingReason.InsufficientFeatures: return "Point your device at the <color=#4FE6FF>ground</color>, not at the sky or an empty wall";
            case NotTrackingReason.ExcessiveMotion: return "Not so fast, brave one! Move your device <color=#4FE6FF>slowly</color>";
            default: return "Move your device <color=#4FE6FF>slowly</color> from side to side";
        }
    }

    public void TogglePrefab()
    {
        if (placedPrefab != null) return; // two enemies would share one health bar
        placedPrefab = Instantiate(prefab, placementIndicator.transform.position, placementIndicator.transform.rotation);
        // This object is switched off now, so he watches the ground himself.
        placedPrefab.AddComponent<StandOnGround>().Begin(planes, arCamera.transform, lift);
        placedPrefab.AddComponent<ScholarSteps>().Begin(arCamera.transform);
    }

    // AR asks for the camera by itself. If the player refuses, the screen stays black, so explain why.
    private IEnumerator CheckCameraAccess()
    {
        yield return new WaitForSecondsRealtime(3f);
        while (!Application.isFocused) yield return null; // the system dialog is still open
        yield return new WaitForSecondsRealtime(1f);
        if (DevicePermissions.Has(DevicePermissions.Kind.Camera)) yield break;

        // Without the camera AR only logs an error in every frame. The battle is loaded again when it is allowed.
        StopAR();

        if (toldAboutCamera) yield break;
        toldAboutCamera = true; // not again after every lost battle

        GameDialog.Show("The camera is closed",
            "With the camera the final battle happens around you. You can allow it in the settings, or fight without it.",
            "Open settings", DevicePermissions.OpenAppSettings,
            "Fight without it", null,
            () => DevicePermissions.Has(DevicePermissions.Kind.Camera), ReloadBattle);
    }

    private void StopAR()
    {
        var session = FindAnyObjectByType<ARSession>();
        if (session != null) session.enabled = false;
        var cameraManager = arCamera.GetComponent<ARCameraManager>();
        if (cameraManager != null) cameraManager.enabled = false;
    }

    private static void ReloadBattle() => SceneFade.Load(SceneManager.GetActiveScene().name);
}

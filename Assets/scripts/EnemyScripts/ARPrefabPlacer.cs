using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation; // For ARRaycastManager
using UnityEngine.XR.ARSubsystems;

public class ARPrefabPlacer : MonoBehaviour
{
    public GameObject prefab; // Prefab to instantiate
    public GameObject placementIndicator; // Placement indicator
    public Camera arCamera; // Assign the AR camera in the Inspector
    public ARRaycastManager arRaycastManager; // AR Raycast Manager for surface detection
    public Transform fallbackTransform; // Fallback transform for placement
    
    private bool isPlacementValid = false; // Tracks if a valid placement position is found
    private Vector3 placementPosition; // Current placement position
    private Quaternion placementRotation; // Current placement rotation
    private static readonly List<ARRaycastHit> hits = new List<ARRaycastHit>(); // Store raycast hits

    private static readonly Color NightSky = new Color(0.02f, 0.11f, 0.2f);

    private GameObject placedPrefab;
    private static bool toldAboutCamera;

    void Start() 
    {
        // Google no longer has AR for 32-bit games: starting it closes the quick test build.
        if (Application.platform == RuntimePlatform.Android && System.IntPtr.Size == 4) StopAR();
        else StartCoroutine(CheckCameraAccess());
        arCamera.backgroundColor = NightSky; // seen only when the camera is closed
        Screen.sleepTimeout = SleepTimeout.NeverSleep; // the player looks around without touching the screen
        placementIndicator.SetActive(true);
        placementIndicator.transform.position = fallbackTransform.position;
        placementIndicator.transform.rotation = fallbackTransform.rotation;
        placementIndicator.transform.localScale = prefab.transform.localScale;
    }

    void OnDestroy() => Screen.sleepTimeout = SleepTimeout.SystemSetting;

    void Update()
    {
        if (placedPrefab != null)
        {
            placementIndicator.SetActive(false);
            return; // the search for a surface is slow and not needed any more
        }

        isPlacementValid = TryGetPlacementPosition(out placementPosition, out placementRotation);

        if (isPlacementValid)
        {
            placementIndicator.SetActive(true);
            placementIndicator.transform.position = placementPosition + new Vector3(0, placementIndicator.GetComponent<Collider>().bounds.extents.y, 0);
            placementIndicator.transform.rotation = placementRotation;
        }
    }

    private bool TryGetPlacementPosition(out Vector3 position, out Quaternion rotation)
    {
        // Look for a surface under the center of the screen. Finds nothing where AR does not run.
        var screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);
        if (arRaycastManager.Raycast(screenCenter, hits, TrackableType.PlaneWithinPolygon))
        {
            position = hits[0].pose.position;
            rotation = hits[0].pose.rotation;
            return true;
        }

        position = Vector3.zero;
        rotation = Quaternion.identity;
        return false;
    }

    public void TogglePrefab()
    {
        if (placedPrefab != null) return; // two enemies would share one health bar
        placedPrefab = Instantiate(prefab, placementIndicator.transform.position, placementIndicator.transform.rotation);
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

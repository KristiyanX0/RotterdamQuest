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

    private const float placementIndicatorSizeX = 0.6593134f;
    private const float placementIndicatorSizeY = 0.8290713f;

    private GameObject placedPrefab;
    private static bool toldAboutCamera;

    void Start() 
    {
        StartCoroutine(CheckCameraAccess());
        Screen.sleepTimeout = SleepTimeout.NeverSleep; // the player looks around without touching the screen
        placementIndicator.SetActive(true);
        placementIndicator.transform.position = fallbackTransform.position;
        placementIndicator.transform.rotation = fallbackTransform.rotation;
        placementIndicator.transform.localScale = prefab.transform.localScale;
    }

    void OnDestroy() => Screen.sleepTimeout = SleepTimeout.SystemSetting;

    void Update()
    {
        // Continuously check for a valid placement position
        // if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
        // {
        //     if (IsTouchOverUIObject(Input.GetTouch(0).position))
        //     {
        //         Debug.LogWarning("Touch is over UI object");
        //         return; // Ignore touch if it's over a UI object
        //     }
            isPlacementValid = TryGetPlacementPosition(out placementPosition, out placementRotation);
        // }

        if (isPlacementValid && placedPrefab == null)
        {
            placementIndicator.SetActive(true);
            placementIndicator.transform.position = placementPosition + new Vector3(0, placementIndicator.GetComponent<Collider>().bounds.extents.y, 0);
            placementIndicator.transform.rotation = placementRotation;
            // placementIndicator.transform.localScale = new Vector3(placementIndicatorSizeX, placementIndicatorSizeY, placementIndicatorSizeX);
        }

        if (placedPrefab != null)
        {
            placementIndicator.SetActive(false);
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
        if (toldAboutCamera || DevicePermissions.Has(DevicePermissions.Kind.Camera)) yield break;
        toldAboutCamera = true; // not again after every lost battle

        GameDialog.Show("The camera is closed",
            "With the camera the final battle happens around you. You can allow it in the settings, or fight without it.",
            "Open settings", DevicePermissions.OpenAppSettings,
            "Fight without it", null,
            () => DevicePermissions.Has(DevicePermissions.Kind.Camera), ReloadBattle);
    }

    private static void ReloadBattle() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);
}

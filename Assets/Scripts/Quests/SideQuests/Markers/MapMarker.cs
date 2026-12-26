using UnityEngine;

/// <summary>Keeps a marker on its GPS position on the map.</summary>
public class MapMarker : MonoBehaviour
{
    public Vector2 gpsCoords; // x is longitude, y is latitude
    public DynamicMapController mapController;
    public int id = -1; // ID for the marker, used for tracking

    public bool GpsUsed = true; // Set to false to place the marker by hand

    private RectTransform _rt;

    void Awake()
    {
        _rt = GetComponent<RectTransform>();
        if (mapController == null) mapController = FindAnyObjectByType<DynamicMapController>();
        if (mapController == null) Debug.LogError("DynamicMapController not found in the scene.");
    }

    void LateUpdate()
    {
        if (GpsUsed && mapController != null) Locate();
    }

    void Locate()
    {
        // The marker is a child of the map, so it uses the size before zooming.
        RectTransform map = mapController.mapImage.rectTransform;
        _rt.anchoredPosition = mapController.Map.ToLocal(gpsCoords.x, gpsCoords.y, map.rect.size, map.pivot);
    }
}

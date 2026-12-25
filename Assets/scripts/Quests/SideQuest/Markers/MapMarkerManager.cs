using System.Collections.Generic;
using UnityEngine;

public class MapMarkerSpawner : MonoBehaviour
{
    public static MapMarkerSpawner instance;

    public SideQuestRewardsData rewardsData;      // ← your ScriptableObject asset
    public RectTransform markerPrefab;            // ← your diamond prefab (UI Image)
    public RectTransform mapRect;                 // ← the map image RectTransform

    private readonly Dictionary<int, MapMarker> _markers = new Dictionary<int, MapMarker>();

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;

        if (rewardsData == null || markerPrefab == null || mapRect == null)
        {
            Debug.LogError("MapMarkerSpawner: missing references!");
            enabled = false;
        }
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public void SpawnMarker(int id)
    {
        if (!enabled || _markers.ContainsKey(id)) return;

        var reward = rewardsData.Find(id);
        if (reward == null)
        {
            Debug.LogWarning($"MapMarkerSpawner: No reward found with ID {id}");
            return;
        }

        RectTransform created = Instantiate(markerPrefab, mapRect);
        created.name = $"Marker_{id}";

        MapMarker marker = created.GetComponent<MapMarker>();
        marker.gpsCoords = new Vector2(reward.mapX, reward.mapY);
        marker.id = id;
        created.GetComponent<MarkerImage>().Place = reward;
        _markers[id] = marker;
        GameProgress.AddMarker(id);
    }

    public void UpdateMarkerPosition(int id, Vector2 newGpsCoords)
    {
        if (_markers.TryGetValue(id, out MapMarker marker))
            marker.gpsCoords = newGpsCoords;
        else
            Debug.LogWarning($"MapMarkerSpawner: No marker found with ID {id} to update.");
    }
}

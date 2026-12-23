using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class DynamicMapController : MonoBehaviour
{
    public Image mapImage;
    public List<Sprite> mapSprites;
    public RectTransform playerPinRectTransform;    // Reference to the player's pin RectTransform
    public float playerOffsetY;                     // Vertical offset for the player position
    public float playerOffsetX;
    public int LocationChoice = 0;                  // See GeoMap.ForCity

    [Header("Testing in the Editor")]
    [Tooltip("The Editor has no GPS. Start here (x = longitude, y = latitude) and walk with the arrow keys.")]
    [SerializeField] private Vector2 simulatedStart = new Vector2(4.473303f, 51.917131f);
    [SerializeField] private float simulatedMetersPerSecond = 60f;

    public float minZoom { get; private set; } = 0.5f;
    public float maxZoom { get; private set; } = 2.0f;
    public float currentZoom { get; private set; } = 1.0f;

    public Vector2 bottomLeftGPS;
    public Vector2 topRightGPS;
    public Vector2 mapSize;

    /// <summary>False when the player is outside the drawn part of the city.</summary>
    public bool PlayerIsOnMap { get; private set; } = true;

    public GeoMap Map { get; private set; }

    void Awake()
    {
        SetCity(LocationChoice);
    }

    void OnEnable()
    {
        PlayerLocation.Acquire();
        if (Application.isEditor && !PlayerLocation.Simulated.HasValue)
            PlayerLocation.Simulated = simulatedStart;
    }

    void OnDisable()
    {
        PlayerLocation.Release();
    }

    void Start()
    {
        playerPinRectTransform.anchoredPosition = new Vector2(playerOffsetX, playerOffsetY);
        SetZoom(currentZoom);
    }

    public void SetCity(int city)
    {
        LocationChoice = city;
        Map = GeoMap.ForCity(city);
        bottomLeftGPS = Map.BottomLeft;
        topRightGPS = Map.TopRight;
    }

    void Update()
    {
        // The pin can be dragged, so follow wherever it is now.
        Vector2 pin = playerPinRectTransform.anchoredPosition;
        playerOffsetX = pin.x;
        playerOffsetY = pin.y;

        if (Application.isEditor) SimulateWalking();
        HandleZoom();

        if (PlayerLocation.TryGet(out float longitude, out float latitude))
        {
            PlayerIsOnMap = Map.Contains(longitude, latitude);
            mapImage.rectTransform.anchoredPosition = CalculateMapPosition(longitude, latitude);
        }
    }

    void HandleZoom()
    {
        if (Input.touchCount == 2)
        {
            Touch a = Input.GetTouch(0);
            Touch b = Input.GetTouch(1);
            float before = (a.position - a.deltaPosition - (b.position - b.deltaPosition)).magnitude;
            float now = (a.position - b.position).magnitude;
            // The ratio makes the zoom the same on every screen size and frame rate.
            if (before > 1f) SetZoom(currentZoom * now / before);
        }
        else if (Input.mousePresent && Input.mouseScrollDelta.y != 0f)
        {
            SetZoom(currentZoom * (1f + Input.mouseScrollDelta.y * 0.1f));
        }
    }

    public void SetZoom(float zoom)
    {
        currentZoom = Mathf.Clamp(zoom, minZoom, maxZoom);
        RectTransform rt = mapImage.rectTransform;
        rt.localScale = new Vector3(currentZoom, currentZoom, 1);
        mapSize = Vector2.Scale(rt.rect.size, rt.localScale);

        if (mapSprites == null || mapSprites.Count == 0) return;
        float normalized = Mathf.InverseLerp(minZoom, maxZoom, currentZoom);
        Sprite sprite = mapSprites[Mathf.RoundToInt(normalized * (mapSprites.Count - 1))];
        if (mapImage.sprite != sprite) mapImage.sprite = sprite;
    }

    /// <summary>Where the map has to be so that the given place is under the player's pin.</summary>
    public Vector2 CalculateMapPosition(float longitude, float latitude)
    {
        // Far from the city the map stops at its edge instead of sliding off the screen.
        longitude = Mathf.Clamp(longitude, Map.BottomLeft.x, Map.TopRight.x);
        latitude = Mathf.Clamp(latitude, Map.BottomLeft.y, Map.TopRight.y);

        Vector2 place = Map.ToLocal(longitude, latitude, mapSize, mapImage.rectTransform.pivot);
        return new Vector2(playerOffsetX, playerOffsetY) - place;
    }

    void SimulateWalking()
    {
        if (!PlayerLocation.Simulated.HasValue) return;
        var step = new Vector2(
            (Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.LeftArrow) ? 1 : 0),
            (Input.GetKey(KeyCode.UpArrow) ? 1 : 0) - (Input.GetKey(KeyCode.DownArrow) ? 1 : 0));
        if (step == Vector2.zero) return;

        Vector2 position = PlayerLocation.Simulated.Value;
        float degrees = simulatedMetersPerSecond * Time.deltaTime / 111320f;
        position.y += step.y * degrees;
        position.x += step.x * degrees / Mathf.Cos(position.y * Mathf.Deg2Rad);
        PlayerLocation.Simulated = position;
    }
}

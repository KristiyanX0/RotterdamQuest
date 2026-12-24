using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The map of the city. A finger moves the map, two fingers zoom it, and walking moves the
/// player's icon over it. When the icon leaves the visible part, the map glides after it.
/// </summary>
public class DynamicMapController : MonoBehaviour
{
    // The page with instructions covers the top of the screen and the compass the bottom.
    private static readonly Rect VisiblePart = new Rect(0.12f, 0.28f, 0.68f, 0.3f);
    private const float SecondsBeforeFollowingAgain = 8f;
    private const float GlideSpeed = 4f;

    public Image mapImage;
    public List<Sprite> mapSprites;
    public RectTransform playerPinRectTransform;    // Reference to the player's pin RectTransform
    public int LocationChoice = 0;                  // See GeoMap.ForCity

    [Header("Testing in the Editor")]
    [Tooltip("The Editor has no GPS. Start here (x = longitude, y = latitude) and walk with the arrow keys.")]
    [SerializeField] private Vector2 simulatedStart = new Vector2(4.473303f, 51.917131f);
    [SerializeField] private float simulatedMetersPerSecond = 60f;

    public float minZoom { get; private set; } = 0.5f;
    public float maxZoom { get; private set; } = 2.0f;
    public float currentZoom { get; private set; } = 1.0f;

    public GeoMap Map { get; private set; }

    /// <summary>False when the player is outside the drawn part of the city.</summary>
    public bool PlayerIsOnMap { get; private set; }

    private RectTransform MapRect => mapImage.rectTransform;
    private RectTransform Area => (RectTransform)playerPinRectTransform.parent;

    private SequenceManager quest;
    private float draggedAt = float.NegativeInfinity;
    private bool gliding;
    private bool centered;

    void Awake() => SetCity(LocationChoice);

    void OnEnable()
    {
        PlayerLocation.Acquire();
        Screen.sleepTimeout = SleepTimeout.NeverSleep; // people walk with the map in their hand
        if (Application.isEditor && !PlayerLocation.Simulated.HasValue)
            PlayerLocation.Simulated = simulatedStart;
    }

    void OnDisable()
    {
        PlayerLocation.Release();
        Screen.sleepTimeout = SleepTimeout.SystemSetting;
    }

    void Start()
    {
        quest = FindAnyObjectByType<SequenceManager>();
        mapImage.gameObject.AddComponent<MapDrag>().Dragged += OnDragged;
        if (LocationChoice == 0) RouteFill.Create(mapImage, quest);
        SetZoom(currentZoom);
        // Until the phone knows where it is, show where the adventure begins.
        LookAt(QuestRoute.EndOf(0) ?? (Map.BottomLeft + Map.TopRight) / 2);
    }

    public void SetCity(int city)
    {
        LocationChoice = city;
        Map = GeoMap.ForCity(city);
    }

    void Update()
    {
        if (Application.isEditor) SimulateWalking();
        HandleZoom();

        PlayerIsOnMap = PlayerLocation.TryGet(out float longitude, out float latitude) && Map.Contains(longitude, latitude);
        playerPinRectTransform.gameObject.SetActive(PlayerIsOnMap);

        // Without a location, or far from Rotterdam, the map shows where the quest leads.
        Vector2? target = PlayerIsOnMap ? new Vector2(longitude, latitude)
            : quest != null ? QuestRoute.EndOf(quest.getIndex()) : null;
        if (PlayerIsOnMap) playerPinRectTransform.anchoredPosition = PositionOf(longitude, latitude);
        if (target.HasValue) Follow(target.Value);
    }

    /// <summary>Where a place is now, in the same space as the icon of the player.</summary>
    public Vector2 PositionOf(float longitude, float latitude) =>
        MapRect.anchoredPosition + Map.ToLocal(longitude, latitude, MapRect.rect.size, MapRect.pivot) * currentZoom;

    private void Follow(Vector2 place)
    {
        if (PlayerIsOnMap && !centered)
        {
            centered = true;
            LookAt(place);
            return;
        }
        if (Time.unscaledTime - draggedAt < SecondsBeforeFollowingAgain) return;

        Vector2 position = PositionOf(place.x, place.y);
        Vector2 goal = ToArea(Vector2.Scale(VisiblePart.center, ScreenSize));
        if (!gliding)
        {
            Vector2 onScreen = ToScreen(position) / ScreenSize;
            gliding = !VisiblePart.Contains(onScreen);
            if (!gliding) return;
        }
        Vector2 step = (goal - position) * Mathf.Min(1f, GlideSpeed * Time.unscaledDeltaTime);
        if (!MoveMap(step) || (goal - position).magnitude < 5f) gliding = false;
    }

    private void LookAt(Vector2 place) =>
        MoveMap(ToArea(Vector2.Scale(VisiblePart.center, ScreenSize)) - PositionOf(place.x, place.y));

    private void OnDragged(Vector2 from, Vector2 to)
    {
        draggedAt = Time.unscaledTime;
        gliding = false;
        MoveMap(ToArea(to) - ToArea(from));
    }

    /// <summary>Moves the map, but never so far that the screen shows nothing of it. False when it cannot move.</summary>
    private bool MoveMap(Vector2 step)
    {
        Vector2 old = MapRect.anchoredPosition;
        Vector2 half = MapRect.rect.size * currentZoom / 2;
        Vector2 middle = ToArea(Vector2.Scale(VisiblePart.center, ScreenSize));
        Vector2 wanted = old + step;
        wanted.x = Mathf.Clamp(wanted.x, middle.x - half.x, middle.x + half.x);
        wanted.y = Mathf.Clamp(wanted.y, middle.y - half.y, middle.y + half.y);
        MapRect.anchoredPosition = wanted;
        return (wanted - old).sqrMagnitude > 0.0001f;
    }

    private void HandleZoom()
    {
        if (Input.touchCount == 2)
        {
            Touch a = Input.GetTouch(0);
            Touch b = Input.GetTouch(1);
            float before = (a.position - a.deltaPosition - (b.position - b.deltaPosition)).magnitude;
            float now = (a.position - b.position).magnitude;
            // The ratio makes the zoom the same on every screen size and frame rate.
            if (before > 1f) ZoomAround((a.position + b.position) / 2, currentZoom * now / before);
        }
        else if (Input.mousePresent && Input.mouseScrollDelta.y != 0f)
        {
            ZoomAround(Input.mousePosition, currentZoom * (1f + Input.mouseScrollDelta.y * 0.1f));
        }
    }

    /// <summary>Zooms so that the place under the fingers stays under them.</summary>
    private void ZoomAround(Vector2 screenPoint, float zoom)
    {
        Vector2 fixedPoint = ToArea(screenPoint);
        float before = currentZoom;
        SetZoom(zoom);
        draggedAt = Time.unscaledTime;
        MoveMap((fixedPoint - MapRect.anchoredPosition) * (1f - currentZoom / before));
    }

    public void SetZoom(float zoom)
    {
        currentZoom = Mathf.Clamp(zoom, minZoom, maxZoom);
        MapRect.localScale = new Vector3(currentZoom, currentZoom, 1);

        if (mapSprites == null || mapSprites.Count == 0) return;
        float normalized = Mathf.InverseLerp(minZoom, maxZoom, currentZoom);
        Sprite sprite = mapSprites[Mathf.RoundToInt(normalized * (mapSprites.Count - 1))];
        if (mapImage.sprite != sprite) mapImage.sprite = sprite;
    }

    private static Vector2 ScreenSize => new Vector2(Screen.width, Screen.height);

    private Vector2 ToArea(Vector2 screenPoint)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(Area, screenPoint, null, out Vector2 local);
        return local;
    }

    private Vector2 ToScreen(Vector2 areaPoint) => RectTransformUtility.WorldToScreenPoint(null, Area.TransformPoint(areaPoint));

    private void SimulateWalking()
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

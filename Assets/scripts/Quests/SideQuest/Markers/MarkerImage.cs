using System.Collections.Generic;
using RotterdamQuestGameUtils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The diamond of a discovered place. The first touch opens a sign with the name of the place,
/// the second one tells how far it is and offers the way to it. A touch somewhere else makes it
/// a diamond again; moving and zooming the map do not.
/// </summary>
[RequireComponent(typeof(Image), typeof(Button))]
public class MarkerImage : MonoBehaviour
{
    private static readonly Vector2 ClosedSize = new Vector2(146, 106);
    private static readonly Vector2 OpenSize = new Vector2(568, 106);
    private static readonly Rect NameArea = new Rect(20, 8, 456, 90);
    private static readonly Rect DiamondArea = new Rect(482, 24, 78, 58); // over the small one drawn on the sign
    private const float WidestSign = 0.94f; // of the screen
    private const float ShrinkSeconds = 0.18f;
    private const float SecondsWithoutTouch = 8f;
    private const float MoveLimit = 0.012f; // of the height of the screen

    public List<Sprite> markerSprites; // from the smallest zoom to the biggest
    public Sprite openedMarkerSprite;

    /// <summary>What was discovered here.</summary>
    public SideQRewardData Place { get; set; }

    public bool IsOpen { get; private set; }

    private static MarkerImage openOne; // signs next to each other would cover each other

    private Image image;
    private DynamicMapController map;
    private TextMeshProUGUI sign;
    private Image diamond; // the one in the sign
    private TapWatcher taps;
    private float lastTouch;
    private float shrinking; // seconds since the sign began to close; negative while it is open

    private void Awake()
    {
        image = GetComponent<Image>();
        map = FindAnyObjectByType<DynamicMapController>();
        var button = GetComponent<Button>();
        button.transition = Selectable.Transition.None; // it would make the sign grey, but not the paper under the small diamond
        button.onClick.AddListener(OnTouched);
    }

    private void OnDisable() => Close();

    private void Update()
    {
        if (IsOpen) WatchTouches();
        ShowZoom();
        if (IsOpen) FitOnScreen();
        if (IsOpen && shrinking >= 0f) AnimateShrinking();
    }

    // The nearer the map, the finer the drawing of the diamond, also in the open sign.
    private void ShowZoom()
    {
        if (map == null) return;
        Sprite sprite = markerSprites[SpriteIndex(map.currentZoom, map.minZoom, map.maxZoom, markerSprites.Count)];
        Image shown = IsOpen ? diamond : image;
        if (shown.sprite != sprite) shown.sprite = sprite;
    }

    // Near the edge the sign moves to the side, and on a map that is very near it stops growing.
    private void FitOnScreen()
    {
        RectTransform rect = image.rectTransform;
        float width = OpenSize.x * rect.parent.lossyScale.x; // in pixels
        float scale = Mathf.Min(1f, Screen.width * WidestSign / width);
        rect.localScale = new Vector3(scale, scale, 1f);
        rect.pivot = new Vector2(PivotOnScreen(rect.position.x, width * scale, Screen.width, Screen.width * (1f - WidestSign) / 2f), 0.5f);
    }

    /// <summary>Which part of the sign, from 0 at the left to 1 at the right, lies on its place on the map.</summary>
    public static float PivotOnScreen(float place, float width, float screen, float margin)
    {
        float right = 1f - (screen - margin - place) / width;
        float left = (place - margin) / width;
        return Mathf.Clamp01(Mathf.Min(Mathf.Max(0.5f, right), left));
    }

    private void WatchTouches()
    {
        bool mouse = Input.touchCount == 0 && Input.GetMouseButton(0);
        int fingers = mouse ? 1 : Input.touchCount;
        if (fingers > 0) lastTouch = Time.unscaledTime;
        Vector2 position = Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
        bool tapped = taps.Step(fingers, position, Screen.height * MoveLimit);
        bool elsewhere = tapped && !RectTransformUtility.RectangleContainsScreenPoint(image.rectTransform, taps.Start);
        if (elsewhere || Time.unscaledTime - lastTouch > SecondsWithoutTouch) Shrink();
    }

    private void AnimateShrinking()
    {
        shrinking += Time.unscaledDeltaTime;
        image.rectTransform.sizeDelta = Vector2.Lerp(OpenSize, ClosedSize, shrinking / ShrinkSeconds);
        if (shrinking >= ShrinkSeconds) Close();
    }

    public static int SpriteIndex(float zoom, float min, float max, int count) =>
        Mathf.RoundToInt(Mathf.InverseLerp(min, max, zoom) * (count - 1));

    private void OnTouched()
    {
        if (!IsOpen) Open();
        else
        {
            Close();
            ShowDetails();
        }
    }

    public void Open()
    {
        if (openOne != null) openOne.Close();
        openOne = this;
        IsOpen = true;
        image.sprite = openedMarkerSprite;
        image.rectTransform.sizeDelta = OpenSize;
        transform.SetAsLastSibling(); // in front of the other diamonds
        if (sign == null) sign = CreateSign();
        if (diamond == null) diamond = CreateDiamond();
        diamond.transform.parent.gameObject.SetActive(true);
        taps = new TapWatcher();
        lastTouch = Time.unscaledTime;
        shrinking = -1f;
        ShowZoom();
        FitOnScreen();
        sign.text = Place != null ? Place.placeName : "";
        sign.gameObject.SetActive(true);
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        if (openOne == this) openOne = null;
        image.rectTransform.sizeDelta = ClosedSize;
        image.rectTransform.localScale = Vector3.one;
        image.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        sign.gameObject.SetActive(false);
        diamond.transform.parent.gameObject.SetActive(false);
        ShowZoom();
    }

    /// <summary>The sign shrinks back to a diamond.</summary>
    public void Shrink()
    {
        if (!IsOpen || shrinking >= 0f) return;
        shrinking = 0f;
        sign.gameObject.SetActive(false); // the name does not fit in a small sign
    }

    private void ShowDetails()
    {
        if (Place == null) return;
        string distance = PlayerLocation.TryGet(out float longitude, out float latitude)
            ? "It is " + DistanceText(QuestRoute.MetersBetween(new Vector2(longitude, latitude), new Vector2(Place.mapX, Place.mapY))) + " away from you.\n"
            : "";
        string address = OpenGoogleMaps.BuildUrl(Place.mapY, Place.mapX);
        GameDialog.Show(Place.placeName, "A hidden place that you discovered with a side quest.\n" + distance,
            "Show me the way", () => Application.OpenURL(address), "Back to the map");
    }

    public static string DistanceText(float meters) => meters < 1000f
        ? Mathf.Max(10, Mathf.RoundToInt(meters / 10f) * 10) + " m"
        : (meters / 1000f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " km";

    // White paper first: the sign has a small diamond of its own, which never changes.
    private Image CreateDiamond()
    {
        var paper = new GameObject("Paper", typeof(RectTransform)).AddComponent<Image>();
        paper.raycastTarget = false;
        RectTransform place = paper.rectTransform;
        place.SetParent(transform, false);
        place.anchorMin = place.anchorMax = place.pivot = new Vector2(1f, 0f); // stays at the right while the sign shrinks
        place.anchoredPosition = new Vector2(DiamondArea.xMax - OpenSize.x, DiamondArea.y);
        place.sizeDelta = DiamondArea.size;

        var picture = new GameObject("Diamond", typeof(RectTransform)).AddComponent<Image>();
        picture.raycastTarget = false;
        picture.rectTransform.SetParent(place, false);
        picture.rectTransform.sizeDelta = DiamondArea.size;
        return picture;
    }

    private TextMeshProUGUI CreateSign()
    {
        var text = new GameObject("Name", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        RectTransform rect = text.rectTransform;
        rect.SetParent(transform, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.anchoredPosition = NameArea.position;
        rect.sizeDelta = NameArea.size;
        text.font = GameDialog.Font;
        text.enableAutoSizing = true; // "Harvest Cafe & Bakery" is long
        text.fontSizeMin = 24;
        text.fontSizeMax = 58;
        text.color = Color.black;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }
}

using System.Collections.Generic;
using RotterdamQuestGameUtils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The diamond of a discovered place. The first touch opens a sign with the name of the place,
/// the second one tells how far it is and offers the way to it.
/// </summary>
[RequireComponent(typeof(Image), typeof(Button))]
public class MarkerImage : MonoBehaviour
{
    private static readonly Vector2 ClosedSize = new Vector2(146, 106);
    private static readonly Vector2 OpenSize = new Vector2(568, 106);
    private static readonly Rect NameArea = new Rect(20, 8, 456, 90); // the sign has its diamond on the right

    public List<Sprite> markerSprites; // from the smallest zoom to the biggest
    public Sprite openedMarkerSprite;

    /// <summary>What was discovered here.</summary>
    public SideQRewardData Place { get; set; }

    public bool IsOpen { get; private set; }

    private static MarkerImage openOne; // signs next to each other would cover each other

    private Image image;
    private DynamicMapController map;
    private TextMeshProUGUI sign;

    private void Awake()
    {
        image = GetComponent<Image>();
        map = FindAnyObjectByType<DynamicMapController>();
        GetComponent<Button>().onClick.AddListener(OnTouched);
    }

    private void OnDisable() => Close();

    private void Update()
    {
        if (IsOpen || map == null) return;
        Sprite sprite = markerSprites[SpriteIndex(map.currentZoom, map.minZoom, map.maxZoom, markerSprites.Count)];
        if (image.sprite != sprite) image.sprite = sprite;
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
        sign.text = Place != null ? Place.placeName : "";
        sign.gameObject.SetActive(true);
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        if (openOne == this) openOne = null;
        image.rectTransform.sizeDelta = ClosedSize;
        sign.gameObject.SetActive(false);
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

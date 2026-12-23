using System.Collections.Generic;
using System.Linq;
using RotterdamQuestGameUtils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The Side Quests button in the settings: closed until the first place is discovered,
/// then a list of all discovered places with directions to each of them.
/// </summary>
[RequireComponent(typeof(Button), typeof(Image))]
public class SideQuestsMenu : MonoBehaviour
{
    [SerializeField] private SideQuestRewardsData places;
    [SerializeField] private Sprite openSprite;
    [SerializeField] private Sprite closedSprite;
    [SerializeField] private TMP_FontAsset titleFont;

    private GameObject list;

    void Awake() => GetComponent<Button>().onClick.AddListener(Open);

    void OnEnable()
    {
        bool open = Discovered().Count > 0;
        var image = GetComponent<Image>();
        image.sprite = open ? openSprite : closedSprite;
        image.color = open ? Color.white : new Color(0.63f, 0.63f, 0.63f);
    }

    void OnDisable() => CloseList();

    private List<SideQRewardData> Discovered() =>
        GameProgress.Markers.Select(places.Find).Where(place => place != null).ToList();

    public void Open()
    {
        List<SideQRewardData> discovered = Discovered();
        if (discovered.Count == 0)
        {
            GameDialog.Show("Side quests", "Complete side quests on your way to discover hidden places in Rotterdam.",
                "Back to the adventure", null);
            return;
        }
        CloseList();
        list = BuildList(discovered);
    }

    public bool IsListOpen => list != null;

    public void CloseList()
    {
        if (list != null) Destroy(list);
        list = null;
    }

    private GameObject BuildList(List<SideQRewardData> discovered)
    {
        var root = new GameObject("SideQuestsList", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 29000; // above the settings, below the dialogs
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 2400);
        scaler.matchWidthOrHeight = 0f;

        Image background = Box(root.transform, "Background", new Color(0f, 0.08f, 0.14f));
        background.rectTransform.anchorMin = Vector2.zero;
        background.rectTransform.anchorMax = Vector2.one;
        background.rectTransform.sizeDelta = Vector2.zero;

        Label(background.transform, "Discovered places", 92, Color.white, new Vector2(0, 960), new Vector2(1000, 140));

        const float rowHeight = 158f;
        float y = 780f;
        foreach (SideQRewardData place in discovered)
        {
            string address = OpenGoogleMaps.BuildUrl(place.mapY, place.mapX);
            AddButton(background.transform, place.placeName, new Vector2(0, y), () => Application.OpenURL(address));
            y -= rowHeight;
        }
        AddButton(background.transform, "Back", new Vector2(0, -1000), CloseList);
        return root;
    }

    private void AddButton(Transform parent, string text, Vector2 position, UnityEngine.Events.UnityAction onClick)
    {
        Image box = Box(parent, text, Color.white);
        box.rectTransform.anchoredPosition = position;
        box.rectTransform.sizeDelta = new Vector2(896, 136);
        var button = box.gameObject.AddComponent<Button>();
        button.targetGraphic = box;
        button.onClick.AddListener(onClick);
        Label(box.transform, text, 66, Color.black, Vector2.zero, box.rectTransform.sizeDelta);
    }

    private static Image Box(Transform parent, string name, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        return image;
    }

    private void Label(Transform parent, string text, float size, Color color, Vector2 position, Vector2 area)
    {
        var label = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.transform.SetParent(parent, false);
        label.rectTransform.anchoredPosition = position;
        label.rectTransform.sizeDelta = area;
        if (titleFont != null) label.font = titleFont;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
    }
}

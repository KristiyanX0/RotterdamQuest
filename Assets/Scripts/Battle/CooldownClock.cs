using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows how long a button has to rest: a ring that turns around it like the hand of
/// a clock until it is full, and the seconds that are left. Nothing of it is seen when the button is ready.
/// </summary>
public class CooldownClock : MonoBehaviour
{
    private const int Pixels = 34; // the artwork has big pixels too
    private const float RingThickness = 3f;

    private static readonly Color Cyan = new Color(0.31f, 0.9f, 1f);
    private static readonly Color Dark = new Color(0f, 0.05f, 0.1f, 0.85f);

    private static Sprite ringPicture;

    private Image ring;
    private TMP_Text seconds;

    /// <summary>0 when the button is ready. The ring is full then.</summary>
    public float PartLeft { get; private set; }

    /// <param name="round">Only the round buttons have a ring.</param>
    public static CooldownClock Around(Button button, bool round)
    {
        var clock = new GameObject("Cooldown", typeof(RectTransform)).AddComponent<CooldownClock>();
        var area = (RectTransform)clock.transform;
        area.SetParent(button.transform, false);
        area.anchorMin = Vector2.zero;
        area.anchorMax = Vector2.one;
        area.sizeDelta = Vector2.zero;

        Picture(area, "Shade", button.image.sprite, Dark, 0f);
        if (round) clock.ring = Picture(area, "Ring", RingPicture(), Cyan, 26f);

        clock.seconds = new GameObject("Seconds", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        clock.seconds.rectTransform.SetParent(area, false);
        clock.seconds.font = GameDialog.Font;
        clock.seconds.fontSize = 60f;
        clock.seconds.color = Color.white;
        clock.seconds.alignment = TextAlignmentOptions.Center;
        clock.seconds.raycastTarget = false;
        clock.gameObject.SetActive(false);
        return clock;
    }

    /// <param name="locked">Dark without a number: not now, whatever the time says.</param>
    public void Show(float partLeft, float secondsLeft, bool locked)
    {
        PartLeft = partLeft;
        gameObject.SetActive(partLeft > 0f || locked);
        if (partLeft <= 0f && !locked) return;
        if (ring != null) ring.fillAmount = partLeft > 0f ? 1f - partLeft : 0f;
        string text = partLeft > 0f ? Mathf.CeilToInt(secondsLeft).ToString() : "";
        if (seconds.text != text) seconds.text = text;
    }

    private static Image Picture(RectTransform parent, string name, Sprite sprite, Color color, float bigger)
    {
        var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        RectTransform rect = image.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.one * bigger;
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Radial360;
        image.fillOrigin = (int)Image.Origin360.Top;
        return image;
    }

    private static Sprite RingPicture()
    {
        if (ringPicture != null) return ringPicture;
        var texture = new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        float middle = (Pixels - 1) / 2f;
        for (int y = 0; y < Pixels; y++)
            for (int x = 0; x < Pixels; x++)
            {
                float distance = new Vector2(x - middle, y - middle).magnitude;
                bool inside = distance <= middle + 0.3f && distance > middle + 0.3f - RingThickness;
                texture.SetPixel(x, y, inside ? Color.white : Color.clear);
            }
        texture.Apply();
        ringPicture = Sprite.Create(texture, new Rect(0, 0, Pixels, Pixels), Vector2.one / 2f);
        return ringPicture;
    }
}

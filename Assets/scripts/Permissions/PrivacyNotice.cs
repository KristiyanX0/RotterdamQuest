using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Google requires every game with ARCore to say so in a prominent place. Shown once before the first
/// adventure, and afterwards whenever the player touches the small text on the start screen.
/// </summary>
public class PrivacyNotice : MonoBehaviour
{
    private const string Key = "notice.seen";
    private const string GooglePolicy = "https://policies.google.com/privacy";

    [SerializeField] private RectTransform canvas; // of the start screen

    public static bool Seen
    {
        get => PlayerPrefs.GetInt(Key, 0) == 1;
        set
        {
            PlayerPrefs.SetInt(Key, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    void Start()
    {
        AddLink();
        if (!Seen) Show();
    }

    public static void Show()
    {
        GameDialog.Show("Safe travels!",
            "Watch the traffic while you walk. Your location and photos stay on your phone. " +
            "The final battle runs on Google Play Services for AR (ARCore), which is provided by Google " +
            "and governed by the Google Privacy Policy.",
            "I understand", () => Seen = true,
            "Google Privacy Policy", () =>
            {
                Seen = true;
                Application.OpenURL(GooglePolicy);
            });
    }

    private void AddLink()
    {
        var label = new GameObject("PrivacyLink", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        RectTransform rect = label.rectTransform;
        rect.SetParent(ScreenFit.PageOf(canvas), false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-40f, 60f);
        rect.sizeDelta = new Vector2(300f, 100f);
        label.font = GameDialog.Font;
        label.text = "Privacy";
        label.fontSize = 40f;
        label.alignment = TextAlignmentOptions.BottomRight;
        label.gameObject.AddComponent<Button>().onClick.AddListener(Show);
    }
}

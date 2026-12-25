using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The whole privacy policy inside the game. Google Play wants it there, and not only on a web page.
/// The text is Store/privacy-policy.md: the build copies it to Resources.
/// </summary>
public class PrivacyPage : MonoBehaviour
{
    private const string GooglePolicy = "https://policies.google.com/privacy";
    private const float ButtonHeight = 136f;

    private static PrivacyPage _current;

    public static bool IsOpen => _current != null;

    public static void Show()
    {
        Close();
        var root = new GameObject("PrivacyPage", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        root.GetComponent<Canvas>().sortingOrder = 29500; // above the pages, below the dialogs
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 2400);
        ScreenFit.Apply(scaler);
        _current = root.AddComponent<PrivacyPage>();
        _current.Build();
    }

    public static void Close()
    {
        if (_current != null) Destroy(_current.gameObject);
        _current = null;
    }

    private void Build()
    {
        Stretch(Box(transform, "Background", new Color(0f, 0.08f, 0.14f)).rectTransform, Vector2.zero, Vector2.zero);

        Image window = Box(transform, "Window", Color.white);
        window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        // Wide screens show the page in the middle, as wide as it was drawn.
        RectTransform area = window.rectTransform;
        area.anchorMin = new Vector2(0.5f, 0f);
        area.anchorMax = new Vector2(0.5f, 1f);
        area.sizeDelta = new Vector2(940f, -600f);
        area.anchoredPosition = new Vector2(0f, 130f);

        var text = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        RectTransform content = text.rectTransform;
        content.SetParent(area, false);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = Vector2.one;
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = Vector2.zero;
        // The letters of the game are hard to read in a long text.
        text.fontSize = 38f;
        text.color = Color.white;
        text.text = ToRichText(Resources.Load<TextAsset>("privacy-policy").text);
        text.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scroll = window.gameObject.AddComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = area;
        scroll.horizontal = false;

        AddButton("Google Privacy Policy", 270f, () => Application.OpenURL(GooglePolicy));
        AddButton("Back", 110f, Close);
    }

    /// <summary>Only what the policy uses: titles, bold words, links, lists and one table.</summary>
    public static string ToRichText(string markdown)
    {
        var result = new System.Text.StringBuilder();
        foreach (string raw in markdown.Replace("\r", "").Split('\n'))
        {
            string line = System.Text.RegularExpressions.Regex.Replace(raw, @"\[([^\]]+)\]\((https?:[^)]+)\)", "$1 ($2)");
            line = System.Text.RegularExpressions.Regex.Replace(line, @"\*\*(.+?)\*\*", "<b>$1</b>");
            if (line.StartsWith("|---")) continue;
            if (line.StartsWith("|"))
            {
                string[] cells = line.Trim('|', ' ').Split('|');
                if (cells[0].Trim() == "Access") continue; // the titles of the columns
                result.Append("- <b>").Append(cells[0].Trim()).Append(":</b> ");
                for (int i = 1; i < cells.Length; i++) result.Append(cells[i].Trim()).Append(cells[i].Trim().EndsWith(".") ? " " : ". ");
                result.Append('\n');
            }
            else if (line.StartsWith("# ")) result.Append("<size=60><b>").Append(line.Substring(2)).Append("</b></size>\n");
            else if (line.StartsWith("## ")) result.Append("<size=48><b>").Append(line.Substring(3)).Append("</b></size>\n");
            else if (line.Length == 0) result.Append("\n\n");
            // A line that goes on in the next one of the file is still one sentence.
            else result.Append(line.StartsWith("- ") ? "\n" : "").Append(line.Trim()).Append(' ');
        }
        return System.Text.RegularExpressions.Regex.Replace(result.ToString(), @"\n{3,}", "\n\n").Trim();
    }

    private void AddButton(string label, float height, UnityEngine.Events.UnityAction onClick)
    {
        Image box = Box(transform, label, new Color(0.31f, 0.9f, 1f));
        RectTransform rect = box.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, height);
        rect.sizeDelta = new Vector2(800f, ButtonHeight);
        var button = box.gameObject.AddComponent<Button>();
        button.targetGraphic = box;
        button.onClick.AddListener(onClick);

        var text = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        text.rectTransform.SetParent(rect, false);
        Stretch(text.rectTransform, Vector2.zero, Vector2.zero);
        text.font = GameDialog.Font;
        text.text = label;
        text.fontSize = 60f;
        text.color = Color.black;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
    }

    private static Image Box(Transform parent, string name, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        return image;
    }

    private static void Stretch(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A short sign under the hearts that says what happens and what to do now. A new one replaces the old one.</summary>
public class BattleCall : MonoBehaviour
{
    private const float UsualSeconds = 1.8f;
    private const float SecondsToAppear = 0.18f;
    private const float SmallestSize = 0.3f; // from zero the letters stay blocks

    private static BattleCall instance;

    private TMP_Text label;
    private float shownAt;
    private float hideAt;

    /// <summary>What the player reads now, or nothing.</summary>
    public static string Text => instance != null && instance.gameObject.activeSelf ? instance.label.text : null;

    public static void Say(string text, float seconds = UsualSeconds)
    {
        if (instance == null)
        {
            if (BattleManager.Instance == null) return;
            instance = Create(BattleManager.Instance.sword.GetComponentInParent<Canvas>(true).rootCanvas.transform);
        }
        instance.label.text = text;
        instance.shownAt = Time.time;
        instance.hideAt = Time.time + seconds;
        instance.gameObject.SetActive(true);
        instance.transform.localScale = Vector3.one * SmallestSize;
    }

    private void Update()
    {
        if (Time.time > hideAt) gameObject.SetActive(false);
        else transform.localScale = Vector3.one * Mathf.Max(SmallestSize, ObjectToggle.BackOut(Mathf.Clamp01((Time.time - shownAt) / SecondsToAppear)));
    }

    // White with a black line, like the hints of the game.
    private static BattleCall Create(Transform canvas)
    {
        Image border = Box(canvas, "BattleCall", Color.black, new Vector2(860f, 150f));
        border.rectTransform.anchoredPosition = new Vector2(0f, 800f);
        Image paper = Box(border.transform, "Paper", Color.white, new Vector2(844f, 134f));

        var call = border.gameObject.AddComponent<BattleCall>();
        call.label = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        call.label.rectTransform.SetParent(paper.transform, false);
        call.label.rectTransform.sizeDelta = new Vector2(790f, 120f);
        call.label.font = GameDialog.Font;
        call.label.enableAutoSizing = true;
        call.label.fontSizeMax = 62f;
        call.label.fontSizeMin = 34f;
        call.label.color = Color.black;
        call.label.alignment = TextAlignmentOptions.Center;
        call.label.raycastTarget = false;
        return call;
    }

    private static Image Box(Transform parent, string name, Color color, Vector2 size)
    {
        var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        image.rectTransform.SetParent(parent, false);
        image.rectTransform.sizeDelta = size;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }
}

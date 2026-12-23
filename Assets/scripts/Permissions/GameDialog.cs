using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Small full-screen message with one or two buttons, built from code so it works in every scene.
/// Only one is shown at a time; a new one replaces the old one.
/// </summary>
public class GameDialog : MonoBehaviour
{
    private static GameDialog _current;

    public static bool IsOpen => _current != null;

    /// <summary>The font of the game.</summary>
    public static TMP_FontAsset Font => Resources.Load<TMP_FontAsset>("Fonts & Materials/Adventurer SDF");

    /// <summary>Optional check run when the player returns to the game; true closes the dialog.</summary>
    private Func<bool> _closeWhen;
    private Action _onClosedByCheck;

    public static GameDialog Show(string title, string message,
        string primaryText, Action onPrimary,
        string secondaryText = null, Action onSecondary = null,
        Func<bool> closeWhen = null, Action onClosedByCheck = null)
    {
        Close();

        var root = new GameObject("GameDialog", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 2400);
        scaler.matchWidthOrHeight = 0f;

        _current = root.AddComponent<GameDialog>();
        _current._closeWhen = closeWhen;
        _current._onClosedByCheck = onClosedByCheck;

        RectTransform dim = Box(root.transform, "Dim", new Color(0f, 0f, 0f, 0.75f));
        dim.anchorMin = Vector2.zero;
        dim.anchorMax = Vector2.one;
        dim.sizeDelta = Vector2.zero;

        RectTransform border = Box(root.transform, "Border", Color.white);
        border.sizeDelta = new Vector2(920, 900);
        RectTransform panel = Box(border, "Panel", new Color(0.08f, 0.07f, 0.12f, 1f));
        panel.sizeDelta = new Vector2(900, 880);

        Label(panel, title, 64, new Vector2(0, 330), new Vector2(820, 120));
        Label(panel, message, 42, new Vector2(0, 90), new Vector2(800, 360));
        AddButton(panel, primaryText, new Vector2(0, secondaryText == null ? -290 : -200), onPrimary);
        if (secondaryText != null) AddButton(panel, secondaryText, new Vector2(0, -345), onSecondary);

        if (EventSystem.current == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule))
                .transform.SetParent(root.transform);

        return _current;
    }

    public static void Close()
    {
        if (_current == null) return;
        Destroy(_current.gameObject);
        _current = null;
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused || _current != this || _closeWhen == null || !_closeWhen()) return;
        Action callback = _onClosedByCheck;
        Close();
        callback?.Invoke();
    }

    private static RectTransform Box(Transform parent, string name, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        return image.rectTransform;
    }

    private static void Label(Transform parent, string text, float size, Vector2 position, Vector2 area)
    {
        var label = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.transform.SetParent(parent, false);
        label.rectTransform.anchoredPosition = position;
        label.rectTransform.sizeDelta = area;
        label.font = Font;
        label.text = text;
        label.enableAutoSizing = true; // long messages get smaller letters instead of leaving the panel
        label.fontSizeMax = size;
        label.fontSizeMin = size * 0.6f;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
    }

    private static void AddButton(Transform parent, string text, Vector2 position, Action onClick)
    {
        RectTransform rect = Box(parent, text, new Color(0.31f, 0.9f, 1f, 1f));
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(720, 120);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        button.onClick.AddListener(() =>
        {
            Close();
            onClick?.Invoke();
        });
        Label(rect, text, 46, Vector2.zero, rect.sizeDelta);
        rect.GetComponentInChildren<TextMeshProUGUI>().color = Color.black;
    }
}

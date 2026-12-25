using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// All pages are drawn for a screen of 1080 x 2400. On shorter or wider screens (old phones, tablets,
/// open foldables) the lower buttons fell off the screen, so there the whole page is made smaller
/// and the sides are covered. Longer screens need nothing. Lives through all scenes.
/// </summary>
public class ScreenFit : MonoBehaviour
{
    private const float DesignRatio = 2400f / 1080f;
    private const string CameraScene = "AR test"; // the picture of the camera fills every screen

    private const string Page = "Page";

    private static readonly Color SideColor = new Color(0f, 0.08f, 0.14f);

    private RectTransform left;
    private RectTransform right;
    private Vector2Int size;

    private static bool IsShort => Screen.height < Screen.width * DesignRatio - 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create() => DontDestroyOnLoad(new GameObject("ScreenFit", typeof(ScreenFit)));

    private void Awake()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000; // above everything else
        left = AddSide("Left");
        right = AddSide("Right");
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Refresh();

    private void Update()
    {
        if (size.x != Screen.width || size.y != Screen.height) Refresh(); // a phone was unfolded
    }

    private void Refresh()
    {
        size = new Vector2Int(Screen.width, Screen.height);
        foreach (CanvasScaler scaler in FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include)) FitPage(scaler);

        bool cover = IsShort && SceneManager.GetActiveScene().name != CameraScene;
        float side = cover ? (Screen.width - Screen.height / DesignRatio) / 2f : 0f;
        left.sizeDelta = right.sizeDelta = new Vector2(Mathf.Ceil(side), 0f);
        left.gameObject.SetActive(cover);
        right.gameObject.SetActive(cover);
    }

    /// <summary>Makes a page exactly as wide as it was drawn, so things at its sides are not covered.</summary>
    public static void FitPage(CanvasScaler scaler)
    {
        if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize) return;
        Apply(scaler);
        var page = scaler.transform.Find(Page) as RectTransform;
        if (page == null)
        {
            if (!IsShort || scaler.GetComponent<GameDialog>() != null) return;
            page = new GameObject(Page, typeof(RectTransform)).GetComponent<RectTransform>();
            page.gameObject.layer = scaler.gameObject.layer;
            page.SetParent(scaler.transform, false);
            while (scaler.transform.childCount > 1) scaler.transform.GetChild(0).SetParent(page, false); // keeps the order
        }
        page.anchorMin = IsShort ? new Vector2(0.5f, 0f) : Vector2.zero;
        page.anchorMax = IsShort ? new Vector2(0.5f, 1f) : Vector2.one;
        page.sizeDelta = IsShort ? new Vector2(scaler.referenceResolution.x, 0f) : Vector2.zero;
        page.anchoredPosition = Vector2.zero;
    }

    /// <summary>Where to add something to a canvas while the game runs.</summary>
    public static Transform PageOf(Transform canvas)
    {
        Transform page = canvas.Find(Page);
        return page != null ? page : canvas;
    }

    /// <summary>Only the size of the letters and buttons, for messages in the middle of the screen.</summary>
    public static void Apply(CanvasScaler scaler)
    {
        if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize) return;
        float width = scaler.referenceResolution.x;
        scaler.referenceResolution = new Vector2(width, width * DesignRatio);
        scaler.matchWidthOrHeight = IsShort ? 1f : 0f;
    }

    private RectTransform AddSide(string side)
    {
        var image = new GameObject(side, typeof(RectTransform)).AddComponent<Image>();
        image.color = SideColor;
        RectTransform rect = image.rectTransform;
        rect.SetParent(transform, false);
        float x = side == "Left" ? 0f : 1f;
        rect.anchorMin = new Vector2(x, 0f);
        rect.anchorMax = new Vector2(x, 1f);
        rect.pivot = new Vector2(x, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        return rect;
    }
}

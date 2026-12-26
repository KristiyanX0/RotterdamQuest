using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The photo that was just taken, in a white frame in the middle of the screen.
/// It owns the photo and frees its memory when it closes.
/// </summary>
public class PhotoPreview : MonoBehaviour
{
    private const float ShownSize = 0.86f; // of the screen, so that it does not look like the live camera
    private const float FrameWidth = 14f;
    private const float ShrinkSeconds = 0.25f;

    private static readonly Color Shade = new Color(0f, 0.08f, 0.14f, 1f); // the live camera must not be seen beside the photo

    private RectTransform frame;
    private Texture2D photo;
    private int openedInFrame;
    private float? openedAt; // from the first picture on the screen: taking a photo keeps the phone busy for a while
    private float closeAfter;

    /// <param name="closeAfter">Seconds until it closes by itself. Zero keeps it open.</param>
    public static PhotoPreview Show(Transform parent, Texture2D photo, float closeAfter = 0f)
    {
        // The page behind the photo has the same drawings, so it is covered.
        var shade = new GameObject("PhotoPreview", typeof(RectTransform)).AddComponent<Image>();
        shade.color = Shade;
        shade.raycastTarget = false; // the buttons around it keep working
        shade.rectTransform.SetParent(parent, false);
        shade.rectTransform.position = new Vector3(Screen.width / 2f, Screen.height / 2f, parent.position.z);

        var frame = new GameObject("Frame", typeof(RectTransform)).AddComponent<Image>();
        frame.raycastTarget = false;
        RectTransform rect = frame.rectTransform;
        rect.SetParent(shade.transform, false);

        // As big as the screen allows without stretching the photo.
        float units = Mathf.Max(parent.lossyScale.x, 0.0001f);
        shade.rectTransform.sizeDelta = new Vector2(Screen.width, Screen.height) / units;
        float scale = Mathf.Min((float)Screen.width / photo.width, (float)Screen.height / photo.height) / units;
        rect.sizeDelta = new Vector2(photo.width, photo.height) * scale + Vector2.one * FrameWidth * 2f;

        var picture = new GameObject("Photo", typeof(RectTransform)).AddComponent<RawImage>();
        picture.raycastTarget = false;
        picture.texture = photo;
        picture.rectTransform.SetParent(rect, false);
        picture.rectTransform.anchorMin = Vector2.zero;
        picture.rectTransform.anchorMax = Vector2.one;
        picture.rectTransform.sizeDelta = Vector2.one * -FrameWidth * 2f;

        var preview = shade.gameObject.AddComponent<PhotoPreview>();
        preview.frame = rect;
        preview.photo = photo;
        preview.closeAfter = closeAfter;
        preview.openedInFrame = Time.frameCount;
        return preview;
    }

    public void Close() => Destroy(gameObject);

    private void Update()
    {
        if (Time.frameCount == openedInFrame) return; // the clock of this frame is from before the photo
        openedAt ??= Time.unscaledTime;
        float age = Time.unscaledTime - openedAt.Value;
        frame.localScale = Vector3.one * Mathf.SmoothStep(1f, ShownSize, age / ShrinkSeconds);
        if (closeAfter > 0f && age > closeAfter) Close();
    }

    private void OnDestroy() => Destroy(photo);
}

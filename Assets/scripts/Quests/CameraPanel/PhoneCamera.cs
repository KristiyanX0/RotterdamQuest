using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The live picture of the back camera on a RawImage: asks for access, turns the picture
/// upright and fills the screen without stretching it. Used by every camera screen.
/// </summary>
public class PhoneCamera
{
    private const int RequestedWidth = 1920;
    private const int RequestedHeight = 1080;
    private const int RequestedFps = 30;
    private const float FirstFrameTimeout = 5f;
    private const float DrawnWidth = 1080f;
    private const float DrawnHeight = 2400f;

    /// <summary>Automatic tests set this, so they do not switch on a real camera.</summary>
    public static bool Blocked { get; set; }

    private static readonly Color NoPicture = new Color(0f, 0.08f, 0.14f); // the dark blue of the game

    private readonly RawImage _display;
    private readonly Vector2 _area;

    public WebCamTexture Texture { get; private set; }
    public bool IsPlaying => Texture != null && Texture.isPlaying;

    public PhoneCamera(RawImage display)
    {
        _display = display;
        // The picture is laid out sideways in the scenes (2400 x 1080), the screen is upright.
        Vector2 size = display.rectTransform.rect.size;
        _area = new Vector2(Mathf.Min(size.x, size.y), Mathf.Max(size.x, size.y) + ExtraLength(Screen.width, Screen.height));
    }

    public IEnumerator Open()
    {
        if (IsPlaying) yield break;
        CoverScreen();
        if (Blocked) yield break;

        bool allowed = false;
        yield return DevicePermissions.Request(DevicePermissions.Kind.Camera, ok => allowed = ok);
        if (!allowed)
        {
            GameDialog.Show("The camera is closed",
                "With the camera you keep a picture of your adventure. You can allow it in the settings, or play on without it.",
                "Open settings", DevicePermissions.OpenAppSettings, "Play without it");
            while (!DevicePermissions.Has(DevicePermissions.Kind.Camera)) yield return new WaitForSecondsRealtime(0.5f);
            GameDialog.Close();
        }

        string device = FindBackCamera();
        if (device == null)
        {
            Debug.LogWarning("This device has no camera.");
            yield break;
        }

        Texture = new WebCamTexture(device, RequestedWidth, RequestedHeight, RequestedFps);
        _display.texture = Texture;
        Texture.Play();

        // The size and the rotation are wrong until the first real frame.
        float waited = 0f;
        while (Texture != null && Texture.width <= 16 && waited < FirstFrameTimeout)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }
        if (Texture == null) yield break;
        FitToScreen();
        _display.color = Color.white;
    }

    public void Close()
    {
        if (Texture == null) return;
        Texture.Stop();
        _display.texture = null;
        _display.color = NoPicture;
        Object.Destroy(Texture);
        Texture = null;
    }

    // Dark until the first frame, and for as long as the camera may not be used.
    // Turned like the picture of most phones, because the frame around it turns with it.
    private void CoverScreen()
    {
        _display.color = NoPicture;
        _display.rectTransform.sizeDelta = new Vector2(_area.y, _area.x);
        _display.rectTransform.localEulerAngles = new Vector3(0, 0, -90);
    }

    /// <summary>How much more than the drawn page a long screen shows. The page hangs from the top.</summary>
    public static float ExtraLength(int screenWidth, int screenHeight) =>
        2f * Mathf.Max(0f, DrawnWidth * screenHeight / screenWidth - DrawnHeight); // it grows from its middle

    private void FitToScreen()
    {
        int angle = Texture.videoRotationAngle;
        RectTransform rect = _display.rectTransform;
        rect.sizeDelta = CoverSize(_area, Texture.width, Texture.height, angle);
        rect.localEulerAngles = new Vector3(0, 0, -angle);
        rect.localScale = new Vector3(1, Texture.videoVerticallyMirrored ? -1 : 1, 1);
    }

    /// <summary>Size of the unrotated picture so that, once rotated, it covers the whole area.</summary>
    public static Vector2 CoverSize(Vector2 area, float width, float height, int angle)
    {
        bool sideways = angle % 180 != 0;
        float shownWidth = sideways ? height : width;
        float shownHeight = sideways ? width : height;
        float scale = Mathf.Max(area.x / shownWidth, area.y / shownHeight);
        return new Vector2(width * scale, height * scale);
    }

    private static string FindBackCamera()
    {
        WebCamDevice[] devices = WebCamTexture.devices;
        if (devices.Length == 0) return null;
        foreach (WebCamDevice device in devices)
            if (!device.isFrontFacing) return device.name;
        return devices[0].name;
    }

    /// <summary>A copy of the current frame, turned upright. The caller destroys it.</summary>
    public Texture2D TakePhoto()
    {
        int width = Texture.width, height = Texture.height;
        Color32[] source = Texture.GetPixels32();
        Color32[] upright = RotateClockwise(source, width, height, Texture.videoRotationAngle, Texture.videoVerticallyMirrored);
        bool sideways = Texture.videoRotationAngle % 180 != 0;
        var photo = new Texture2D(sideways ? height : width, sideways ? width : height, TextureFormat.RGB24, false);
        photo.SetPixels32(upright);
        photo.Apply();
        return photo;
    }

    /// <summary>Rotates pixels stored row by row from the bottom, as Unity does.</summary>
    public static Color32[] RotateClockwise(Color32[] source, int width, int height, int angle, bool flipVertically)
    {
        var result = new Color32[source.Length];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Color32 pixel = source[(flipVertically ? height - 1 - y : y) * width + x];
                int target;
                switch (angle)
                {
                    case 90: target = (width - 1 - x) * height + y; break;
                    case 180: target = (height - 1 - y) * width + (width - 1 - x); break;
                    case 270: target = x * height + (height - 1 - y); break;
                    default: target = y * width + x; break;
                }
                result[target] = pixel;
            }
        }
        return result;
    }
}

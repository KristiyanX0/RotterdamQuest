using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

public class GalleryService : MonoBehaviour
{
    private const string AlbumName = "Rotterdam_Quest";
    private const string FileNameStart = "Rotterdam_Quest_Captured_Image_";

    private const int JpgQuality = 92; // much faster to save than PNG, and four times smaller

    /// <summary>Saves a copy of the picture. Whoever took the picture frees its memory.</summary>
    public async void saveImage(Texture2D image)
    {
        if (image == null)
        {
            Debug.LogError("Image is null");
            return;
        }

        string fileName = FileNameStart + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".jpg";
        byte[] jpg = await ToJpg(image);
        NativeGallery.Permission permission = NativeGallery.SaveImageToGallery(jpg, AlbumName, fileName,
            (saved, path) => Debug.Log(saved ? "Image saved to " + path : "The image was not saved"));

        if (permission == NativeGallery.Permission.Denied)
        {
            GameDialog.Show("The picture was not saved",
                "The game may not add pictures to your gallery. You can allow it in the settings of the game.",
                "Open settings", DevicePermissions.OpenAppSettings, "Not now");
        }
    }

    /// <summary>Takes a phone about a second, so it happens beside the game and the picture does not freeze.</summary>
    public static Task<byte[]> ToJpg(Texture2D image)
    {
        byte[] pixels = image.GetRawTextureData(); // a copy: the picture may be gone before it is ready
        GraphicsFormat format = image.graphicsFormat;
        uint width = (uint)image.width, height = (uint)image.height;
        return Task.Run(() => ImageConversion.EncodeArrayToJPG(pixels, format, width, height, 0, JpgQuality));
    }
}

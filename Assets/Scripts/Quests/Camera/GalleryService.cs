using System;
using UnityEngine;

class GalleryService : MonoBehaviour
{
    private const string AlbumName = "Rotterdam_Quest";
    private const string FileNameStart = "Rotterdam_Quest_Captured_Image_";

    private const int JpgQuality = 92; // much faster to save than PNG, and four times smaller

    /// <summary>Saves a copy of the picture. Whoever took the picture frees its memory.</summary>
    public void saveImage(Texture2D image)
    {
        if (image == null)
        {
            Debug.LogError("Image is null");
            return;
        }

        string fileName = FileNameStart + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".jpg";
        NativeGallery.Permission permission = NativeGallery.SaveImageToGallery(image.EncodeToJPG(JpgQuality), AlbumName, fileName,
            (saved, path) => Debug.Log(saved ? "Image saved to " + path : "The image was not saved"));

        if (permission == NativeGallery.Permission.Denied)
        {
            GameDialog.Show("The picture was not saved",
                "The game may not add pictures to your gallery. You can allow it in the settings of the game.",
                "Open settings", DevicePermissions.OpenAppSettings, "Not now");
        }
    }
}

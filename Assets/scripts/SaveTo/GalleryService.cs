using System;
using UnityEngine;

class GalleryService : MonoBehaviour
{
    private const string AlbumName = "Rotterdam_Quest";
    private const string FileNameStart = "Rotterdam_Quest_Captured_Image_";

    /// <summary>Saves the picture and then frees its memory, so do not use it afterwards.</summary>
    public void saveImage(Texture2D image)
    {
        if (image == null)
        {
            Debug.LogError("Image is null");
            return;
        }

        string fileName = FileNameStart + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png";
        NativeGallery.Permission permission = NativeGallery.SaveImageToGallery(image, AlbumName, fileName,
            (saved, path) => Debug.Log(saved ? "Image saved to " + path : "The image was not saved"));
        Destroy(image);

        if (permission == NativeGallery.Permission.Denied)
        {
            GameDialog.Show("The picture was not saved",
                "The game may not add pictures to your gallery. You can allow it in the settings of the game.",
                "Open settings", DevicePermissions.OpenAppSettings, "Not now");
        }
    }
}

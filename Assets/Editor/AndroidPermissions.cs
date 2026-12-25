using System.IO;
using System.Xml;
using UnityEditor.Android;

/// <summary>
/// Saving a photo needs storage access only up to Android 9. Without this limit the store page
/// tells every player that the game reads the files of the phone.
/// </summary>
public class AndroidPermissions : IPostGenerateGradleAndroidProject
{
    private const string Android = "http://schemas.android.com/apk/res/android";
    private const string LastVersionThatNeedsStorage = "28";

    public int callbackOrder => 100;

    public void OnPostGenerateGradleAndroidProject(string unityLibrary)
    {
        string path = Path.Combine(unityLibrary, "src/main/AndroidManifest.xml");
        var manifest = new XmlDocument();
        manifest.Load(path);
        LimitToOldPhones(manifest, "android.permission.READ_EXTERNAL_STORAGE");
        LimitToOldPhones(manifest, "android.permission.WRITE_EXTERNAL_STORAGE");
        manifest.Save(path);
    }

    private static void LimitToOldPhones(XmlDocument manifest, string permission)
    {
        XmlElement element = null;
        foreach (XmlElement existing in manifest.DocumentElement.GetElementsByTagName("uses-permission"))
            if (existing.GetAttribute("name", Android) == permission) element = existing;

        if (element == null)
        {
            element = manifest.CreateElement("uses-permission");
            element.SetAttribute("name", Android, permission);
            manifest.DocumentElement.AppendChild(element);
        }
        element.SetAttribute("maxSdkVersion", Android, LastVersionThatNeedsStorage);
    }
}

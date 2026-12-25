using UnityEditor;
using UnityEngine;

/// <summary>
/// Texture settings for phones. Run it again after adding artwork.
/// Sheets wider than 8192 do not load at all on many phones, and uncompressed ones take over 100 MB each.
/// </summary>
public static class MobileTextures
{
    private const int LargestSheet = 8192;
    private const int MapSize = 4096;
    private static readonly string[] Platforms = { "Android", "iPhone" };

    [MenuItem("Tools/Rotterdam Quest/Optimize Textures for Phones")]
    public static void Optimize()
    {
        int changed = 0;
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer) continue;

                importer.GetSourceTextureWidthAndHeight(out int width, out int height);
                int longest = Mathf.Max(width, height);
                bool isMap = path.Contains("/Art/Map/Map");
                bool isSheet = longest > 2400;

                int maxSize = isMap ? MapSize : Mathf.Min(importer.maxTextureSize, LargestSheet);
                // Big sheets are shown for a moment and hide small losses; text and buttons do not.
                TextureImporterFormat format = isMap || isSheet ? TextureImporterFormat.ASTC_8x8 : TextureImporterFormat.ASTC_5x5;

                bool dirty = false;
                foreach (string platform in Platforms)
                {
                    TextureImporterPlatformSettings settings = importer.GetPlatformTextureSettings(platform);
                    if (settings.overridden && settings.maxTextureSize == maxSize && settings.format == format) continue;
                    settings.overridden = true;
                    settings.maxTextureSize = maxSize;
                    settings.format = format;
                    importer.SetPlatformTextureSettings(settings);
                    dirty = true;
                }
                if (!dirty) continue;
                importer.SaveAndReimport();
                changed++;
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }
        Debug.Log("PERF textures changed: " + changed);
    }
}

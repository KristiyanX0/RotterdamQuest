using UnityEditor;
using UnityEngine;

/// <summary>
/// Sound settings for phones. Run it again after adding sounds.
/// Music is read from the storage while it plays; unpacked it takes tens of MB of memory.
/// </summary>
public static class AudioForPhones
{
    [MenuItem("Tools/Rotterdam Quest/Optimize Sounds for Phones")]
    public static void Optimize()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" }))
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(importer.assetPath);
            bool isMusic = clip.length > 15f;

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = isMusic ? 0.5f : 0.7f;
            settings.loadType = isMusic ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            settings.preloadAudioData = !isMusic;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = !isMusic; // phones play short sounds from one speaker
            importer.loadInBackground = isMusic;
            importer.SaveAndReimport();
            Debug.Log($"AUDIO {clip.name}: {clip.length:F1} s, {(isMusic ? "music" : "sound")}");
        }
    }
}

using System.Collections;
using System.Linq;
using NUnit.Framework;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>Not a pass/fail test: writes numbers to the log, to compare before and after a change. Run it by name.</summary>
[Explicit]
public class PerformanceReport
{
    [Test]
    public void TextureMemoryPerScene()
    {
        var size = typeof(Editor).Assembly.GetType("UnityEditor.TextureUtil").GetMethod("GetStorageMemorySizeLong");
        foreach (var scene in EditorBuildSettings.scenes.Where(s => s.enabled))
        {
            var textures = AssetDatabase.GetDependencies(scene.path, true)
                .Select(AssetDatabase.LoadMainAssetAtPath).OfType<Texture2D>()
                .Select(t => (texture: t, bytes: (long)size.Invoke(null, new object[] { t })))
                .OrderByDescending(t => t.bytes).ToList();
            Debug.Log($"PERF {scene.path}: {textures.Sum(t => t.bytes) / 1048576} MB in {textures.Count} textures; biggest: "
                + string.Join(", ", textures.Take(4).Select(t => $"{t.texture.name} {t.texture.width}x{t.texture.height} {t.texture.format} {t.bytes / 1048576} MB")));
        }
    }

    [UnityTest]
    public IEnumerator InterfaceCostWhileWalking()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/IN_GAME_SCENE.unity");
        yield return new EnterPlayMode();
        for (int i = 0; i < 30; i++) yield return null;
        GameDialog.Close();

        using var batches = ProfilerRecorder.StartNew(ProfilerCategory.Gui, "Canvas.BuildBatch", 600);
        using var geometry = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 600);
        using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 600);
        const int frames = 300;
        for (int i = 0; i < frames; i++)
        {
            PlayerLocation.Simulated = new Vector2(4.4733f + i * 0.00001f, 51.9171f);
            yield return null;
        }
        Debug.Log($"PERF walking: canvas batches {Average(batches) / 1e6:F3} ms, main thread {Average(geometry) / 1e6:F2} ms, garbage {Average(gc) / 1024:F1} KB per frame");
        Debug.Log($"PERF overdraw: the screen is filled {Overdraw():F1} times by the interface");
        yield return new ExitPlayMode();
    }

    private static double Average(ProfilerRecorder recorder)
    {
        double sum = 0;
        for (int i = 0; i < recorder.Count; i++) sum += recorder.GetSample(i).Value;
        return recorder.Count == 0 ? -1 : sum / recorder.Count;
    }

    private static double Overdraw()
    {
        double filled = 0;
        foreach (Image image in Object.FindObjectsByType<Image>())
        {
            Rect rect = image.rectTransform.rect;
            double part = 1;
            if (image.useSpriteMesh && image.sprite != null && image.type == Image.Type.Simple)
            {
                Vector2[] v = image.sprite.vertices;
                ushort[] t = image.sprite.triangles;
                double area = 0;
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector2 a = v[t[i + 1]] - v[t[i]], b = v[t[i + 2]] - v[t[i]];
                    area += Mathf.Abs(a.x * b.y - a.y * b.x) / 2;
                }
                part = area / (image.sprite.bounds.size.x * image.sprite.bounds.size.y);
            }
            Vector3 scale = image.rectTransform.lossyScale;
            double width = System.Math.Min(System.Math.Abs(rect.width * scale.x), Screen.width);
            double height = System.Math.Min(System.Math.Abs(rect.height * scale.y), Screen.height);
            filled += width * height * part;
        }
        return filled / (Screen.width * (double)Screen.height);
    }
}

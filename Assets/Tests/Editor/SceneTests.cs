using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class SceneTests
{
    private static IEnumerable<string> BuildScenes =>
        EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path);

    [Test]
    public void SceneHasNoMissingScripts([ValueSource(nameof(BuildScenes))] string path)
    {
        Scene scene = EditorSceneManager.OpenScene(path);
        List<string> broken = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Where(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0)
            .Select(t => t.name).ToList();
        Assert.IsEmpty(broken, string.Join(", ", broken));
    }

    [Test]
    public void EveryLoadedSceneIsInTheBuild([ValueSource(nameof(BuildScenes))] string path)
    {
        Scene scene = EditorSceneManager.OpenScene(path);
        var names = new HashSet<string>(BuildScenes.Select(System.IO.Path.GetFileNameWithoutExtension));
        foreach (Component component in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)))
        {
            if (component == null) continue;
            SerializedProperty property = new SerializedObject(component).GetIterator();
            while (property.Next(true))
            {
                if (property.name != "m_MethodName" || property.propertyType != SerializedPropertyType.String
                    || property.stringValue != "LoadScene") continue;
                string call = property.propertyPath.Substring(0, property.propertyPath.LastIndexOf('.'));
                string target = property.serializedObject.FindProperty(call + ".m_Arguments.m_StringArgument").stringValue;
                Assert.IsTrue(names.Contains(target), component.name + " loads '" + target + "', which is not in the build");
            }
        }
    }

    /// <summary>Plays every scene for a moment. Any error or exception in the console fails the test.</summary>
    [UnityTest]
    public IEnumerator SceneRunsWithoutErrors([ValueSource(nameof(BuildScenes))] string path)
    {
        EditorSceneManager.OpenScene(path);
        yield return new EnterPlayMode();
        PhoneCamera.Blocked = true;
        for (int frame = 0; frame < 90; frame++) yield return null;
        yield return new ExitPlayMode();
    }

    [Test]
    public void EveryButtonHasASound([ValueSource(nameof(BuildScenes))] string path)
    {
        EditorSceneManager.OpenScene(path);
        var silent = UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include)
            .Where(b => b.name != "Shield") // BattleSounds plays it when the shield is really raised
            .Where(b => !b.TryGetComponent(out PlaySound sound) || sound.soundClip == null)
            .Where(b => !Enumerable.Range(0, b.onClick.GetPersistentEventCount()).Any(i => b.onClick.GetPersistentMethodName(i) == "PlaySound"))
            .Select(b => b.name).ToList();
        CollectionAssert.IsEmpty(silent);
    }

    [Test]
    public void EveryEventOfTheBattleHasASound()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/AR/AR test.unity");
        SerializedProperty field = new SerializedObject(UnityEngine.Object.FindAnyObjectByType<BattleSounds>()).GetIterator();
        while (field.NextVisible(true))
            if (field.propertyType == SerializedPropertyType.ObjectReference) Assert.IsNotNull(field.objectReferenceValue, field.name);
    }

    [Test]
    public void TheGameHasItsOwnIcon()
    {
        foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(UnityEditor.Build.NamedBuildTarget.Android))
            foreach (PlatformIcon icon in PlayerSettings.GetPlatformIcons(UnityEditor.Build.NamedBuildTarget.Android, kind))
                Assert.IsNotNull(icon.GetTexture(), $"{kind} {icon.width}");
    }
}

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
}

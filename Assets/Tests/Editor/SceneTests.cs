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
        EditorSceneManager.OpenScene("Assets/Scenes/Battle.unity");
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

    // The pages are drawn 2400 high and hang from the top. A longer phone showed the map under them.
    [Test]
    public void DarkPagesReachTheEdgeOfLongPhones()
    {
        const float LongPhone = 2800f, Drawn = 2400f;
        var tooShort = new List<string>();
        var pages = new List<GameObject> { AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/CanvasCredits.prefab") };
        foreach (string path in BuildScenes)
        {
            Scene scene = EditorSceneManager.OpenScene(path);
            Check(scene.GetRootGameObjects(), scene.name);
        }
        Check(pages, "credits");
        CollectionAssert.IsEmpty(tooShort);

        void Check(IEnumerable<GameObject> roots, string where)
        {
            foreach (var image in roots.SelectMany(r => r.GetComponentsInChildren<UnityEngine.UI.Image>(true)))
            {
                if (image.sprite == null || image.sprite.name != "Bg Base") continue;
                bool followsTheScreen = true;
                float scale = 1f;
                for (Transform t = image.transform; !t.TryGetComponent(out Canvas _); t = t.parent)
                {
                    var rect = (RectTransform)t;
                    followsTheScreen &= rect.anchorMin.y == 0f && rect.anchorMax.y == 1f && rect.sizeDelta.y > -1f && rect.localScale.y > 0.99f;
                    scale *= rect.localScale.y;
                }
                if (!followsTheScreen && image.rectTransform.rect.height * scale < Drawn + 2f * (LongPhone - Drawn))
                    tooShort.Add(where + "/" + image.transform.parent.name + "/" + image.name);
            }
        }
    }

    [Test]
    public void TheHintBeforeTheBattleHasTheLettersOfTheGame()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Battle.unity");
        var text = GameObject.Find("Position your phone").GetComponentInChildren<TMPro.TMP_Text>();
        Assert.IsNotNull(text, "the hint is still a picture with other letters");
        Assert.AreEqual(GameDialog.Font, text.font);
        StringAssert.Contains("shadow", text.text);
    }

    // A letter that is missing in the font of the game is drawn with another one.
    [Test]
    public void FontOfTheGameHasEveryLetterItNeeds()
    {
        var data = AssetDatabase.LoadAssetAtPath<SideQuestRewardsData>("Assets/Data/SideQuests/SideQuestRewardsRotterdam.asset");
        string[] places = data.RewardsData.Select(place => place.placeName).ToArray();
        Assert.AreEqual(10, places.Length);
        List<TMPro.TMP_FontAsset> fonts = GameDialog.Font.fallbackFontAssetTable.Append(GameDialog.Font).ToList();
        foreach (string text in places)
            foreach (char letter in text)
                Assert.IsTrue(fonts.Any(font => font.characterLookupTable.ContainsKey(letter)), $"no '{letter}' for {text}");
    }

    // The parts were cut from one drawing: a stretched one is the wrong picture.
    [Test]
    public void SwordAndStoneKeepTheirShape()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Adventure.unity");
        var effect = UnityEngine.Object.FindObjectsByType<SwordFromStone>(FindObjectsInactive.Include).Single();
        foreach (Transform part in effect.transform)
        {
            Vector2 drawn = part.GetComponent<UnityEngine.UI.Image>().sprite.rect.size;
            Assert.AreEqual(((RectTransform)part).sizeDelta, drawn, part.name);
        }
    }

    // The pages of the story play an animation by the name of its file.
    [TestCase("Assets/Scenes/Intro.unity"), TestCase("Assets/Prefabs/CanvasHowToPlay.prefab")]
    public void EveryPageOfTheStoryFindsItsAnimation(string path)
    {
        SpriteAnimationManager[] pages;
        if (path.EndsWith(".prefab")) pages = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<SpriteAnimationManager>(true);
        else
        {
            EditorSceneManager.OpenScene(path);
            pages = UnityEngine.Object.FindObjectsByType<SpriteAnimationManager>(FindObjectsInactive.Include);
        }
        Assert.IsNotEmpty(pages);
        foreach (SpriteAnimationManager page in pages)
        {
            var controller = (UnityEditor.Animations.AnimatorController)page.animator.runtimeAnimatorController;
            string[] states = controller.layers[0].stateMachine.states.Select(s => s.state.name).ToArray();
            foreach (AnimationClip clip in page.animations) CollectionAssert.Contains(states, clip.name);
        }
    }
}

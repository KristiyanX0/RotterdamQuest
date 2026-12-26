using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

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

    private static readonly (string left, string right)[] PairsOfButtons =
        { ("YES", "NO"), ("<", ">"), ("FailButton", "CameraButton"), ("BackButton", "TakePhotoButton") };

    /// <summary>
    /// Measures every page on a screen of 1080 x 2400. One pixel was enough to see the live camera beside its frame,
    /// so whatever is made for the whole width must reach both sides, and buttons in pairs must mirror each other.
    /// </summary>
    [Test]
    public void EverythingIsInLine([ValueSource(nameof(BuildScenes))] string path)
    {
        EditorSceneManager.OpenScene(path);
        var wrong = new List<string>();
        foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
        {
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (!canvas.isRootCanvas || scaler == null || canvas.renderMode == RenderMode.WorldSpace) continue;
            var screen = (RectTransform)canvas.transform;
            float width = scaler.referenceResolution.x, height = width * 2400f / 1080f;
            scaler.enabled = false;
            canvas.renderMode = RenderMode.WorldSpace; // only so its size can be chosen
            screen.localScale = Vector3.one;
            screen.sizeDelta = new Vector2(width, height);
            Canvas.ForceUpdateCanvases();

            foreach (Graphic layer in canvas.GetComponentsInChildren<Graphic>(true))
            {
                string name = PathOf(layer.transform);
                if (name.ToLower().Contains("/references/") || layer is TMPro.TMP_Text) continue; // drawings to compare with
                Rect box = BoxOn(screen, layer.rectTransform);
                if (box.width < width * 0.97f) continue;
                float left = box.xMin + width / 2f, right = width / 2f - box.xMax;
                if (left > 0.5f || right > 0.5f) wrong.Add($"{name}: left {left:0.#}, right {right:0.#}");
                if (box.height < height * 0.98f || box.height > height * 1.02f) continue;
                float bottom = box.yMin + height / 2f, top = height / 2f - box.yMax;
                if (Mathf.Min(Mathf.Abs(bottom), Mathf.Abs(top)) < 8f && Mathf.Max(bottom, top) > 0.5f)
                    wrong.Add($"{name}: bottom {bottom:0.#}, top {top:0.#}");
            }
            foreach (RectTransform one in canvas.GetComponentsInChildren<RectTransform>(true))
                foreach ((string left, string right) in PairsOfButtons)
                {
                    if (one.name != left || !(one.parent.Find(right) is RectTransform other)) continue;
                    Vector2 a = BoxOn(screen, one).center, b = BoxOn(screen, other).center;
                    if (b.x - a.x < 20f || a.y < -height / 2f) continue; // only one of them is shown, or they are off the screen
                    if (Mathf.Abs(a.x + b.x) > 0.5f || Mathf.Abs(a.y - b.y) > 0.5f) wrong.Add($"{PathOf(one)} {a} and {right} {b}");
                }
        }
        Assert.IsEmpty(wrong, string.Join("\n", wrong));
    }

    [Test]
    public void SpecialMovesStandEvenly()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Battle.unity");
        Transform panel = Object.FindObjectsByType<Button>(FindObjectsInactive.Include).First(b => b.name == "EffectButtonMiddle").transform.parent;
        Vector2[] places = new[] { "EffectButtonLeft", "EffectButtonMiddle", "EffectButtonRight" }
            .Select(name => (Vector2)panel.Find(name).localPosition).ToArray();
        Assert.AreEqual(places[1].x - places[0].x, places[2].x - places[1].x, 0.5f);
        Assert.IsTrue(places.All(place => Mathf.Abs(place.y - places[0].y) < 0.5f));
    }

    /// <summary>The pages are drawn for exactly this screen. Made smaller and stretched again they are blurred.</summary>
    [Test]
    public void DrawingsOfWholePagesKeepTheirSize()
    {
        IEnumerable<string> blurred = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art" }).Select(AssetDatabase.GUIDToAssetPath)
            .Where(path =>
            {
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return false;
                importer.GetSourceTextureWidthAndHeight(out int width, out int height);
                TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
                return width <= 1200 && height <= 2520 && (android.overridden ? android.maxTextureSize : importer.maxTextureSize) < height;
            });
        Assert.IsEmpty(blurred);
    }

    /// <summary>A photo that ends a few pixels before the edge of the page shows a thin line of what lies under it.</summary>
    [Test]
    public void DrawingsReachTheEdgesOfThePage()
    {
        var lines = new List<string>();
        foreach (string path in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art" }).Select(AssetDatabase.GUIDToAssetPath))
        {
            if (!path.EndsWith(".png") || path.Contains("/Templates/") || !(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            if (width != 1080 || height != 2400) continue;

            var page = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            page.LoadImage(System.IO.File.ReadAllBytes(path));
            Color32[] pixels = page.GetPixels32();
            UnityEngine.Object.DestroyImmediate(page);

            foreach (string side in new[] { "left", "right", "top", "bottom" })
            {
                bool upright = side == "left" || side == "right";
                int length = upright ? height : width;
                Color32 At(int depth, int along) => pixels[side switch
                {
                    "left" => along * width + depth,
                    "right" => along * width + width - 1 - depth,
                    "bottom" => depth * width + along,
                    _ => (height - 1 - depth) * width + along
                }];
                for (int depth = 1; depth <= 40; depth++)
                {
                    int jumps = Enumerable.Range(0, length / 4).Count(i => Differ(At(depth - 1, i * 4), At(depth, i * 4)));
                    if (jumps > length / 4 * 0.55f) lines.Add($"{path}: a line of {depth} px on the {side}");
                }
            }
        }
        Assert.IsEmpty(lines);
    }

    private static bool Differ(Color32 a, Color32 b) =>
        Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Abs(a.g - b.g), Mathf.Abs(a.b - b.b), Mathf.Abs(a.a - b.a)) > 12;

    private static string PathOf(Transform item) => item.parent == null ? item.name : PathOf(item.parent) + "/" + item.name;

    private static Rect BoxOn(RectTransform screen, RectTransform item)
    {
        var corners = new Vector3[4];
        item.GetWorldCorners(corners);
        Vector3[] points = corners.Select(corner => screen.InverseTransformPoint(corner)).ToArray();
        return Rect.MinMaxRect(points.Min(p => p.x), points.Min(p => p.y), points.Max(p => p.x), points.Max(p => p.y));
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

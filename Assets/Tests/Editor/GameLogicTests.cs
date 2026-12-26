using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class GameLogicTests
{
    private const string RotterdamRewards =
        "Assets/Data/SideQuests/SideQuestRewardsRotterdam.asset";
    private const string Inventory = "Assets/Data/Inventory/InventoryData.asset";

    private readonly List<Object> _created = new List<Object>();
    private int _step;
    private string _items, _markers;

    [SetUp]
    public void KeepRealProgress()
    {
        _step = PlayerPrefs.GetInt("progress.step", 0);
        _items = PlayerPrefs.GetString("progress.items", "");
        _markers = PlayerPrefs.GetString("progress.markers", "");
        GameProgress.Reset();
    }

    [TearDown]
    public void RestoreRealProgress()
    {
        _created.ForEach(Object.DestroyImmediate);
        _created.Clear();
        PlayerPrefs.SetInt("progress.step", _step);
        PlayerPrefs.SetString("progress.items", _items);
        PlayerPrefs.SetString("progress.markers", _markers);
    }

    private GameObject Create(string name, params System.Type[] components)
    {
        var created = new GameObject(name, components);
        _created.Add(created);
        return created;
    }

    private static void Set(object target, string field, object value) =>
        target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            .SetValue(target, value);

    private static void Call(object target, string method) =>
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            .Invoke(target, null);

    [Test]
    public void MapCornersMatchTheDocument()
    {
        GeoMap map = GeoMap.ForCity(0);
        Assert.That(map.BottomLeft.x, Is.EqualTo(4.4619188983712155f).Within(1e-5f));
        Assert.That(map.TopRight.y, Is.EqualTo(51.927907343742206f).Within(1e-5f));
        Vector2 center = map.ToNormalized((map.BottomLeft.x + map.TopRight.x) / 2, (map.BottomLeft.y + map.TopRight.y) / 2);
        Assert.That(center.x, Is.EqualTo(0.5f).Within(0.001f));
        Assert.That(center.y, Is.EqualTo(0.5f + GeoMap.DrawnNorthShift).Within(0.001f));
    }

    [Test]
    public void NorthIsUpInEveryCity([NUnit.Framework.Range(0, 5)] int city)
    {
        GeoMap map = GeoMap.ForCity(city);
        Assert.IsTrue(map.IsValid);
        float x = (map.BottomLeft.x + map.TopRight.x) / 2;
        Assert.Greater(map.ToNormalized(x, map.TopRight.y).y, map.ToNormalized(x, map.BottomLeft.y).y);
    }

    [Test]
    public void EverySideQuestLeadsToRotterdamAndHasItsOwnReward()
    {
        var data = AssetDatabase.LoadAssetAtPath<SideQuestRewardsData>(RotterdamRewards);
        for (int id = 1; id <= 10; id++)
        {
            var reward = data.Find(id);
            Assert.IsNotNull(reward, "side quest " + id);
            Assert.IsTrue(GeoMap.ForCity(0).Contains(reward.mapX, reward.mapY), "side quest " + id + " is not in Rotterdam");
            StringAssert.StartsWith($"SideQuestReward_{id:00}.", AssetDatabase.GetAssetPath(reward.icon).Split('/').Last());
        }
    }

    // From the authors' document "Side Q Coordinats". Once these were shifted by one row.
    [TestCase(1, 51.915704f, 4.476432f, TestName = "Side quest 1 leads to Wunderbar")]
    [TestCase(2, 51.917758f, 4.472995f, TestName = "Side quest 2 leads to Kaapse Maria")]
    [TestCase(3, 51.91695f, 4.472009f, TestName = "Side quest 3 leads to Cafe Stalles")]
    [TestCase(4, 51.917191f, 4.469304f, TestName = "Side quest 4 leads to KINO")]
    [TestCase(5, 51.917173f, 4.469708f, TestName = "Side quest 5 leads to Das Brot")]
    [TestCase(6, 51.915179f, 4.475545f, TestName = "Side quest 6 leads to Hamburg")]
    [TestCase(7, 51.917392f, 4.480875f, TestName = "Side quest 7 leads to Tensai Ramen")]
    [TestCase(8, 51.92363f, 4.468886f, TestName = "Side quest 8 leads to Lebkov & Sons")]
    [TestCase(9, 51.915763f, 4.485859f, TestName = "Side quest 9 leads to Harvest Cafe & Bakery")]
    [TestCase(10, 51.917116f, 4.473773f, TestName = "Side quest 10 leads to Coffee Company")]
    public void SideQuestLeadsToItsPlace(int id, float latitude, float longitude)
    {
        var reward = AssetDatabase.LoadAssetAtPath<SideQuestRewardsData>(RotterdamRewards).Find(id);
        Assert.That(reward.mapY, Is.EqualTo(latitude).Within(1e-5f));
        Assert.That(reward.mapX, Is.EqualTo(longitude).Within(1e-5f));
    }

    [Test]
    public void MarkerAndPlayerMeetAtTheSamePlace([Values(0.5f, 1f, 2f)] float zoom)
    {
        const float longitude = 4.473303f, latitude = 51.917131f; // the starting point of the quest
        var controller = Create("controller").AddComponent<DynamicMapController>();
        controller.mapImage = Create("map", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        RectTransform map = controller.mapImage.rectTransform;
        map.sizeDelta = new Vector2(1000, 1100);
        map.anchoredPosition = new Vector2(70, -40); // moved by a finger
        controller.SetCity(0);
        controller.SetZoom(zoom);

        Vector2 marker = controller.Map.ToLocal(longitude, latitude, map.rect.size, map.pivot);
        Vector2 markerOnScreen = map.anchoredPosition + marker * zoom;
        Assert.That((markerOnScreen - controller.PositionOf(longitude, latitude)).magnitude, Is.LessThan(0.01f));
    }

    [Test]
    public void WalkingNorthMovesTheIconUp()
    {
        var controller = Create("controller").AddComponent<DynamicMapController>();
        controller.mapImage = Create("map", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        controller.SetCity(0);
        controller.SetZoom(1f);
        Vector2 before = controller.PositionOf(4.4733f, 51.9171f), after = controller.PositionOf(4.4743f, 51.9181f);
        Assert.Greater(after.y, before.y);
        Assert.Greater(after.x, before.x);
    }

    [Test]
    public void EveryMarkerGetsItsOwnCoordinates()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Diamond.prefab");
        Vector2 before = prefab.GetComponent<MapMarker>().gpsCoords;
        var controller = Create("controller").AddComponent<DynamicMapController>();
        controller.mapImage = Create("map", typeof(RectTransform), typeof(Image)).GetComponent<Image>();

        var spawner = Create("spawner").AddComponent<MapMarkerSpawner>();
        spawner.rewardsData = AssetDatabase.LoadAssetAtPath<SideQuestRewardsData>(RotterdamRewards);
        spawner.markerPrefab = prefab.GetComponent<RectTransform>();
        spawner.mapRect = controller.mapImage.rectTransform;
        spawner.SpawnMarker(1);
        spawner.SpawnMarker(2);
        spawner.SpawnMarker(2);

        MapMarker[] markers = spawner.mapRect.GetComponentsInChildren<MapMarker>();
        Assert.AreEqual(2, markers.Length);
        Assert.AreNotEqual(markers[0].gpsCoords, markers[1].gpsCoords);
        Assert.AreEqual(spawner.rewardsData.Find(1).mapX, markers[0].gpsCoords.x);
        Assert.AreEqual(before, prefab.GetComponent<MapMarker>().gpsCoords, "the prefab must not change");
        CollectionAssert.AreEqual(new[] { 1, 2 }, GameProgress.Markers);
    }

    [Test]
    public void RouteFillsOnTheWay()
    {
        Assert.AreEqual(0f, QuestRoute.Walked(0, QuestRoute.EndOf(4)), "nothing before Santa");
        Assert.AreEqual(1f, QuestRoute.Walked(16, null), 0.001f, "the Alley ends the first line");
        Assert.AreEqual(2f, QuestRoute.Walked(23, null), 0.001f, "the Ladder ends the second");
        Assert.AreEqual(3f, QuestRoute.Walked(27, null), 0.001f, "the Iron Dragon ends the third");
        Assert.AreEqual(4f, QuestRoute.Walked(35, null), 0.001f, "the Egg ends the route");
        Vector2 half = (QuestRoute.EndOf(15).Value + QuestRoute.EndOf(22).Value) / 2f;
        Assert.AreEqual(1.5f, QuestRoute.Walked(17, half), 0.01f, "half of the way to the Ladder");
        Assert.AreEqual(1f, QuestRoute.Walked(17, new Vector2(4.48f, 51.99f)), 0.001f, "far away does not count");
        for (int step = 1; step < 36; step++)
        {
            Assert.GreaterOrEqual(QuestRoute.Walked(step, null), QuestRoute.Walked(step - 1, null), "step " + step);
            Assert.GreaterOrEqual(QuestRoute.WalkedAtMost(step), QuestRoute.Walked(step, null), "step " + step);
        }
    }

    [Test]
    public void TheGameShowsThePublishedPrivacyPolicy()
    {
        string published = System.IO.File.ReadAllText("Store/privacy-policy.md").Replace("\r", "");
        Assert.AreEqual(published, Resources.Load<TextAsset>("privacy-policy").text.Replace("\r", ""),
            "run Tools > Rotterdam Quest > Copy the Privacy Policy into the Game");
        string shown = PrivacyPage.ToRichText(published);
        StringAssert.DoesNotContain("**", shown);
        StringAssert.DoesNotContain("|", shown);
        StringAssert.DoesNotContain("](", shown);
    }

    [TestCase(0.7f, 0f, true)]
    [TestCase(0.3f, 0f, false)]
    [TestCase(0.2f, 3f, true)]
    [TestCase(0.9f, -3f, false)]
    public void PulledCompassGoesToTheRightPlace(float shown, float speed, bool open) =>
        Assert.AreEqual(open, CompassToggle.StaysOpen(shown, speed));

    [TestCase(3f, "10 m")]
    [TestCase(234f, "230 m")]
    [TestCase(1540f, "1.5 km")]
    public void DistanceIsEasyToRead(float meters, string text) => Assert.AreEqual(text, MarkerImage.DistanceText(meters));

    [TestCase(0.5f, 0)]
    [TestCase(1.25f, 1)]
    [TestCase(2f, 2)]
    [TestCase(9f, 2)]
    public void DiamondGrowsWithTheZoom(float zoom, int sprite) =>
        Assert.AreEqual(sprite, MarkerImage.SpriteIndex(zoom, 0.5f, 2f, 3));

    [Test]
    public void GoogleMapsLinkWorksInBulgarian()
    {
        CultureInfo old = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = new CultureInfo("bg-BG");
            StringAssert.EndsWith("query=51.91706,4.47339", OpenGoogleMaps.BuildUrl(51.91706f, 4.47339f));
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = old;
        }
    }

    [Test]
    public void WinningKeepsTheDiscoveredPlaces()
    {
        GameProgress.SetStep(12);
        GameProgress.AddMarker(3);
        GameProgress.Finish();
        Assert.IsFalse(GameProgress.HasStarted);
        CollectionAssert.AreEqual(new[] { 3 }, GameProgress.Markers);
        Assert.IsEmpty(GameProgress.Found, "its diamond belongs to the earlier adventure, not to the map of the new one");
        GameProgress.AddMarker(3);
        CollectionAssert.AreEqual(new[] { 3 }, GameProgress.Found, "found again");
        GameProgress.Reset();
        Assert.IsEmpty(GameProgress.Markers);
    }

    [Test]
    public void ItemsAreSavedOnceAndLoadedBack()
    {
        var data = AssetDatabase.LoadAssetAtPath<InventoryData>(Inventory);
        CollectionAssert.AreEquivalent(new[] { "sword", "shield", "potion", "Discount" }, data.catalog.Select(i => i.itemName));
        data.Load();
        Item sword = data.catalog.Find(i => i.itemName == "sword");
        data.AddItem(sword);
        data.AddItem(sword);

        data.inventory = new List<Item>(); // as after a restart
        data.Load();
        CollectionAssert.AreEqual(new[] { sword }, data.inventory);
        GameProgress.Reset();
        data.Load();
        Assert.IsEmpty(data.inventory);
    }

    [Test]
    public void ShieldProtectsOnlyWhileItIsRaised()
    {
        var health = Create("health").AddComponent<HeartHealth>();
        var bar = Create("bar").AddComponent<HeartBar>();
        var constants = AssetDatabase.LoadAssetAtPath<HealthSettings>(
            "Assets/Data/Health/PlayerHealth.asset");
        Set(bar, "healthSettings", constants);
        Set(bar, "hearts", new List<Image> { Create("heart", typeof(Image)).GetComponent<Image>() });
        Set(health, "healthSettings", constants);
        Set(health, "healthBar", bar);
        Call(health, "Awake");

        health.TakeDamage(15);
        Assert.AreEqual(45, health.currentHealth);
        int blocked = 0;
        health.Blocked += () => blocked++;
        health.SetShieldDefense(constants.shieldDefense);
        health.TakeDamage(15);
        Assert.AreEqual(45, health.currentHealth);
        Assert.AreEqual(1, blocked);
        health.SetShieldDefense(0);
        health.TakeDamage(500);
        Assert.AreEqual(1, blocked, "nothing was raised");
        Assert.AreEqual(0, health.currentHealth);
        health.Heal(1000);
        Assert.AreEqual(constants.maxHealthAmount, health.currentHealth);
    }

    // Total times from the document "Animation Milliseconds".
    [TestCase("Attack", 3.35f), TestCase("Idle", 2.2f)]
    public void EnemyAnimationLastsAsDesigned(string clip, float seconds) =>
        Assert.That(AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Art/Battle/Scholar/Animations/" + clip + ".anim").length,
            Is.EqualTo(seconds).Within(0.03f));

    [TestCase(1f, 0), TestCase(0.5f, 1), TestCase(0f, 2)]
    public void HeartsShowTheRightPicture(float fill, int sprite) =>
        Assert.AreEqual(sprite, HeartBar.SpriteIndex(fill, 3));

    [Test]
    public void SequenceStopsAtBothEndsAndFinishesOnce()
    {
        var sequence = Create("sequence").AddComponent<SequenceManager>();
        sequence.GameObjectElement = new List<GameObject> { Create("0"), Create("1"), Create("2") };
        sequence.forwardButton = Create("forward").AddComponent<Button>();
        sequence.backButton = Create("back").AddComponent<Button>();
        int ended = 0;
        sequence.onSequenceEnd = new UnityEngine.Events.UnityEvent();
        sequence.onSequenceEnd.AddListener(() => ended++);

        sequence.GoBack();
        Assert.AreEqual(0, sequence.getIndex());
        sequence.GoForward();
        Assert.AreEqual(0, ended);
        sequence.GoForward();
        sequence.GoForward();
        Assert.AreEqual(2, sequence.getIndex());
        Assert.AreEqual(1, ended);
        Assert.IsFalse(sequence.forwardButton.gameObject.activeSelf);
        Assert.AreEqual(0, GameProgress.Step, "only the main quest is saved");
    }

    [TestCase(0), TestCase(90), TestCase(180), TestCase(270)]
    public void CameraPictureCoversTheScreen(int angle)
    {
        Vector2 size = PhoneCamera.CoverSize(new Vector2(1080, 2400), 1920, 1080, angle);
        bool sideways = angle % 180 != 0;
        Assert.GreaterOrEqual((sideways ? size.y : size.x) + 0.01f, 1080);
        Assert.GreaterOrEqual((sideways ? size.x : size.y) + 0.01f, 2400);
        Assert.That(size.x / size.y, Is.EqualTo(1920f / 1080f).Within(0.001f), "the picture is stretched");
    }

    [Test]
    public void PhotoIsTurnedClockwise()
    {
        Color32 a = Color.red, b = Color.green, c = Color.blue; // one row: a b c
        Color32[] turned = PhoneCamera.RotateClockwise(new[] { a, b, c }, 3, 1, 90, false);
        CollectionAssert.AreEqual(new[] { c, b, a }, turned); // from the bottom up, so a is on top
        Color32[] half = PhoneCamera.RotateClockwise(new[] { a, b, c }, 3, 1, 180, false);
        CollectionAssert.AreEqual(new[] { c, b, a }, half);
    }

    [Test]
    public void PagesKeepTheirShapeOnEveryScreen()
    {
        var canvas = new GameObject("canvas", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
        var first = new GameObject("first", typeof(RectTransform));
        var second = new GameObject("second", typeof(RectTransform));
        first.transform.SetParent(canvas.transform, false);
        second.transform.SetParent(canvas.transform, false);
        var scaler = canvas.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(800, 600); // the ending was set up like this
        ScreenFit.FitPage(scaler);
        ScreenFit.FitPage(scaler); // again, as after a new scene

        Assert.AreEqual(2400f / 1080f, scaler.referenceResolution.y / scaler.referenceResolution.x, 0.001f);
        bool isShort = Screen.height < Screen.width * 2400f / 1080f - 1f;
        Assert.AreEqual(isShort ? 1f : 0f, scaler.matchWidthOrHeight);
        Transform page = ScreenFit.PageOf(canvas.transform);
        Assert.AreEqual(isShort, page != canvas.transform);
        Assert.AreEqual(first.transform, page.GetChild(0), "the order decides what covers what");
        Assert.AreEqual(second.transform, page.GetChild(1));
        Object.DestroyImmediate(canvas);
    }

    // The picture lies on its side in the scenes. Without the camera the map was seen above and below it.
    [Test]
    public void ClosedCameraIsADarkUprightScreen()
    {
        var display = new GameObject("Display", typeof(RectTransform)).AddComponent<UnityEngine.UI.RawImage>();
        try
        {
            display.rectTransform.sizeDelta = new Vector2(2400, 1080);
            PhoneCamera.Blocked = true;
            new PhoneCamera(display).Open().MoveNext();
            Vector2 size = display.rectTransform.sizeDelta;
            bool turned = Mathf.Abs(display.rectTransform.localEulerAngles.z % 180f - 90f) < 1f;
            Assert.AreEqual(new Vector2(1080, 2400), turned ? new Vector2(size.y, size.x) : size);
        }
        finally { Object.DestroyImmediate(display.gameObject); }
    }

    [TestCase(TextureFormat.RGB24)] // the camera
    [TestCase(TextureFormat.RGBA32)] // a picture of the screen
    public void PhotoIsSavedTheRightWayUp(TextureFormat format)
    {
        var photo = new Texture2D(32, 64, format, false);
        for (int y = 0; y < 64; y++) for (int x = 0; x < 32; x++) photo.SetPixel(x, y, y < 32 ? Color.red : x < 16 ? Color.green : Color.blue);
        photo.Apply();
        var saved = new Texture2D(2, 2);
        Assert.IsTrue(saved.LoadImage(GalleryService.ToJpg(photo).Result));
        Assert.AreEqual(new Vector2Int(32, 64), new Vector2Int(saved.width, saved.height));
        Assert.Greater(saved.GetPixel(8, 8).r, 0.8f);
        Assert.Greater(saved.GetPixel(6, 56).g, 0.8f);
        Assert.Greater(saved.GetPixel(26, 56).b, 0.8f);
        Object.DestroyImmediate(photo);
        Object.DestroyImmediate(saved);
    }

    [TestCase(1080, 2400, 0f)]
    [TestCase(1536, 2048, 0f)]
    [TestCase(1080, 2520, 240f)]
    [TestCase(720, 1680, 240f)]
    public void CameraReachesTheEdgeOfLongPhones(int width, int height, float expected) =>
        Assert.AreEqual(expected, PhoneCamera.ExtraLength(width, height), 0.1f);

    // With only the approximate location the phone may be kilometres away from where it says.
    [TestCase(5f, true)]
    [TestCase(40f, true)]
    [TestCase(150f, false)]
    [TestCase(2000f, false)]
    public void RoughLocationDoesNotTurnThePage(float accuracy, bool arrives)
    {
        Vector2 goblin = QuestRoute.EndOf(4).Value;
        Assert.AreEqual(arrives, QuestNavigator.HasArrived(4, goblin.x, goblin.y, accuracy));
    }

    // Each step is the number of fingers and how far the first one has moved. Only a tap closes an open sign.
    [TestCase(true, "0:0 1:0 1:3 0:0", TestName = "A touch on one place is a tap")]
    [TestCase(false, "0:0 1:0 1:80 1:0 0:0", TestName = "Moving the map is not a tap")]
    [TestCase(false, "0:0 1:0 2:0 1:0 0:0", TestName = "Zooming with two fingers is not a tap")]
    [TestCase(false, "1:0 1:0 0:0", TestName = "The touch that opened the sign is not a tap")]
    public void OnlyShortTouchesAreTaps(bool expected, string steps)
    {
        var watcher = new TapWatcher();
        bool tapped = false;
        foreach (string step in steps.Split(' '))
        {
            string[] parts = step.Split(':');
            tapped |= watcher.Step(int.Parse(parts[0]), new Vector2(500 + int.Parse(parts[1]), 900), 30f);
        }
        Assert.AreEqual(expected, tapped);
    }

    // The sign of a diamond near the edge moves to the side, so that the name can be read.
    [TestCase(540f, 0.5f)]
    [TestCase(100f, 0.1f)]
    [TestCase(1000f, 0.925f)]
    public void OpenSignStaysOnTheScreen(float diamond, float pivot) =>
        Assert.AreEqual(pivot, MarkerImage.PivotOnScreen(diamond, 800f, 1080f, 20f), 0.001f);
}

using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using Solo.MOST_IN_ONE;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>Plays the important parts of the game the way a player does. Any logged error fails the test.</summary>
public class PlaythroughTests
{
    private static readonly string[] SavedKeys = { "progress.items", "progress.markers" };

    [SetUp]
    public void KeepRealProgress()
    {
        // Entering play mode reloads the code, so fields would be lost. SessionState is not.
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        SessionState.SetInt("progress.step", PlayerPrefs.GetInt("progress.step", 0));
        foreach (string key in SavedKeys) SessionState.SetString(key, PlayerPrefs.GetString(key, ""));
        GameProgress.Reset();
    }

    [TearDown]
    public void RestoreRealProgress()
    {
        PlayerPrefs.SetInt("progress.step", SessionState.GetInt("progress.step", 0));
        foreach (string key in SavedKeys) PlayerPrefs.SetString(key, SessionState.GetString(key, ""));
        PlayerPrefs.Save();
    }

    private static T Find<T>(string name) where T : Component =>
        Resources.FindObjectsOfTypeAll<T>().First(c => c.gameObject.scene.IsValid() && c.name == name);

    private static void Press(string button) => Find<Button>(button).onClick.Invoke();

    private static IEnumerator WaitForScene(string name, float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (SceneManager.GetActiveScene().name != name && Time.realtimeSinceStartup < end) yield return null;
        Assert.AreEqual(name, SceneManager.GetActiveScene().name);
        yield return null;
        yield return null;
    }

    [UnityTest]
    public IEnumerator QuestCanBePlayedClosedAndContinued()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Adventure.unity");
        yield return new EnterPlayMode();
        PhoneCamera.Blocked = true;
        yield return null;
        yield return null;

        var sequence = Object.FindAnyObjectByType<SequenceManager>();
        int last = sequence.GameObjectElement.Count - 1;
        Assert.IsFalse(GameDialog.IsOpen, "a new game must not offer to continue");

        // Half of the way, with a reward and a marker.
        for (int step = 1; step <= last / 2; step++)
        {
            sequence.GoForward();
            Assert.AreEqual(step, sequence.getIndex());
            for (int frame = 0; frame < 5; frame++) yield return null;
        }
        Object.FindAnyObjectByType<RewardController>().AddToInventory("sword");
        MapMarkerSpawner.instance.SpawnMarker(3);

        // The phone closes the game.
        SceneManager.LoadScene("Adventure");
        yield return null;
        yield return null;
        yield return null;
        Assert.IsTrue(GameDialog.IsOpen, "the player must be asked to continue");
        Press("Continue");
        yield return null;

        sequence = Object.FindAnyObjectByType<SequenceManager>();
        Assert.AreEqual(last / 2, sequence.getIndex());
        CollectionAssert.AreEqual(new[] { "sword" }, InventoryManager.instance.inventoryData.inventory.Select(i => i.itemName));
        Assert.AreEqual(1, Object.FindObjectsByType<MapMarker>(FindObjectsInactive.Include).Length);

        // The diamond shows the name of the place first, and the way to it second.
        MarkerImage diamond = Object.FindObjectsByType<MarkerImage>(FindObjectsInactive.Include)[0];
        diamond.GetComponent<Button>().onClick.Invoke();
        Assert.IsTrue(diamond.IsOpen);
        Assert.AreEqual("Caf\u00e9 Stalles", diamond.GetComponentInChildren<TMPro.TMP_Text>().text);

        // The diamond in the open sign grows with the map, as the closed one does.
        var map = Object.FindAnyObjectByType<DynamicMapController>();
        float zoom = map.currentZoom;
        foreach (bool near in new[] { true, false })
        {
            map.SetZoom(near ? map.maxZoom : map.minZoom);
            yield return null;
            Image inSign = diamond.GetComponentsInChildren<Image>().FirstOrDefault(i => i.name == "Diamond");
            Assert.IsNotNull(inSign, "the diamond in the sign is only drawn on it");
            Assert.AreEqual(near ? diamond.markerSprites.Last() : diamond.markerSprites.First(), inSign.sprite);
        }
        map.SetZoom(zoom);

        // It does not stay open for ever.
        Vector2 open = ((RectTransform)diamond.transform).sizeDelta;
        diamond.Shrink();
        for (float end = Time.realtimeSinceStartup + 1f; diamond.IsOpen && Time.realtimeSinceStartup < end;) yield return null;
        Assert.IsFalse(diamond.IsOpen, "the sign must become a diamond again");
        Assert.Less(((RectTransform)diamond.transform).sizeDelta.x, open.x / 2f);

        diamond.GetComponent<Button>().onClick.Invoke();
        diamond.GetComponent<Button>().onClick.Invoke();
        Assert.IsFalse(diamond.IsOpen);
        Assert.IsTrue(GameDialog.IsOpen);
        Press("Back to the map");
        yield return null;

        // The things in the bag are for the battle.
        InventoryItem inBag = Object.FindObjectsByType<InventoryItem>(FindObjectsInactive.Include)[0];
        inBag.GetComponentInParent<Button>(true).onClick.Invoke();
        Assert.IsTrue(GameDialog.IsOpen, "the player must hear why nothing happens");
        yield return null;
        Assert.IsTrue(inBag != null, "and the item must stay in the bag");
        Press("Back to the map");
        yield return null;

        // A photo stays on the screen until it is closed, and then frees its memory.
        var photo = new Texture2D(108, 240);
        PhotoPreview preview = PhotoPreview.Show(Object.FindAnyObjectByType<Canvas>().transform, photo);
        yield return null;
        Assert.IsTrue(photo != null);
        preview.Close();
        yield return null;
        Assert.IsTrue(photo == null, "the photo must not stay in the memory");

        // To the end, which leads to the battle.
        while (sequence.getIndex() < last)
        {
            sequence.GoForward();
            for (int frame = 0; frame < 5; frame++) yield return null;
            if (sequence == null) break;
        }
        yield return WaitForScene("BeforeBattle", 20);
        yield return new ExitPlayMode();
    }

    /// <summary>Taking a photo keeps the phone busy for a second. That time must not count as time to look at it.</summary>
    [UnityTest]
    public IEnumerator PhotoIsShownAfterASlowMoment()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Adventure.unity");
        yield return new EnterPlayMode();
        PhoneCamera.Blocked = true;
        yield return null;
        PhotoPreview preview = PhotoPreview.Show(Object.FindAnyObjectByType<Canvas>().transform, new Texture2D(108, 240), 0.5f);
        System.Threading.Thread.Sleep(900);
        for (int frame = 0; frame < 3; frame++) yield return null;
        Assert.IsTrue(preview != null, "the photo was closed before anybody saw it");
        for (float end = Time.realtimeSinceStartup + 3f; preview != null && Time.realtimeSinceStartup < end;) yield return null;
        Assert.IsTrue(preview == null, "and it must still close by itself");
        yield return new ExitPlayMode();
    }

    /// <summary>The hand points at buttons of the map. Over the open camera it would point at nothing.</summary>
    [UnityTest]
    public IEnumerator HandOfTheTutorialIsNotOverTheCamera()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Adventure.unity");
        yield return new EnterPlayMode();
        PhoneCamera.Blocked = true;
        for (int frame = 0; frame < 5; frame++) yield return null;
        var hand = Object.FindAnyObjectByType<ArrowController>();
        Assert.IsNotNull(hand, "a new game begins with the hand");
        var camera = Object.FindAnyObjectByType<CameraButton>(FindObjectsInactive.Include);
        camera.startCameraButton.onClick.Invoke();
        yield return null;
        yield return null;
        Assert.AreEqual(0f, hand.GetComponent<CanvasGroup>()?.alpha ?? 1f, "the hand is over the camera");
        camera.stopCameraButton.onClick.Invoke();
        yield return null;
        yield return null;
        Assert.AreEqual(1f, hand.GetComponent<CanvasGroup>().alpha, "the hand must come back");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator BattleCanBeLostRetriedAndWon()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Battle.unity");
        yield return new EnterPlayMode();
        PhoneCamera.Blocked = true;
        yield return null;
        yield return null;
        Time.timeScale = 5f;

        // Lose: do nothing until the enemy wins, then try again.
        BattleManager first = BattleManager.Instance;
        Press("TogglePrefab");
        yield return null;
        Assert.IsNotNull(Object.FindAnyObjectByType<Scholar>(), "the enemy did not appear");
        float end = Time.realtimeSinceStartup + 40;
        while (!GameDialog.IsOpen && Time.realtimeSinceStartup < end) yield return null;
        Assert.IsTrue(first.IsOver, "the enemy never defeated an idle player");
        Assert.IsTrue(GameDialog.IsOpen, "the player must hear about the defeat");
        BackButton.GoBack();
        Assert.IsTrue(GameDialog.IsOpen, "the back button must not skip the question");
        Press("Try again");
        end = Time.realtimeSinceStartup + 10;
        while (first != null && Time.realtimeSinceStartup < end) yield return null; // the screen fades first
        yield return WaitForScene("Battle", 10);
        Assert.IsTrue(first == null, "the battle did not start again");

        // Win the second try.
        Assert.IsTrue(BattleManager.Instance != null, "no manager after the restart");
        Assert.IsTrue(BattleManager.Instance.sword != null, "the manager lost the sword after the restart");
        Press("TogglePrefab");
        yield return null;
        yield return null;
        // Touching the enemy before taking the sword must not log an error.
        Object.FindAnyObjectByType<Scholar>().SendMessage("OnInteraction");
        yield return null;
        BattleManager.Instance.EquipWeapon(null);
        Assert.IsTrue(BattleManager.Instance.sword.activeSelf);

        // Both weapons fly in, come to rest and leave nothing behind.
        BattleManager.Instance.EquipShield(null);
        float settled = Time.time + 2f;
        while (Time.time < settled) yield return null;
        var sword = BattleManager.Instance.sword.GetComponent<RectTransform>();
        var shield = Find<Button>("Shield").GetComponent<RectTransform>();
        Assert.Less(Vector2.Distance(new Vector2(1000, 600), sword.anchoredPosition), 1f);
        Assert.Less(Vector2.Distance(new Vector2(-300, 300), shield.anchoredPosition), 1f);
        Assert.IsTrue(shield.GetComponent<Image>().raycastTarget, "the shield must react to a finger");
        Assert.IsEmpty(Object.FindObjectsByType<WeaponSpark>());

        // One bottle: it heals once, and only a wounded player drinks it.
        BattleManager battle = BattleManager.Instance;
        var player = Find<HeartHealth>("PlayerManagerBar");
        Assert.IsFalse(battle.HealPlayer(20), "a healthy player must keep the potion");
        var hearts = Find<RectTransform>("HealthBars");
        Vector2 home = hearts.anchoredPosition;
        player.TakeDamage(30);
        Assert.IsTrue(battle.HealPlayer(20));
        Assert.AreEqual(player.Max - 10, player.currentHealth);
        Assert.IsFalse(battle.HealPlayer(20), "the bottle is empty");

        // A hit shakes the hearts and shows a red light. Afterwards everything is back in its place.
        player.TakeDamage(5);
        yield return null;
        yield return null;
        Assert.IsNotNull(GameObject.Find("HitLight"));
        settled = Time.time + 1f;
        while (Time.time < settled) yield return null;
        Assert.IsNull(GameObject.Find("HitLight"));
        Assert.AreEqual(home, hearts.anchoredPosition);

        GameProgress.SetStep(5);
        Find<HeartHealth>("EnemyManagerBar").TakeDamage(1000);
        Assert.IsTrue(battle.IsOver);
        player.TakeDamage(1000);
        Assert.IsFalse(GameDialog.IsOpen, "the winner must not lose afterwards");
        float defeated = Time.time;
        while (!SceneFade.IsVisible && Time.time - defeated < 20f) yield return null;
        Assert.Less(Time.time - defeated, 4f, "he must leave at once, not after another spell");
        yield return WaitForScene("Epilogue", 40);
        Assert.IsFalse(GameProgress.HasStarted, "a finished game starts from the beginning");

        Time.timeScale = 1f;
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator SettingsAreRememberedAndBackClosesPages()
    {
        int sound = PlayerPrefs.GetInt("settings.sound", 1), music = PlayerPrefs.GetInt("settings.music", 1);
        SessionState.SetInt("sound", sound);
        SessionState.SetInt("music", music);
        SessionState.SetBool("notice", PrivacyNotice.Seen);
        PlayerPrefs.SetInt("settings.sound", 1);
        PlayerPrefs.SetInt("settings.music", 0);
        SessionState.SetInt("vibration", PlayerPrefs.GetInt("settings.vibration", 1));
        PlayerPrefs.SetInt("settings.vibration", 0);
        PrivacyNotice.Seen = false;
        EditorSceneManager.OpenScene("Assets/Scenes/StartScreen.unity");
        yield return new EnterPlayMode();
        yield return null;
        yield return null;

        Assert.IsTrue(GameDialog.IsOpen, "the notice about Google AR must be shown once");
        Press("I understand");
        Assert.IsTrue(PrivacyNotice.Seen);
        yield return null;

        Assert.IsTrue(AudioManager.Instance.GetComponent<AudioSource>().mute, "the music was switched off last time");
        Assert.IsFalse(SoundManager.Instance.GetComponent<AudioSource>().mute);
        Press("SettingsButton");
        yield return null;
        yield return null;
        var button = Find<PressedButton>("SoundMusic");
        Assert.AreEqual(button.pressedSprite, button.GetComponent<Image>().sprite, "the button must show that the music is off");
        Press("SoundMusic");
        Assert.IsFalse(AudioManager.Instance.GetComponent<AudioSource>().mute);
        Assert.AreEqual(button.unpressedSprite, button.GetComponent<Image>().sprite);

        Assert.IsFalse(Most_HapticFeedback.HapticsEnabled, "the vibration was switched off last time");
        Press("Vibration");
        Assert.IsTrue(Most_HapticFeedback.HapticsEnabled);
        Assert.IsTrue(VibrationSwitch.IsOn);
        Assert.AreEqual("VIBRATION: ON", Find<Button>("Vibration").GetComponentInChildren<TMPro.TMP_Text>().text);

        PrivacyPage.Show();
        yield return null;
        Assert.IsTrue(PrivacyPage.IsOpen);
        BackButton.GoBack();
        Assert.IsFalse(PrivacyPage.IsOpen, "back closes the privacy policy");

        Assert.IsNotNull(Object.FindAnyObjectByType<VibrationSwitch>());
        BackButton.GoBack();
        Assert.IsNull(Object.FindAnyObjectByType<VibrationSwitch>(), "back closes the settings");
        Assert.IsFalse(GameDialog.IsOpen, "back must not ask while it closes the settings");
        Press("SettingsButton");

        Press("Credits");
        yield return null;
        Assert.IsNotNull(GameObject.Find("CanvasCredits"));
        BackButton.GoBack();
        yield return null;
        Assert.IsNull(GameObject.Find("CanvasCredits"), "back closes the credits");
        BackButton.GoBack();
        Assert.IsTrue(GameDialog.IsOpen, "back asks before leaving");
        BackButton.GoBack();
        Assert.IsFalse(GameDialog.IsOpen, "back again stays in the game");

        PlayerPrefs.SetInt("settings.sound", SessionState.GetInt("sound", 1));
        PlayerPrefs.SetInt("settings.music", SessionState.GetInt("music", 1));
        PlayerPrefs.SetInt("settings.vibration", SessionState.GetInt("vibration", 1));
        PrivacyNotice.Seen = SessionState.GetBool("notice", false);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator NewAdventureKeepsTheDiscoveredPlaces()
    {
        GameProgress.AddMarker(4);
        GameProgress.SetItems(new[] { "sword" });
        EditorSceneManager.OpenScene("Assets/Scenes/Adventure.unity");
        yield return new EnterPlayMode();
        PhoneCamera.Blocked = true;
        yield return null;
        yield return null;
        CollectionAssert.AreEqual(new[] { 4 }, GameProgress.Markers);
        CollectionAssert.IsEmpty(GameProgress.Items, "the bag of a new adventure is empty");
        yield return new ExitPlayMode();
    }
}

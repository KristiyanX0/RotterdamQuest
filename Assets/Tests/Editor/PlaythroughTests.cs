using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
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
        EditorSceneManager.OpenScene("Assets/Scenes/IN_GAME_SCENE.unity");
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
        SceneManager.LoadScene("IN_GAME_SCENE");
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

        // To the end, which leads to the battle.
        while (sequence.getIndex() < last)
        {
            sequence.GoForward();
            for (int frame = 0; frame < 5; frame++) yield return null;
            if (sequence == null) break;
        }
        yield return WaitForScene("IN_GAME_BEFORE_BATTLE", 20);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator BattleCanBeLostRetriedAndWon()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/AR/AR test.unity");
        yield return new EnterPlayMode();
        PhoneCamera.Blocked = true;
        yield return null;
        yield return null;
        Time.timeScale = 5f;

        // Lose: do nothing until the enemy wins and the battle starts again.
        BattleManager first = BattleManager.Instance;
        Press("TogglePrefab");
        yield return null;
        Assert.IsNotNull(Object.FindAnyObjectByType<PlatformInputHandler>(), "the enemy did not appear");
        float end = Time.realtimeSinceStartup + 40;
        while (first != null && Time.realtimeSinceStartup < end) yield return null;
        Assert.IsTrue(first == null, "the enemy never defeated an idle player");
        yield return WaitForScene("AR test", 10);

        // Win the second try.
        Assert.IsTrue(BattleManager.Instance != null, "no manager after the restart");
        Assert.IsTrue(BattleManager.Instance.sword != null, "the manager lost the sword after the restart");
        Press("TogglePrefab");
        yield return null;
        yield return null;
        // Touching the enemy before taking the sword must not log an error.
        Object.FindAnyObjectByType<PlatformInputHandler>().SendMessage("OnInteraction");
        yield return null;
        BattleManager.Instance.EquipWeapon(null);
        Assert.IsTrue(BattleManager.Instance.sword.activeSelf);
        GameProgress.SetStep(5);
        Find<HearthHealthManager>("EnemyManagerBar").TakeDamage(1000);
        yield return WaitForScene("EPILOGUE", 40);
        Assert.IsFalse(GameProgress.HasStarted, "a finished game starts from the beginning");

        Time.timeScale = 1f;
        yield return new ExitPlayMode();
    }
}

using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>The rules of the battle: a special move and a photo daze the Scholar, and every move rests by itself.</summary>
public class SpecialMoveTests
{
    [Test]
    public void AMoveRestsAfterItIsUsed()
    {
        var move = new SpecialMove { cooldown = 10f };
        Assert.IsTrue(move.IsReady(0f));
        Assert.AreEqual(0f, move.PartLeft(0f));
        move.Use(5f);
        Assert.IsFalse(move.IsReady(14.9f));
        Assert.AreEqual(1f, move.PartLeft(5f), 0.001f);
        Assert.AreEqual(0.5f, move.PartLeft(10f), 0.001f);
        Assert.AreEqual(5f, move.SecondsLeft(10f), 0.001f);
        Assert.IsTrue(move.IsReady(15f));
        move.Use(20f);
        move.Hasten(3f);
        Assert.IsTrue(move.IsReady(27f));
    }

    [Test]
    public void TheScholarGetsFasterWithEveryHeartHeLoses()
    {
        Assert.AreEqual(0, Scholar.StageOf(60, 60));
        Assert.AreEqual(0, Scholar.StageOf(50, 60));
        Assert.AreEqual(1, Scholar.StageOf(40, 60));
        Assert.AreEqual(1, Scholar.StageOf(30, 60));
        Assert.AreEqual(2, Scholar.StageOf(20, 60));
        Assert.AreEqual(2, Scholar.StageOf(0, 60));
    }

    [Test]
    public void WithoutARHeStaysInFrontOfThePlayer()
    {
        foreach (float side in new[] { 0f, 0.5f, 1f })
            foreach (float depth in new[] { 0f, 1f })
            {
                Vector3 still = ScholarSteps.Place(Vector3.zero, Vector3.forward, false, side, depth);
                Assert.LessOrEqual(Vector3.Angle(Vector3.forward, still), 4f);
                Vector3 around = ScholarSteps.Place(Vector3.zero, Vector3.forward, true, side, depth);
                Assert.That(around.magnitude, Is.InRange(3.5f, 6f), "his cloud must fit on the screen");
            }
        Assert.Greater(Vector3.Angle(ScholarSteps.Place(Vector3.zero, Vector3.forward, true, 0f, 0f),
            ScholarSteps.Place(Vector3.zero, Vector3.forward, true, 1f, 0f)), 45f, "with AR the player has to turn");
    }

    [Test]
    public void TheKeyShowsTheHintThatIsNeededNow()
    {
        Assert.AreEqual(BattleHints.Hint.Weapons, BattleHints.Choose(false, 1f, true, false));
        Assert.AreEqual(BattleHints.Hint.Shield, BattleHints.Choose(true, 0.2f, true, false));
        Assert.AreEqual(BattleHints.Hint.Life, BattleHints.Choose(true, 0.2f, false, false));
        Assert.AreEqual(BattleHints.Hint.Daze, BattleHints.Choose(true, 1f, false, false));
        Assert.AreEqual(BattleHints.Hint.Attacks, BattleHints.Choose(true, 1f, false, true));
    }

    [UnityTest]
    public IEnumerator OnlyAPhotoDuringTheMagicDazesHim()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Battle.unity");
        yield return new EnterPlayMode();
        PhoneCamera.Blocked = true;
        yield return null;
        yield return null;
        Press("TogglePrefab");
        yield return null;
        yield return null;

        // The key once opened an empty white sheet here.
        Press("HintButton");
        Image hint = Find<Image>("Hint Image");
        Assert.IsTrue(hint.gameObject.activeInHierarchy);
        StringAssert.Contains("24", hint.sprite.name, "without weapons: find them in the chest");
        Press("HintButtonIn");
        Assert.IsFalse(hint.gameObject.activeInHierarchy);

        BattleManager.Instance.EquipWeapon(null);
        yield return Wait(1.2f);

        // A photo alone, and a move alone, do nothing. The sword does nothing either.
        Press("CameraButton");
        yield return null;
        PressShutter();
        yield return null;
        Assert.IsFalse(Scholar.IsDazed, "a photo without magic must not daze him");
        Press("EffectButtonLeft");
        yield return Wait(SpecialMoves.SecondsForPhoto + 0.2f);
        Assert.IsFalse(Scholar.IsDazed, "a move without a photo must not daze him");
        Assert.IsNull(SpecialMoves.Instance.Current);
        Scholar.SendMessage("OnInteraction");
        Assert.AreEqual(60f, Enemy.currentHealth);

        // Only the used move rests, and that can be seen.
        Assert.IsFalse(Find<Button>("EffectButtonLeft").interactable);
        Assert.IsTrue(Find<Button>("EffectButtonMiddle").interactable, "the other moves do not rest");
        Assert.IsTrue(ClockOf("EffectButtonLeft").gameObject.activeSelf);
        Assert.That(ClockOf("EffectButtonLeft").PartLeft, Is.InRange(0.5f, 0.85f));
        Assert.IsFalse(ClockOf("EffectButtonMiddle").gameObject.activeSelf);

        // The move and the photo together.
        Press("EffectButtonMiddle");
        yield return Wait(0.5f);
        PressShutter();
        yield return null;
        Assert.IsTrue(Scholar.IsDazed);
        Assert.IsFalse(IsOpen("CameraPanel"), "the sword is needed now");
        yield return Wait(0.4f);
        Assert.IsTrue(Scholar.EnemycanBeAttacked);

        // Three strikes, not one more, and not all at the same moment.
        Scholar.SendMessage("OnInteraction");
        Scholar.SendMessage("OnInteraction");
        Assert.AreEqual(55f, Enemy.currentHealth);
        yield return Wait(0.6f);
        Scholar.SendMessage("OnInteraction");
        yield return Wait(0.6f);
        Scholar.SendMessage("OnInteraction");
        Assert.AreEqual(45f, Enemy.currentHealth);
        yield return Wait(0.6f);
        Assert.IsFalse(Scholar.IsDazed, "he wakes up after the last strike");
        Scholar.SendMessage("OnInteraction");
        Assert.AreEqual(45f, Enemy.currentHealth);

        // Now he is furious: first his spell, then the special moves work again.
        Assert.IsTrue(Scholar.IsFurious);
        yield return null;
        Assert.IsFalse(Find<Button>("EffectButtonRight").interactable, "no magic works on him before his revenge");
        yield return WaitForAttack();
        yield return Wait(2f);
        Assert.IsFalse(Scholar.IsFurious);
        Assert.Less(Player.currentHealth, 60f, "nobody has raised the shield");
        yield return null;
        Assert.IsTrue(Find<Button>("EffectButtonRight").interactable);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator ADazedScholarDoesNotFinishHisSpellAndAPerfectBlockHelps()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Battle.unity");
        yield return new EnterPlayMode();
        PhoneCamera.Blocked = true;
        yield return null;
        yield return null;
        Press("TogglePrefab");
        yield return null;
        yield return null;
        BattleManager.Instance.EquipShield(null);
        yield return WaitForAttack();

        // The photo breaks the spell.
        Press("CameraButton");
        yield return null;
        Press("EffectButtonRight");
        yield return Wait(0.3f);
        PressShutter();
        yield return Wait(2.5f);
        Assert.AreEqual(60f, Player.currentHealth, "a broken spell must not hurt");
        yield return WaitForAttack();

        // The shield in the last moment: no harm, and the rock rests three seconds less.
        SpecialMove rock = SpecialMoves.Instance.Moves[2];
        yield return Wait(1.6f);
        float before = rock.SecondsLeft(Time.time) + Time.time;
        Press("Shield");
        yield return Wait(0.5f);
        Assert.AreEqual(60f, Player.currentHealth, "the shield must stop the hit");
        Assert.AreEqual(before - SpecialMoves.SecondsForPerfectBlock, rock.SecondsLeft(Time.time) + Time.time, 0.05f);

        // It is heavy: it cannot be raised again at once.
        yield return Wait(0.8f);
        Assert.IsFalse(Find<Button>("Shield").interactable);
        yield return Wait(0.8f);
        Assert.IsTrue(Find<Button>("Shield").interactable);
        yield return new ExitPlayMode();
    }

    private static Scholar Scholar => Scholar.Instance;
    private static HeartHealth Enemy => Find<HeartHealth>("EnemyManagerBar");
    private static HeartHealth Player => Find<HeartHealth>("PlayerManagerBar");

    private static T Find<T>(string name) where T : Component =>
        Object.FindObjectsByType<T>(FindObjectsInactive.Include).First(c => c.name == name);

    private static CooldownClock ClockOf(string button) => Find<Button>(button).GetComponentInChildren<CooldownClock>(true);

    private static bool IsOpen(string name) => GameObject.Find(name) != null;

    private static void Press(string name)
    {
        Button button = Object.FindObjectsByType<Button>().First(b => b.name == name && b.isActiveAndEnabled);
        Assert.IsTrue(button.IsInteractable(), name + " is resting");
        button.onClick.Invoke();
    }

    // Both camera buttons have the same name. The one that takes the photo lies on the page of the camera.
    private static void PressShutter() =>
        GameObject.Find("CameraPanel").GetComponentsInChildren<Button>().First(b => b.name == "CameraButton").onClick.Invoke();

    private static IEnumerator Wait(float seconds)
    {
        float end = Time.time + seconds;
        while (Time.time < end) yield return null;
    }

    private static IEnumerator WaitForAttack()
    {
        float end = Time.time + 12f;
        while (!Scholar.IsAttacking && Time.time < end) yield return null;
        Assert.IsTrue(Scholar.IsAttacking, "he never attacks");
    }
}

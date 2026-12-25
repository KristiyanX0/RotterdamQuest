using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>What happens when the player turns the pages back, leaves something half done or comes again.</summary>
public class ReturnTests
{
    private static void Open(string scene) => EditorSceneManager.OpenScene("Assets/Scenes/" + scene + ".unity");

    // Entering play mode belongs in the test itself: what follows it in a nested routine is not run.
    private static IEnumerator Begin()
    {
        GameProgress.Reset();
        PhoneCamera.Blocked = true;
        yield return null;
        yield return null;
        if (GameDialog.IsOpen) Press("Start over");
        yield return null;
    }

    private static void Press(string button)
    {
        Button found = Object.FindObjectsByType<Button>().FirstOrDefault(b => b.name == button && b.isActiveAndEnabled);
        Assert.IsNotNull(found, "there is no button " + button);
        found.onClick.Invoke();
    }

    private static GameObject Step(int step) => Object.FindAnyObjectByType<SequenceManager>().GameObjectElement[step];

    [UnityTest]
    public IEnumerator YesAndNoBelongOnlyToTheLastPageBeforeTheBattle()
    {
        Open("IN_GAME_BEFORE_BATTLE");
        yield return new EnterPlayMode();
        yield return Begin();
        var pages = Object.FindAnyObjectByType<ImageSwitcherManager>();
        GameObject answers = Object.FindObjectsByType<Button>(FindObjectsInactive.Include).First(b => b.name == "YES").transform.parent.gameObject;
        Assert.IsFalse(answers.activeInHierarchy, "at the beginning");
        for (int round = 1; round <= 2; round++)
        {
            for (int i = 0; i < pages.images.Length; i++) { pages.rightButton.onClick.Invoke(); yield return null; }
            Assert.IsTrue(answers.activeInHierarchy, "on the last page, time " + round);
            pages.leftButton.onClick.Invoke();
            yield return null;
            Assert.IsFalse(answers.activeInHierarchy, "after going back, time " + round);
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator TheStoryLeavesNoArrowsOnTheChoiceOfTheRoute()
    {
        Open("IN_GAME_INTRO");
        yield return new EnterPlayMode();
        yield return Begin();
        var pages = Object.FindAnyObjectByType<ImageSwitcherManager>();
        Sprite firstPage = pages.images[0];
        pages.rightButton.onClick.Invoke();
        yield return new WaitForSecondsRealtime(1f);
        BackButton.GoBack();
        yield return new WaitForSecondsRealtime(1f);
        Assert.IsFalse(GameDialog.IsOpen, "the back button of the phone must turn the page back, not leave the game");
        Assert.AreEqual(firstPage, pages.GetComponent<UnityEngine.UI.Image>().sprite);
        BackButton.GoBack();
        yield return null;
        Assert.IsTrue(GameDialog.IsOpen, "before the first page there is nothing to go back to");
        GameDialog.Skip();
        yield return null;
        for (int i = 0; i < pages.images.Length; i++) { pages.rightButton.onClick.Invoke(); yield return null; }
        yield return null;
        Assert.IsFalse(pages.gameObject.activeInHierarchy);
        Assert.IsFalse(pages.leftButton.gameObject.activeInHierarchy, "the arrow back turns nothing");
        Assert.IsFalse(pages.rightButton.gameObject.activeInHierarchy, "the arrow forward turns nothing");
        yield return new ExitPlayMode();
    }

    // "Drag shield for protection!" : a finger that pulls lets go somewhere else, which is no click.
    [TestCase("Tutorial", "Button (4)")]
    [TestCase("AR/AR test", "Shield")]
    public void TheShieldCanBePulled(string scene, string button)
    {
        Open(scene);
        Button shield = Object.FindObjectsByType<Button>(FindObjectsInactive.Include).First(b => b.name == button);
        var pull = shield.GetComponent<UnityEngine.EventSystems.IBeginDragHandler>();
        Assert.IsNotNull(pull, "pulling the shield does nothing");
        Assert.IsNotNull(shield.GetComponent<UnityEngine.EventSystems.IDragHandler>(), "Unity reports the pull only with this");
        int pressed = 0;
        shield.onClick.AddListener(() => pressed++);
        var finger = new UnityEngine.EventSystems.PointerEventData(null) { eligibleForClick = true };
        pull.OnBeginDrag(finger);
        Assert.AreEqual(1, pressed);
        Assert.IsFalse(finger.eligibleForClick, "it would be pressed twice");
    }

    [Test]
    public void NothingCoversTheLettersOfAHint()
    {
        Open("IN_GAME_SCENE");
        Image key = Object.FindObjectsByType<Image>(FindObjectsInactive.Include).First(i => i.name == "HintButtonIn");
        Assert.AreEqual(0f, key.color.a, "the key is drawn on the hint itself, the button would hide the words behind it");
        Assert.IsTrue(key.raycastTarget);
    }

    // All in one visit, because every start of the game takes half a minute.
    [UnityTest]
    public IEnumerator NothingOnTheMapIsLeftHalfDone()
    {
        Open("IN_GAME_SCENE");
        yield return new EnterPlayMode();
        yield return Begin();
        var sequence = Object.FindAnyObjectByType<SequenceManager>();

        foreach ((int step, bool back) in new[] { (1, true), (4, true), (5, true), (11, false), (12, true), (22, false), (23, true), (33, false), (34, true) })
        {
            sequence.GoToIndex(step);
            Assert.AreEqual(back, sequence.backButton.gameObject.activeSelf, "arrow back on step " + step);
        }

        // Other scripts may show the arrow again a frame later.
        var wrong = new System.Collections.Generic.List<int>();
        for (int step = 0; step < sequence.GameObjectElement.Count - 1; step++)
        {
            sequence.GoToIndex(step);
            yield return null;
            yield return null;
            if (sequence.backButton.gameObject.activeInHierarchy && !QuestRoute.MayGoBack(step)) wrong.Add(step);
        }
        Assert.IsEmpty(wrong, "arrow back into finished quests on steps " + string.Join(", ", wrong));

        foreach (int step in new[] { 10, 21, 32 })
        {
            sequence.GoToIndex(step);
            yield return null;
            Press("LeaveSideQuest");
            Assert.IsTrue(GameDialog.IsOpen, "the player must be asked first");
            BackButton.GoBack();
            yield return null;
            Assert.IsFalse(GameDialog.IsOpen, "the back button of the phone closes the question");
            Press("LeaveSideQuest");
            Press("Stay");
            yield return null;
            Assert.AreEqual(step, sequence.getIndex());

            // The back button of the phone first closes the chosen quest, then asks the same.
            var sideQuest = Object.FindAnyObjectByType<SideQuestQuestion>();
            sideQuest.ShowSelectedQuest(0);
            yield return null;
            BackButton.GoBack();
            yield return null;
            Assert.IsTrue(sideQuest.sideQuestQuestions.activeSelf);
            Assert.IsFalse(GameDialog.IsOpen);
            BackButton.GoBack();
            yield return null;
            Press("Leave");
            yield return null;
            Assert.AreEqual(step + 1, sequence.getIndex(), "the adventure goes on");
            Assert.IsEmpty(GameProgress.Markers, "without the reward");
        }

        // The first hint of a list is about the list, the others belong to its quests.
        var hint = Object.FindAnyObjectByType<HintSequence>();
        foreach ((int step, string[] expected) in new[]
        {
            (10, new[] { "6.2", "6.3" }), // modern art, the traffic light
            (21, new[] { "13.2", "13.3", "13.4", "13.5" }), // the spell, the friends, the favour, the song
            (32, new[] { "20.2", "20.3", "20.2", "20.4", "20.5" }), // leapfrog, the ships, the Titanic, the ballad, the lava
        })
        {
            sequence.GoToIndex(step);
            yield return null;
            yield return null;
            StringAssert.Contains(".1_Hint", hint.target.sprite.name, "on the list of step " + step);
            var sideQuest = Object.FindAnyObjectByType<SideQuestQuestion>();
            for (int quest = 0; quest < expected.Length; quest++)
            {
                sideQuest.ShowSelectedQuest(quest);
                yield return null;
                yield return null;
                StringAssert.StartsWith(expected[quest] + "_Hint", hint.target.sprite.name, $"step {step}, quest {quest}");
            }
            sideQuest.BackToSideQuestQuestion();
            yield return null;
        }

        foreach (int step in new[] { 6, 17, 28 })
        {
            sequence.GoToIndex(step);
            yield return null;
            Transform panel = sequence.GameObjectElement[step].transform;
            GameObject question = panel.Find("AnotherOne").gameObject;
            Object.FindAnyObjectByType<CameraPanelManager>().CaptureImage();
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.IsTrue(question.activeInHierarchy, "no question after the photo");
            sequence.GoToIndex(step - 1);
            yield return null;
            sequence.GoToIndex(step);
            yield return null;
            Assert.IsFalse(question.activeInHierarchy, "the old question is still there");
            Assert.IsTrue(panel.Find("buttons").gameObject.activeInHierarchy, "there is nothing to take a photo with");

            // After a photo the back button of the phone brings the camera back, and does not offer to leave the game.
            Object.FindAnyObjectByType<CameraPanelManager>().CaptureImage();
            yield return new WaitForSecondsRealtime(1.3f);
            BackButton.GoBack();
            yield return null;
            Assert.IsFalse(GameDialog.IsOpen);
            Assert.IsFalse(question.activeInHierarchy);
            Assert.AreEqual(step, sequence.getIndex());
            BackButton.GoBack();
            yield return null;
            Assert.AreEqual(step - 1, sequence.getIndex(), "the back button of the phone leaves the camera");
        }

        // While the game closes the setting of the screen must not be touched: Android would answer to a Unity that is gone.
        Assert.AreEqual(SleepTimeout.NeverSleep, Screen.sleepTimeout, "the map keeps the screen on");
        ScreenAwake.OnQuitting();
        Object.FindAnyObjectByType<DynamicMapController>().enabled = false;
        Assert.AreEqual(SleepTimeout.NeverSleep, Screen.sleepTimeout, "this crashes the game while it closes");

        sequence.GoToIndex(28);
        yield return null;
        Transform filter = sequence.GameObjectElement[28].transform.Find("Filter");
        var sword = filter.Find("Sword") as RectTransform;
        Assert.IsNotNull(sword, "the sword is drawn together with the stone");
        Press("EffectButton");
        yield return null;
        Assert.IsTrue(sword.gameObject.activeInHierarchy, "the button shows the sword");
        var stone = (RectTransform)filter.Find("Stone");
        Vector2 stoneBefore = stone.anchoredPosition;
        float swordBefore = sword.anchoredPosition.y;
        yield return new WaitForSecondsRealtime(2f);
        Assert.AreEqual(stoneBefore, stone.anchoredPosition, "the stone must stay on the ground");
        Assert.Greater(sword.anchoredPosition.y, swordBefore + 300f);
        yield return new ExitPlayMode();
    }
}

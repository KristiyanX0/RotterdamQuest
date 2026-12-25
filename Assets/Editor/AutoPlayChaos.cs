using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = System.Random;

/// <summary>
/// A player who does not follow the way: touches anything within reach, goes back, leaves quests half done and
/// comes again. After every touch it checks what must always be true. The same seed plays the same game.
/// Unity.exe -executeMethod AutoPlay.PlayChaos
/// </summary>
public static partial class AutoPlay
{
    private const int TouchesPerVisit = 260;

    // Where each visit begins: from the title, on a step of the map, or before the battle.
    private static readonly int[] StartSteps = { -1, 0, 4, 9, 15, 20, 26, 31, 35 };

    // They open the browser or the settings of the computer, or end the game.
    private static readonly string[] Outside = { "OpenMaps", "ExitApplication" };
    private static readonly string[] OutsideNames = { "Show me the way", "Open settings", "Google Privacy Policy" };
    private static readonly string[] Onwards = { ">", "'>'", "Fulfil", "FulFil", "Claim", "YES", "NO", "1", "Locate", "TogglePrefab", "Try again", "Continue", "Button" };
    private static readonly string[] Aside = { "<", "FailButton", "SettingsButton", "LeaveSideQuest", "Rest for now", "Start over", "Restart" };

    private static readonly List<string> Did = new List<string>();

    [MenuItem("Tools/Rotterdam Quest/Play Without Following the Way")]
    public static void PlayChaos()
    {
        SessionState.SetBool(Key + ".Chaos", true);
        Start("Assets/Scenes/WelcomeScreen.unity", false);
    }

    private static IEnumerator Chaos()
    {
        var steps = new HashSet<int>();
        var scenes = new HashSet<string>();
        for (int seed = 1; seed <= StartSteps.Length; seed++)
        {
            var random = new Random(seed);
            GameProgress.Reset();
            Did.Clear();
            waitsFor = null;
            int start = StartSteps[seed - 1];
            GameProgress.SetStep(Mathf.Max(start, 0));
            GameProgress.SetItems(new[] { (8, "potion"), (19, "shield"), (30, "sword") }.Where(item => start > item.Item1).Select(item => item.Item2));
            SceneManager.LoadScene(start < 0 ? "WelcomeScreen" : start == 35 ? "IN_GAME_BEFORE_BATTLE" : "IN_GAME_SCENE");
            yield return 1f;
            if (GameDialog.IsOpen) yield return Press("Continue");
            int withoutButtons = 0;
            for (int touch = 0; touch < TouchesPerVisit; touch++)
            {
                int problems = Problems.Count;
                SequenceManager before = MapQuest();
                int stepBefore = before != null ? before.getIndex() : -1;
                bool startsOver = ChaosTouch(random, ref withoutButtons);
                yield return 0.12f;
                if (SceneFade.IsVisible) yield return 0.5f;

                scenes.Add(SceneManager.GetActiveScene().name);
                SequenceManager after = MapQuest();
                if (after != null) steps.Add(after.getIndex());
                if (after != null && after == before && !startsOver) CheckTheWayBack(stepBefore, after.getIndex());
                CheckTheScreen();
                if (Problems.Count == problems) continue;
                for (int i = problems; i < Problems.Count; i++) Problems[i] += $" (visit {seed}: {string.Join(" > ", Did.Skip(Did.Count - 6))})";
                yield return Picture("chaos");
            }
            Debug.Log($"AUTOPLAY visit {seed} from step {start}: " + string.Join(", ",
                Did.GroupBy(what => what).OrderByDescending(group => group.Count()).Select(group => group.Key + " " + group.Count())));
        }
        Debug.Log($"AUTOPLAY chaos: {steps.Count} of 36 steps, scenes: {string.Join(", ", scenes)}");
        GameProgress.Reset();
    }

    private static SequenceManager MapQuest() =>
        SceneManager.GetActiveScene().name == "IN_GAME_SCENE" ? Object.FindAnyObjectByType<SequenceManager>() : null;

    /// <summary>One thing a player may do. True when the adventure is started from the beginning.</summary>
    private static bool ChaosTouch(Random random, ref int withoutButtons)
    {
        int choice = random.Next(100);
        if (choice < 12 && !DialogSays("Leave the adventure?"))
        {
            Did.Add("back of the phone");
            BackButton.GoBack();
            return false;
        }
        SequenceManager quest = MapQuest();
        if (choice < 25 && quest != null)
        {
            PlayerLocation.Simulated = QuestRoute.EndOf(quest.getIndex()) ?? new Vector2(4.4733f + random.Next(100) * 0.0001f, 51.9171f - random.Next(60) * 0.0001f);
            var map = Object.FindAnyObjectByType<DynamicMapController>();
            if (map != null) map.SetZoom(0.5f + random.Next(16) * 0.1f);
            Did.Add("walks");
            return false;
        }
        if (choice < 60 && Object.FindAnyObjectByType<PlatformInputHandler>() is PlatformInputHandler enemy && enemy != null)
        {
            enemy.SendMessage("OnInteraction");
            Did.Add("strikes");
            return false;
        }

        List<Button> open = Buttons().Where(b => b.IsInteractable() && b.GetComponentInParent<DeveloperOnly>() == null && CanTouch(b)).ToList();
        withoutButtons = open.Count == 0 ? withoutButtons + 1 : 0;
        if (withoutButtons == 12) Problem("nothing can be touched any more");
        open.RemoveAll(b => OutsideNames.Contains(b.name) || Outside.Any(method => Calls(b, method)) || b.GetComponent<ExitGame>() != null
            || (b.name == "Leave" && DialogSays("Leave the adventure?")) || b.GetComponentInParent<SideQuestsMenu>() != null && b.name != "SideQuests");
        if (GameObject.Find("SideQuestsList") != null) open.RemoveAll(b => b.name != "Back"); // the places open the browser
        if (open.Count == 0) return false;

        int Weight(Button b) => Onwards.Contains(b.name) ? 8 : Aside.Contains(b.name) ? 2 : 3;
        int at = random.Next(open.Sum(Weight));
        Button chosen = open.First(b => (at -= Weight(b)) < 0);
        Did.Add(chosen.name);
        foreach (GameObject wanted in GlobalInteractionManager.Waiting.ToList())
            if (wanted.transform.IsChildOf(chosen.transform)) GlobalInteractionManager.Touch(wanted);
        ExecuteClick(chosen);
        return chosen.name == "Start over";
    }

    private static bool DialogSays(string title) =>
        Object.FindAnyObjectByType<GameDialog>() is GameDialog dialog && dialog != null
        && dialog.GetComponentsInChildren<TMP_Text>().Any(text => text.text == title);

    private static void CheckTheWayBack(int from, int to)
    {
        if (to >= from) return;
        bool leftTheCamera = QuestRoute.EndOf(from) == null && to == from - 1 && Object.FindAnyObjectByType<SequenceManager>()
            .GameObjectElement[from].GetComponent<CameraPanelManager>() != null;
        if (!leftTheCamera && !QuestRoute.MayGoBack(from)) Problem($"went back from step {from} to {to}");
    }

    private static void CheckTheScreen()
    {
        if (MapQuest() is SequenceManager quest && quest != null && quest.backButton.gameObject.activeInHierarchy && !QuestRoute.MayGoBack(quest.getIndex()))
            Problem($"the arrow back leads into a finished quest on step {quest.getIndex()}");
        if (GameProgress.Items.Distinct().Count() != GameProgress.Items.Count) Problem("a reward was given twice");

        foreach (CameraPanelManager camera in Object.FindObjectsByType<CameraPanelManager>())
        {
            Transform question = camera.transform.Find("AnotherOne"), buttons = camera.transform.Find("buttons");
            if (question != null && buttons != null && question.gameObject.activeSelf && buttons.gameObject.activeSelf)
                Problem("the question about the photo is over the camera");
        }

        foreach (SideQuestQuestion side in Object.FindObjectsByType<SideQuestQuestion>())
            if (new[] { side.sideQuestQuestions, side.SelectedSideQuest, side.wellDonePanel, side.rewardPanel }.Count(page => page.activeSelf) != 1)
                Problem("a side quest shows two pages or none");

        foreach (ImageSwitcherManager pages in Object.FindObjectsByType<ImageSwitcherManager>())
        {
            bool last = pages.GetComponent<Image>().sprite == pages.images.Last();
            if (SceneManager.GetActiveScene().name == "IN_GAME_BEFORE_BATTLE" && FindButton("YES") != null != last)
                Problem(last ? "the last page has no answers" : "the answers are on the wrong page");
        }

        // The hand of the tutorial must not point at something that is not there.
        GameObject hidden = MapQuest() != null && !GameDialog.IsOpen ? GlobalInteractionManager.Waiting.FirstOrDefault(wanted => !wanted.activeInHierarchy) : null;
        if (hidden != null) HandWaits(hidden.name);
        else waitsFor = null;
    }

    private static string waitsFor;
    private static double waitsSince;

    // It may be hidden for a moment behind an open page.
    private static void HandWaits(string what)
    {
        if (waitsFor != what) { waitsFor = what; waitsSince = EditorApplication.timeSinceStartup; return; }
        if (EditorApplication.timeSinceStartup - waitsSince < 20) return;
        Problem($"the hand waits for '{what}', which cannot be touched");
        waitsSince = double.MaxValue;
    }

    private static void ExecuteClick(Button button) => UnityEngine.EventSystems.ExecuteEvents.Execute(button.gameObject,
        new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current), UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Plays the whole game by itself in the Game view, without the mouse and without sound, and saves a
/// picture of every screen to Builds/AutoPlay. A button counts as pressed only if a finger could reach it.
/// Unity.exe -executeMethod AutoPlay.Play
/// </summary>
[InitializeOnLoad]
public static partial class AutoPlay
{
    private const string Key = "RotterdamQuest.AutoPlay";
    private const string Folder = "Builds/AutoPlay";

    private static readonly Stack<IEnumerator> Running = new Stack<IEnumerator>();
    private static readonly List<string> Problems = new List<string>();
    private static double _resumeAt;
    private static int _picture;

    static AutoPlay()
    {
        EditorApplication.playModeStateChanged += change =>
        {
            if (change != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Key, false)) return;
            SessionState.SetBool(Key, false);
            Begin();
        };
    }

    [MenuItem("Tools/Rotterdam Quest/Play the Game Automatically")]
    public static void Play() => Start("Assets/Scenes/StartScreen.unity", false);

    [MenuItem("Tools/Rotterdam Quest/Play Only the Battle Automatically")]
    public static void PlayBattle() => Start("Assets/Scenes/Battle.unity", true);

    /// <summary>Opens every page that the whole game does not visit, then looks at all pages on other screens.</summary>
    [MenuItem("Tools/Rotterdam Quest/Look at All Screen Sizes")]
    public static void PlayScreens()
    {
        SessionState.SetBool(Key + ".Screens", true);
        Start("Assets/Scenes/StartScreen.unity", false);
    }

    private static void Start(string scene, bool onlyBattle)
    {
        QuietTesting.Open();
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scene);
        SessionState.SetBool(Key + ".Battle", onlyBattle);
        if (onlyBattle) GameProgress.SetItems(new[] { "potion", "shield", "sword" });
        if (Directory.Exists(Folder)) Directory.Delete(Folder, true);
        Directory.CreateDirectory(Folder);
        SessionState.SetBool(Key, true);
        EditorApplication.EnterPlaymode();
    }

    private static void Begin()
    {
        Application.runInBackground = true;
        PrivacyNotice.Seen = true;
        PhoneCamera.Blocked = true; // do not switch on the webcam of the computer
        bool onlyBattle = SessionState.GetBool(Key + ".Battle", false);
        if (!onlyBattle) GameProgress.Reset();
        Problems.Clear();
        Running.Clear();
        _picture = 0;
        Application.logMessageReceived += OnLog;
        bool screens = SessionState.GetBool(Key + ".Screens", false);
        SessionState.SetBool(Key + ".Screens", false);
        bool chaos = SessionState.GetBool(Key + ".Chaos", false);
        SessionState.SetBool(Key + ".Chaos", false);
        Running.Push(chaos ? Chaos() : screens ? Screens() : onlyBattle ? OnlyBattle() : WholeGame());
        EditorApplication.update += Step;
    }

    private static void OnLog(string message, string stack, LogType type)
    {
        // A missing animation is only a warning for Unity, but the player sees an empty page.
        bool lostAnimation = message.Contains("State could not be found") || message.Contains("Invalid Layer Index");
        if (lostAnimation || type == LogType.Error || type == LogType.Exception || type == LogType.Assert) Problem("console: " + message.Split('\n')[0]);
    }

    private static void Step()
    {
        if (!EditorApplication.isPlaying) { End(); return; }
        if (EditorApplication.timeSinceStartup < _resumeAt || SceneFade.IsVisible) return;
        try
        {
            if (Running.Count == 0) { End(); EditorApplication.ExitPlaymode(); return; }
            IEnumerator top = Running.Peek();
            if (!top.MoveNext()) Running.Pop();
            else if (top.Current is IEnumerator inner) Running.Push(inner);
            else if (top.Current is float seconds) _resumeAt = EditorApplication.timeSinceStartup + seconds;
        }
        catch (Exception e)
        {
            Problem("stopped: " + e.Message);
            Running.Clear();
        }
    }

    private static void End()
    {
        EditorApplication.update -= Step;
        Application.logMessageReceived -= OnLog;
        File.WriteAllLines(Folder + "/report.txt", Problems.Count == 0 ? new[] { "No problems" } : Problems.Distinct().ToArray());
        Debug.Log($"AUTOPLAY finished: {_picture} pictures, {Problems.Distinct().Count()} problems");
    }

    private static void Problem(string text) => Problems.Add($"[{SceneManager.GetActiveScene().name}, picture {_picture}] {text}");

    private static IEnumerator WholeGame()
    {
        yield return 1f;
        yield return Picture("welcome");
        yield return Press("SettingsButton");
        yield return Picture("settings");
        yield return Press("SettingsButton");
        yield return Press("Button"); // START
        yield return WaitFor("Intro");

        for (int page = 0; page < 25 && SceneManager.GetActiveScene().name == "Intro"; page++)
        {
            yield return Picture("intro");
            string next = Reachable("RightButton", ">", "'>'", "rightButton", "Right");
            Button forward = next != null ? FindButton(next) : Object.FindAnyObjectByType<ImageSwitcherManager>()?.rightButton;
            if (forward != null && forward.isActiveAndEnabled) yield return Press(forward);
            else
            {
                Button map = Buttons().FirstOrDefault(b => Calls(b, "LoadScene"));
                if (map == null) { Problem("no way out of the intro"); SceneManager.LoadScene("Adventure"); }
                else yield return Press(map);
                yield return 1f;
            }
        }
        yield return WaitFor("Adventure");
        yield return Quest();
        yield return WaitFor("BeforeBattle");
        yield return BeforeBattle();
        yield return WaitFor("Battle");
        yield return Battle();
        yield return WaitFor("Epilogue");
        for (int page = 0; page < 15 && SceneManager.GetActiveScene().name == "Epilogue"; page++)
        {
            yield return Picture("epilogue");
            yield return NextImageOrScene();
        }
        yield return WaitFor("StartScreen");
        yield return Picture("back at the start");
    }

    private static readonly (string name, uint width, uint height)[] Sizes =
    {
        ("old phone", 1080, 1920), ("long phone", 1080, 2520), ("tablet", 1600, 2560), ("open foldable", 1812, 2176),
    };

    private static IEnumerator Screens()
    {
        PrivacyNotice.Seen = false;
        SceneManager.LoadScene("StartScreen");
        yield return 1f;
        yield return Picture("first start");
        GameDialog.Close();
        PrivacyNotice.Seen = true;
        yield return Details();
        foreach (int id in Enumerable.Range(1, 10)) GameProgress.AddMarker(id);
        yield return SidePages("phone");
        yield return Tutorial();
        foreach (var size in Sizes)
        {
            PlayModeWindow.SetCustomRenderingResolution(size.width, size.height, size.name);
            yield return 0.6f;
            yield return SidePages(size.name);
            yield return AllSteps(size.name);
            yield return BattleScreen(size.name);
        }
        PlayModeWindow.SetCustomRenderingResolution(1080, 2400, "phone");
        GameProgress.Reset();
    }

    private static IEnumerator SidePages(string size)
    {
        SceneManager.LoadScene("StartScreen");
        yield return 0.8f;
        yield return Picture(size + " welcome");
        foreach (Button button in Buttons()) if (!CanTouch(button)) Problem($"{size}: '{button.name}' cannot be touched");
        yield return Press("SettingsButton");
        yield return Picture(size + " settings");
        yield return Press("SideQuests");
        yield return Picture(size + " side quests");
        yield return Press("Back");
        yield return Press("HowToPlay");
        yield return Picture(size + " how to play");
        BackButton.GoBack();
        yield return 0.2f;
        yield return Press("SettingsButton");
        yield return Press("Credits");
        yield return Picture(size + " credits");
        BackButton.GoBack();
        yield return 0.2f;
        BackButton.GoBack();
        yield return Picture(size + " leave");
        BackButton.GoBack();
    }

    private static IEnumerator Tutorial()
    {
        SceneManager.LoadScene("Tutorial");
        yield return 0.8f;
        for (int page = 0; page < 16 && SceneManager.GetActiveScene().name == "Tutorial"; page++)
        {
            yield return Picture("tutorial");
            var sequence = Object.FindAnyObjectByType<SequenceManager>();
            Button leave = Buttons().FirstOrDefault(b => Calls(b, "LoadScene"));
            if (leave != null) { yield return Press(leave); yield return 0.8f; }
            else
            {
                Button next = Buttons().FirstOrDefault(b => b.transform.IsChildOf(sequence.GameObjectElement[sequence.getIndex()].transform));
                if (next == null) { Problem("no way on in the tutorial"); sequence.GoForward(); }
                else yield return Press(next);
            }
        }
        yield return Picture("after the tutorial");
    }

    /// <summary>What only shows after a touch: the sign of a diamond, leaving a side quest, the sword in the stone.</summary>
    private static IEnumerator Details()
    {
        GameProgress.Reset();
        SceneManager.LoadScene("Adventure");
        yield return 0.8f;
        var sequence = Object.FindAnyObjectByType<SequenceManager>();
        var map = Object.FindAnyObjectByType<DynamicMapController>();
        sequence.GoToIndex(12);
        MapMarkerSpawner.instance.SpawnMarker(3);
        MarkerImage diamond = Object.FindObjectsByType<MarkerImage>()[0];
        foreach (float zoom in new[] { map.minZoom, 1.25f, map.maxZoom })
        {
            map.SetZoom(zoom);
            yield return 0.3f;
            diamond.Open();
            yield return Picture("diamond sign zoom " + zoom * 100);
            diamond.Close();
            yield return Picture("diamond zoom " + zoom * 100);
        }
        map.SetZoom(1f);

        sequence.GoToIndex(21);
        yield return 0.5f;
        yield return Picture("side quests with a way out");
        yield return Press("LeaveSideQuest");
        yield return Picture("leave the side quest");
        GameDialog.Close();

        sequence.GoToIndex(28);
        yield return 0.4f;
        yield return Press("EffectButton");
        for (int moment = 0; moment < 5; moment++) yield return Picture("sword from stone");
        GameProgress.Reset();
    }

    private static readonly HashSet<string> Seen = new HashSet<string>();

    private static IEnumerator AllSteps(string size)
    {
        GameProgress.Finish();
        SceneManager.LoadScene("Adventure");
        yield return 0.8f;
        Seen.Clear();
        var sequence = Object.FindAnyObjectByType<SequenceManager>();
        for (int step = 0; step < sequence.GameObjectElement.Count - 1; step++)
        {
            foreach (GameObject wanted in GlobalInteractionManager.Waiting.ToList()) GlobalInteractionManager.Touch(wanted);
            yield return 0.12f;
            // A new page can be touched only after it is drawn. On a busy computer that takes a moment.
            for (int wait = 0; wait < 10 && OutsideScreen().Any(); wait++) yield return 0.15f;
            foreach (Button button in OutsideScreen()) Problem($"{size}: step {step}: '{button.name}' is outside the screen");
            // One picture of every kind of page.
            if (Seen.Add(sequence.GameObjectElement[step].name.Split(' ')[0])) yield return Picture($"{size} step {step}");
            sequence.GoForward();
        }
    }

    private static List<Button> OutsideScreen() =>
        Buttons().Where(b => b.GetComponentInParent<DeveloperOnly>() == null && !TopObject(b, out _)).ToList();

    private static IEnumerator BattleScreen(string size)
    {
        GameProgress.SetItems(new[] { "potion", "shield", "sword" });
        SceneManager.LoadScene("Battle");
        yield return 0.8f;
        yield return Press("TogglePrefab");
        yield return Press("InventoryButton");
        foreach (InventoryItem item in Object.FindObjectsByType<InventoryItem>()) item.Use();
        yield return 0.5f;
        yield return Picture(size + " battle");
        yield return Press("InventoryButtonInside");
        yield return Press("CameraButton");
        yield return Picture(size + " spells");
        Object.FindObjectsByType<HeartHealth>().First(h => h.name == "PlayerManagerBar").TakeDamage(1000);
        yield return 1.6f;
        yield return Picture(size + " defeat");
        GameDialog.Close();
    }

    private static IEnumerator OnlyBattle()
    {
        yield return 1f;
        yield return Battle();
        yield return WaitFor("Epilogue");
        yield return Picture("epilogue");
    }

    private static IEnumerator Quest()
    {
        yield return 1f;
        foreach (DeveloperOnly test in Object.FindObjectsByType<DeveloperOnly>()) test.gameObject.SetActive(false); // as players see it
        var sequence = Object.FindAnyObjectByType<SequenceManager>();
        int guard = 0;
        while (sequence != null && guard++ < 160)
        {
            int step = sequence.getIndex();
            GameObject panel = sequence.GameObjectElement[step];
            // Walk to where the documents say this step ends.
            if (QuestRoute.EndOf(step) is Vector2 place) PlayerLocation.Simulated = place;
            yield return 0.4f;
            if (sequence == null) yield break;
            yield return Picture($"step {step} {panel.name}");

            if (panel.GetComponent<CameraPanelManager>() is CameraPanelManager camera)
            {
                camera.onCaptureImage.Invoke(); // as if a photo was taken
                yield return 1.2f;
                for (int wait = 0; wait < 20 && Reachable("NO") == null; wait++) yield return 0.15f; // until the question is there
                yield return Picture($"step {step} after photo");
            }

            // Do what the hand of the tutorial asks for.
            foreach (GameObject wanted in GlobalInteractionManager.Waiting.ToList())
            {
                Button asked = wanted.GetComponent<Button>();
                if (asked != null && asked.isActiveAndEnabled)
                {
                    yield return Press(asked);
                    yield return Picture($"step {step} tutorial {wanted.name}");
                    yield return Press(Buttons().FirstOrDefault(b => b != asked && CanTouch(b)
                        && (b.name == "BackButton" || b.name.StartsWith(asked.name))) ?? asked); // close it again
                }
                GlobalInteractionManager.Touch(wanted);
                yield return 0.5f;
            }

            string before = State(sequence);
            foreach (string name in new[] { "Locate", "Claim", "FulFil", "Fulfil", "NO", "YES", "1", ">", "'>'" })
            {
                Button button = Buttons().FirstOrDefault(b => b.name == name && b.GetComponentInParent<DeveloperOnly>() == null
                    && (name == ">" || name == "'>'" || b.transform.IsChildOf(panel.transform))
                    && (name != "NO" || panel.GetComponent<CameraPanelManager>() != null)); // no more photos
                if (button == null || !CanTouch(button)) continue;
                yield return Press(button);
                break;
            }
            yield return 0.3f;
            if (sequence == null) yield break;
            if (State(sequence) != before) continue;
            Problem($"step {step} {panel.name}: no reachable button moves the game on; visible: "
                + string.Join(", ", Buttons().Where(CanTouch).Select(b => b.name)));
            sequence.GoForward();
        }
    }

    private static string State(SequenceManager sequence) =>
        sequence.getIndex() + ":" + string.Join(",", Buttons().Select(b => b.GetEntityId().ToString()));

    private static IEnumerator BeforeBattle()
    {
        for (int page = 0; page < 12 && SceneManager.GetActiveScene().name == "BeforeBattle"; page++)
        {
            yield return Picture("before battle");
            Button skip = Buttons().FirstOrDefault(b => Calls(b, "LoadScene", "Battle"));
            if (skip != null && CanTouch(skip)) yield return Press(skip);
            else yield return NextImageOrScene();
            yield return 0.5f;
        }
    }

    private static IEnumerator Battle()
    {
        yield return 1.5f;
        yield return Picture("battle placement");
        yield return Press("TogglePrefab");
        yield return 2f;
        yield return Picture("battle started");
        yield return Press("HintButton");
        yield return Picture("battle hint");
        yield return Press("HintButtonIn");
        yield return Press("InventoryButton");
        yield return Picture("battle inventory");
        var items = Object.FindObjectsByType<InventoryItem>();
        if (items.Length == 0) Problem("the inventory is empty in the battle");
        foreach (string wanted in new[] { "sword", "shield" })
        {
            InventoryItem item = items.FirstOrDefault(i => i.item != null && i.item.itemName == wanted);
            if (item == null) Problem("no " + wanted + " in the battle");
            else item.Use();
        }
        yield return 0.6f;
        yield return Picture("battle equipped");

        yield return Press("InventoryButtonInside"); // close the bag
        var enemy = Object.FindAnyObjectByType<Scholar>();
        var animator = enemy.GetComponent<Animator>();
        var health = Object.FindObjectsByType<HeartHealth>().First(h => h.name == "EnemyManagerBar");
        var own = Object.FindObjectsByType<HeartHealth>().First(h => h.name == "PlayerManagerBar");
        double started = EditorApplication.timeSinceStartup, end = started + 150;
        bool pictured = false;
        int blocks = 0, dazes = 0;
        bool photographed = false;
        while (enemy != null && health != null && health.currentHealth > 0 && EditorApplication.timeSinceStartup < end)
        {
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            float moment = state.normalizedTime % 1f;
            Button shield = FindButton("Shield");
            if (state.IsName("atack") && moment > 0.35f && moment < 0.5f && shield != null && shield.interactable && shield.GetComponent<WeaponMotion>().isHidden)
            {
                yield return Press(shield);
                blocks++;
                if (blocks == 1) yield return Picture("battle shield up");
            }
            else if (enemy.EnemycanBeAttacked)
            {
                if (!pictured) { pictured = true; yield return Picture("battle enemy dazed"); }
                if (enemy != null) enemy.SendMessage("OnInteraction");
                yield return 0.6f;
            }
            else if (SpecialMoves.Instance.Current != null)
            {
                if (blocks < 2 && !photographed) { photographed = true; yield return Picture("battle magic"); }
                Button shutter = Buttons().FirstOrDefault(b => b.name == "CameraButton");
                if (shutter != null) yield return Press(shutter);
            }
            else if (!enemy.IsDazed && !enemy.IsAttacking)
            {
                Button magic = Buttons().FirstOrDefault(b => b.name.StartsWith("EffectButton") && b.interactable);
                if (magic != null) yield return Press(magic);
                else if (SpecialMoves.Instance.Moves.Any(m => m.IsReady(Time.time)) && !Buttons().Any(b => b.name.StartsWith("EffectButton")))
                {
                    yield return Press("CameraButton"); // the special moves are behind it
                    if (dazes++ < 3) yield return Picture("battle special moves");
                }
            }
            yield return 0.05f;
        }
        Debug.Log($"AUTOPLAY battle: {EditorApplication.timeSinceStartup - started:F0} s, {blocks} blocks, player health {(own != null ? own.currentHealth : 0)}");
        if (enemy == null) Problem("the robot lost the battle");
        if (health != null && health.currentHealth > 0) Problem("the enemy could not be defeated in 150 seconds");
        yield return Picture("battle won");
    }

    private static IEnumerator NextImageOrScene()
    {
        var images = Object.FindAnyObjectByType<ImageSwitcherManager>();
        if (images != null && images.rightButton != null && images.rightButton.isActiveAndEnabled) { yield return Press(images.rightButton); yield break; }
        Button leave = Buttons().FirstOrDefault(b => Calls(b, "LoadScene"));
        if (leave != null) yield return Press(leave);
        else { Problem("no button leads on"); yield return 1f; }
        yield return 1f;
    }

    private static IEnumerable<Button> Buttons() =>
        Object.FindObjectsByType<Button>().Where(b => b.isActiveAndEnabled);

    private static Button FindButton(string name) => Buttons().FirstOrDefault(b => b.name == name);

    private static string Reachable(params string[] names) => names.FirstOrDefault(n => FindButton(n) is Button b && CanTouch(b));

    private static bool Calls(Button button, string method, string argument = null)
    {
        SerializedProperty calls = new SerializedObject(button).FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
        for (int i = 0; i < calls.arraySize; i++)
        {
            SerializedProperty call = calls.GetArrayElementAtIndex(i);
            if (call.FindPropertyRelative("m_MethodName").stringValue == method && (argument == null
                || call.FindPropertyRelative("m_Arguments.m_StringArgument").stringValue == argument)) return true;
        }
        return false;
    }

    /// <summary>True when nothing covers the middle of the button and it is on the screen.</summary>
    private static bool CanTouch(Button button) => TopObject(button, out GameObject top) && top.transform.IsChildOf(button.transform);

    private static bool TopObject(Button button, out GameObject top)
    {
        top = null;
        if (EventSystem.current == null) return false;
        var rect = (RectTransform)button.transform;
        Canvas canvas = button.GetComponentInParent<Canvas>().rootCanvas;
        Vector2 point = RectTransformUtility.WorldToScreenPoint(
            canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, rect.TransformPoint(rect.rect.center));
        // The shield waits half outside the screen: aim at the part a finger can reach.
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        Vector2 min = corners.Aggregate((x, y) => Vector3.Min(x, y)), max = corners.Aggregate((x, y) => Vector3.Max(x, y));
        if (canvas.renderMode == RenderMode.ScreenSpaceOverlay && max.x > 0 && max.y > 0 && min.x < Screen.width && min.y < Screen.height)
            point = (Vector2.Max(min, Vector2.zero) + Vector2.Min(max, new Vector2(Screen.width, Screen.height))) / 2;
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
        if (hits.Count == 0) return false;
        top = hits[0].gameObject;
        return true;
    }

    private static IEnumerator Press(string name)
    {
        Button button = FindButton(name);
        if (button == null) { Problem($"button '{name}' is not on the screen"); yield break; }
        yield return Press(button);
    }

    private static IEnumerator Press(Button button)
    {
        // A new page can be touched only after it is drawn.
        for (int wait = 0; wait < 10 && !TopObject(button, out _); wait++) yield return 0.1f;
        if (!TopObject(button, out GameObject top)) Problem($"button '{button.name}' is outside the screen");
        else if (!top.transform.IsChildOf(button.transform)) Problem($"button '{button.name}' is covered by '{top.name}'");
        ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
        yield return 0.45f;
    }

    private static IEnumerator WaitFor(string scene)
    {
        double end = EditorApplication.timeSinceStartup + 40;
        while (SceneManager.GetActiveScene().name != scene && EditorApplication.timeSinceStartup < end) yield return 0.2f;
        if (SceneManager.GetActiveScene().name != scene) throw new Exception($"expected {scene} but the game is in {SceneManager.GetActiveScene().name}");
        yield return 0.8f;
    }

    private static IEnumerator Picture(string name)
    {
        string safe = string.Concat(name.Where(c => char.IsLetterOrDigit(c) || c == ' ' || c == '_')).Trim().Replace(' ', '_');
        ScreenCapture.CaptureScreenshot($"{Folder}/{++_picture:000}_{safe}.png");
        yield return 0.35f;
    }
}

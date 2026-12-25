using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The back button (or gesture) of the phone: closes what is open, and asks before leaving the game.
/// Lives through all scenes.
/// </summary>
public class BackButton : MonoBehaviour
{
    // Pages opened from the settings. They are created with the names of their prefabs.
    private static readonly string[] Pages = { "CanvasCredits", "CanvasHowToPlay" };

    // What lies over the page closes with its own button, the topmost first.
    private static readonly string[] Overlays = { "HintButtonIn", "InventoryButtonInside", "BackButton" };
    private static readonly string[] CameraArrow = { "FailButton" };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create() => DontDestroyOnLoad(new GameObject("BackButton", typeof(BackButton)));

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) GoBack();
    }

    public static void GoBack()
    {
        if (GameDialog.IsOpen)
        {
            // Some messages need an answer, for example whether to continue the quest.
            GameDialog.Skip();
            return;
        }

        if (PrivacyPage.IsOpen)
        {
            PrivacyPage.Close();
            return;
        }

        foreach (string page in Pages)
        {
            GameObject open = GameObject.Find(page);
            if (open == null) continue;
            Destroy(open);
            return;
        }

        var sideQuests = FindAnyObjectByType<SideQuestsMenu>();
        if (sideQuests != null && sideQuests.IsListOpen)
        {
            sideQuests.CloseList();
            return;
        }

        // The gear closes the settings and changes its own picture.
        if (FindAnyObjectByType<VibrationSwitch>() != null && GameObject.Find("SettingsButton") is GameObject gear)
        {
            gear.GetComponent<Button>().onClick.Invoke();
            return;
        }

        if (PressOneOf(Overlays)) return;

        var camera = FindAnyObjectByType<CameraPanelManager>();
        if (camera != null && camera.TakeAnother()) return;

        var sideQuest = FindAnyObjectByType<SideQuestQuestion>();
        if (sideQuest != null && sideQuest.SelectedSideQuest.activeSelf)
        {
            sideQuest.BackToSideQuestQuestion();
            return;
        }
        if (sideQuest != null && sideQuest.sideQuestQuestions.activeSelf)
        {
            sideQuest.AskToLeave();
            return;
        }

        if (PressOneOf(CameraArrow)) return;

        // In the story it turns one page back.
        foreach (ImageSwitcherManager pages in FindObjectsByType<ImageSwitcherManager>())
        {
            Button previous = pages.leftButton;
            if (previous == null || !previous.isActiveAndEnabled || !previous.IsInteractable()) continue;
            previous.onClick.Invoke();
            return;
        }

        GameDialog.Show("Leave the adventure?", "Your quest will wait where you left it.",
            "Stay", null, "Leave", ExitGame.ExitApplication).CanBeSkipped = true;
    }

    private static bool PressOneOf(string[] names)
    {
        foreach (string name in names)
            foreach (Button button in FindObjectsByType<Button>())
            {
                if (button.name != name || !button.IsInteractable()) continue;
                button.onClick.Invoke();
                return true;
            }
        return false;
    }
}

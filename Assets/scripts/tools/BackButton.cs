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

    private static GameDialog _question;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        _question = null;
        DontDestroyOnLoad(new GameObject("BackButton", typeof(BackButton)));
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) GoBack();
    }

    public static void GoBack()
    {
        if (GameDialog.IsOpen)
        {
            // Other messages need an answer, for example whether to continue the quest.
            if (_question != null) GameDialog.Close();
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

        _question = GameDialog.Show("Leave the adventure?", "Your quest will wait where you left it.",
            "Stay", null, "Leave", ExitGame.ExitApplication);
    }
}

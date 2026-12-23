using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
    private const string Intro = "IN_GAME_INTRO";
    private const string Quest = "IN_GAME_SCENE";

    public void LoadScene(string sceneName)
    {
        // Whoever is in the middle of the quest has already read the introduction.
        if (sceneName == Intro && GameProgress.HasStarted) sceneName = Quest;
        SceneManager.LoadScene(sceneName);
    }
}

using UnityEngine;

public class SceneLoader : MonoBehaviour
{
    private const string Intro = "Intro";
    private const string Quest = "Adventure";

    public void LoadScene(string sceneName)
    {
        // Whoever is in the middle of the quest has already read the introduction.
        if (sceneName == Intro && GameProgress.HasStarted) sceneName = Quest;
        SceneFade.Load(sceneName);
    }
}

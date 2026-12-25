using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>Keeps the Editor silent while the game is tested.</summary>
[InitializeOnLoad]
public static class QuietTesting
{
    private const string Key = "RotterdamQuest.Quiet";

    static QuietTesting()
    {
        // Runs again after every code reload, so entering play mode does not bring the sound back.
        if (UnityEngine.Application.isBatchMode || SessionState.GetBool(Key, false)) EditorUtility.audioMasterMute = true;
    }

    /// <summary>Unity.exe -executeMethod QuietTesting.Open</summary>
    public static void Open()
    {
        SessionState.SetBool(Key, true);
        EditorUtility.audioMasterMute = true;
        EditorSceneManager.OpenScene("Assets/Scenes/WelcomeScreen.unity");
    }
}

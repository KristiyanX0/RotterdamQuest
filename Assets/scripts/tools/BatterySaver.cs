using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// The walk through the city takes hours with the screen on. While nobody touches the map, only every
/// second frame is drawn. Touches are still read in every frame, and the first one brings all frames back.
/// Lives through all scenes.
/// </summary>
public class BatterySaver : MonoBehaviour
{
    private const string MapScene = "IN_GAME_SCENE";
    private const float SecondsUntilRest = 5f;

    private float lastTouch;
    private bool onMap;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create() => DontDestroyOnLoad(new GameObject("BatterySaver", typeof(BatterySaver)));

    private void Awake() => SceneManager.sceneLoaded += OnSceneLoaded;

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        OnDemandRendering.renderFrameInterval = 1;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        onMap = scene.name == MapScene;
        lastTouch = Time.unscaledTime;
    }

    private void Update()
    {
        if (Input.touchCount > 0 || Input.GetMouseButton(0)) lastTouch = Time.unscaledTime;
        bool rest = onMap && Time.unscaledTime - lastTouch > SecondsUntilRest;
        OnDemandRendering.renderFrameInterval = rest ? 2 : 1;
    }
}

using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Goes from scene to scene through a short fade. Lives through all scenes.</summary>
public class SceneFade : MonoBehaviour
{
    private const float SecondsOut = 0.22f;
    private const float SecondsIn = 0.3f;
    private const float LongestFrame = 0.05f; // the first frame of a scene is slow and must not skip the fade

    private const float SecondsBeforeText = 0.5f;

    private static SceneFade _instance;

    private Image cover;
    private TextMeshProUGUI text;
    private bool isLoading;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        _instance = new GameObject("SceneFade", typeof(SceneFade)).GetComponent<SceneFade>();
        DontDestroyOnLoad(_instance.gameObject);
    }

    /// <summary>From the first moment of the fade until the new scene is fully visible.</summary>
    public static bool IsVisible => _instance != null && _instance.cover.gameObject.activeSelf;

    /// <summary>A second call while a scene is opening does nothing, so a double tap is harmless.</summary>
    public static void Load(string scene)
    {
        if (_instance == null) SceneManager.LoadScene(scene);
        else if (!_instance.isLoading) _instance.StartCoroutine(_instance.GoTo(scene));
    }

    private void Awake()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32100; // above the sides of ScreenFit
        gameObject.AddComponent<GraphicRaycaster>(); // no touches while the scene changes
        cover = new GameObject("Cover", typeof(RectTransform)).AddComponent<Image>();
        cover.rectTransform.SetParent(transform, false);
        cover.rectTransform.anchorMin = Vector2.zero;
        cover.rectTransform.anchorMax = Vector2.one;
        cover.rectTransform.sizeDelta = Vector2.zero;
        text = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        text.rectTransform.SetParent(cover.transform, false);
        text.rectTransform.sizeDelta = new Vector2(Screen.width, Screen.width / 5f);
        text.font = GameDialog.Font;
        text.fontSize = Screen.width / 15f;
        text.text = "Loading...";
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.gameObject.SetActive(false);
        SetCover(0f);
        cover.gameObject.SetActive(false);
    }

    private IEnumerator GoTo(string scene)
    {
        isLoading = true;
        cover.gameObject.SetActive(true);
        yield return Fade(0f, 1f, SecondsOut);
        AsyncOperation loading = SceneManager.LoadSceneAsync(scene);
        for (float time = 0f; !loading.isDone; time += Time.unscaledDeltaTime)
        {
            if (time > SecondsBeforeText) text.gameObject.SetActive(true); // a slow phone must not look frozen
            yield return null;
        }
        text.gameObject.SetActive(false);
        isLoading = false;
        cover.raycastTarget = false; // the new scene can be used at once
        yield return Fade(1f, 0f, SecondsIn);
        if (isLoading) yield break; // the next change has already begun
        cover.gameObject.SetActive(false);
    }

    private IEnumerator Fade(float from, float to, float seconds)
    {
        bool leaving = isLoading;
        cover.raycastTarget = leaving;
        for (float time = 0f; time < seconds; time += Mathf.Min(Time.unscaledDeltaTime, LongestFrame))
        {
            if (isLoading != leaving) yield break;
            SetCover(Mathf.Lerp(from, to, time / seconds));
            yield return null;
        }
        SetCover(to);
    }

    private void SetCover(float alpha) => cover.color = new Color(0f, 0.08f, 0.14f, alpha);
}

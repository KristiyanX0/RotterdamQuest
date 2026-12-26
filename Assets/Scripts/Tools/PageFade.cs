using UnityEngine;
using UnityEngine.UI;

/// <summary>Softens the change of pages inside a scene.</summary>
public class PageFade : MonoBehaviour
{
    private const float Seconds = 0.2f;

    private CanvasGroup page;
    private float age;

    /// <summary>Opens a page that was closed. The buttons work from the first moment.</summary>
    public static void Open(GameObject page)
    {
        bool wasOpen = page.activeSelf;
        page.SetActive(true);
        if (wasOpen || !Application.isPlaying) return;
        if (!page.TryGetComponent(out PageFade fade)) fade = page.AddComponent<PageFade>();
        if (!page.TryGetComponent(out fade.page)) fade.page = page.AddComponent<CanvasGroup>();
        fade.age = 0f;
        fade.page.alpha = 0f;
        fade.enabled = true;
    }

    /// <summary>Changes a picture. The new one appears softly.</summary>
    public static void Change(Image image, Sprite next)
    {
        bool isNew = image.sprite != next;
        image.sprite = next;
        if (!isNew || !image.isActiveAndEnabled) return;
        image.canvasRenderer.SetAlpha(0f);
        image.CrossFadeAlpha(1f, Seconds, true);
    }

    private void Update()
    {
        age += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        page.alpha = Mathf.Clamp01(age / Seconds);
        if (age >= Seconds) enabled = false;
    }

    private void OnDisable() => page.alpha = 1f;
}

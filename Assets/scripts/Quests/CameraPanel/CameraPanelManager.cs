using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class CameraPanelManager : MonoBehaviour
{
    public GameObject cameraDisplayObject; // The GameObject containing the RawImage
    [SerializeField]
    private GameObject galleryService;
    [SerializeField]
    private CameraEffects cameraEffects; // Reference to our effects manager
    [SerializeField]
    private bool applyEffectWhenCapturing = true; // Whether to apply effect when capturing
    [SerializeField] // UI elements that must not be in the picture
    private List<GameObject> elementsToHideOnCapture = new List<GameObject>();
    public UnityEvent onCaptureImage; // UnityEvent to trigger after capturing image

    private PhoneCamera phoneCamera;
    private bool isCapturing;
    private PhotoPreview preview;

    // The question after the photo: small, low and see-through, so that the photo stays visible.
    private const float QuestionScale = 0.72f;
    private const float QuestionHeight = 0.13f; // of the screen
    private const float QuestionOpacity = 0.55f;

    // The panel is opened and closed many times, and only one screen can hold the camera.
    void OnEnable()
    {
        ResetButtons();
        StartCamera();
    }

    void OnDisable()
    {
        StopCamera();
        ClosePreview();
        isCapturing = false;
    }

    // Whoever left after a photo finds the camera again, and not the question about the old photo.
    private void ResetButtons()
    {
        Transform question = transform.Find("AnotherOne"), buttons = transform.Find("buttons");
        if (question != null) question.gameObject.SetActive(false);
        if (buttons != null) buttons.gameObject.SetActive(true);
    }

    /// <summary>Answers the question after the photo with yes: back to the camera. False when it is not asked.</summary>
    public bool TakeAnother()
    {
        Transform question = transform.Find("AnotherOne");
        if (question == null || !question.gameObject.activeSelf) return false;
        question.Find("Buttons/YES").GetComponent<Button>().onClick.Invoke();
        ClosePreview();
        return true;
    }

    public void StartCamera()
    {
        if (phoneCamera == null) phoneCamera = new PhoneCamera(cameraDisplayObject.GetComponent<RawImage>());
        StartCoroutine(phoneCamera.Open());
    }

    public void StopCamera() => phoneCamera?.Close();

    public void CaptureImage()
    {
        if (isCapturing) return;
        if (!phoneCamera.IsPlaying)
        {
            // No camera or no permission: the quest was done in the street, so it still counts.
            onCaptureImage.Invoke();
            return;
        }
        StartCoroutine(Capture());
    }

    public void CaptureImageCallback() => CaptureImage();

    private IEnumerator Capture()
    {
        isCapturing = true;

        bool useEffect = cameraEffects != null && applyEffectWhenCapturing;
        bool effectWasEnabled = useEffect && cameraEffects.IsEffectEnabled();
        if (useEffect) cameraEffects.EnableEffect(true);

        var hidden = new List<GameObject>();
        // The settings come from the first scene, so the button of this scene in the list is not the visible one.
        foreach (GameObject element in elementsToHideOnCapture.Append(GameObject.Find("SettingsButton")))
        {
            if (element == null || !element.activeSelf) continue;
            element.SetActive(false);
            hidden.Add(element);
        }

        // Everything on the screen has to be drawn without the buttons first.
        yield return new WaitForEndOfFrame();

        Texture2D screenShot = ScreenCapture.CaptureScreenshotAsTexture();
        galleryService.GetComponent<GalleryService>().saveImage(screenShot);
        ShowPreview(screenShot);

        if (useEffect) cameraEffects.EnableEffect(effectWasEnabled);
        hidden.ForEach(element => element.SetActive(true));

        isCapturing = false;
        onCaptureImage.Invoke();
    }

    private void ShowPreview(Texture2D photo)
    {
        ClosePreview();
        preview = PhotoPreview.Show(transform, photo);

        var question = transform.Find("AnotherOne") as RectTransform;
        if (question == null) return;
        question.SetAsLastSibling(); // in front of the photo
        var background = (RectTransform)question.Find("Image");
        background.GetComponent<Image>().color = new Color(0f, 0.08f, 0.14f, QuestionOpacity);
        question.localScale = Vector3.one * QuestionScale;
        float middle = background.anchoredPosition.y * question.lossyScale.y; // the box is not in the middle of its parent
        question.position = new Vector3(Screen.width / 2f, Screen.height * QuestionHeight - middle, question.position.z);

        // One more photo: back to the live camera. "No" closes the whole page.
        Button again = question.Find("Buttons/YES").GetComponent<Button>();
        again.onClick.RemoveListener(ClosePreview);
        again.onClick.AddListener(ClosePreview);
    }

    private void ClosePreview()
    {
        if (preview != null) preview.Close();
        preview = null;
    }

    public void ToggleEffect()
    {
        if (cameraEffects != null) cameraEffects.ToggleEffect();
    }
}

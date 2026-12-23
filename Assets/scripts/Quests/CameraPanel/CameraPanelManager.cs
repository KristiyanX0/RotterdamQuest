using System.Collections;
using System.Collections.Generic;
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

    // The panel is opened and closed many times, and only one screen can hold the camera.
    void OnEnable() => StartCamera();

    void OnDisable()
    {
        StopCamera();
        isCapturing = false;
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
        foreach (GameObject element in elementsToHideOnCapture)
        {
            if (element == null || !element.activeSelf) continue;
            element.SetActive(false);
            hidden.Add(element);
        }

        // Everything on the screen has to be drawn without the buttons first.
        yield return new WaitForEndOfFrame();

        Texture2D screenShot = ScreenCapture.CaptureScreenshotAsTexture();
        galleryService.GetComponent<GalleryService>().saveImage(screenShot);

        if (useEffect) cameraEffects.EnableEffect(effectWasEnabled);
        hidden.ForEach(element => element.SetActive(true));

        isCapturing = false;
        onCaptureImage.Invoke();
    }

    public void ToggleEffect()
    {
        if (cameraEffects != null) cameraEffects.ToggleEffect();
    }
}

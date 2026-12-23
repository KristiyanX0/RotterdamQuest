using UnityEngine;
using UnityEngine.UI;

public class CameraButton : MonoBehaviour
{
    public GameObject cameraDisplayObject; // The GameObject containing the RawImage
    public GameObject takePhotoButton;
    public Button startCameraButton; // Button to start the camera
    public Button stopCameraButton; // Button to stop the camera

    [SerializeField]
    private GameObject galleryService;

    private PhoneCamera phoneCamera;
    private Coroutine opening;

    void Start()
    {
        phoneCamera = new PhoneCamera(cameraDisplayObject.GetComponent<RawImage>());
        startCameraButton.onClick.AddListener(StartCamera);
        stopCameraButton.onClick.AddListener(StopCamera);
        ShowCamera(false);
    }

    void OnDisable() => StopCamera();

    public void CaptureImage()
    {
        if (phoneCamera.IsPlaying)
            galleryService.GetComponent<GalleryService>().saveImage(phoneCamera.TakePhoto());
        else
            Debug.LogWarning("Camera feed is not active!");
    }

    void StartCamera()
    {
        if (phoneCamera.IsPlaying) return;
        if (opening != null) StopCoroutine(opening);
        ShowCamera(true);
        opening = StartCoroutine(phoneCamera.Open());
    }

    void StopCamera()
    {
        if (phoneCamera == null) return;
        if (opening != null) StopCoroutine(opening);
        opening = null;
        phoneCamera.Close();
        ShowCamera(false);
    }

    void ShowCamera(bool visible)
    {
        cameraDisplayObject.SetActive(visible);
        takePhotoButton.SetActive(visible);
    }
}

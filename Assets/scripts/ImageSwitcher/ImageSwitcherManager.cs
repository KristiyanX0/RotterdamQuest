using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System;
using UnityEngine.Events;

public class ImageSwitcherManager : MonoBehaviour
{
    public UnityEvent OnFinalImage;
    public Sprite[] images; // Array to hold your images
    public Button leftButton; // Button to move to the previous image
    public Button rightButton; // Button to move to the next image
    public Button[] listOfButtons; // Buttons for additional actions
    public int navigationMode = 2; // 1 for screen tap, 2 for button navigation

    [SerializeField] private GameObject onlyOnLastPage; // for example the answers to its question

    private ImageSwitcherScreenTap screenTapSwitcher;
    private ImageSwitcherButtonBased buttonSwitcher;

    void Start()
    {
        if (navigationMode == 1)
        {
            screenTapSwitcher = new ImageSwitcherScreenTap(this);
        }
        else if (navigationMode == 2)
        {
            buttonSwitcher = new ImageSwitcherButtonBased(this);
        }
    }

    void Update()
    {
        if (navigationMode == 1)
        {
            screenTapSwitcher.Update();
        }
        else if (navigationMode == 2)
        {
            buttonSwitcher.Update();
        }
    }


    // The arrows stand beside the pages and stayed on the screen without them.
    void OnDisable()
    {
        if (leftButton != null) leftButton.gameObject.SetActive(false);
        if (rightButton != null) rightButton.gameObject.SetActive(false);
    }

    public void UpdateUIState(int currentIndex, int totalImages)
    {
        bool last = currentIndex == totalImages - 1;
        if (onlyOnLastPage != null) onlyOnLastPage.SetActive(last);
        if (last)
        {
            OnFinalImage.Invoke();
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class SequenceManager : MonoBehaviour
{
    public UnityEvent onSequenceEnd;
    public UnityEvent onSequenceUpdate;
    public List<GameObject> GameObjectElement; // List of GameObjectElements in sequence
    public Button forwardButton;
    public Button backButton;

    [Tooltip("Remember the step, so the player can continue after closing the game.")]
    [SerializeField] private bool saveProgress = false;

    private int currentIndex = 0;

    void Start()
    {
        for (int i = 0; i < GameObjectElement.Count; i++)
        {
            GameObjectElement[i].SetActive(i == 0);
        }

        int savedStep = saveProgress ? GameProgress.Step : 0;
        GoToIndex(0, false);

        if (savedStep > 0 && savedStep < GameObjectElement.Count)
        {
            GameDialog.Show("Welcome back!", "Your quest is waiting where you left it.",
                "Continue", () => Resume(savedStep),
                "Start over", StartOver);
        }
        else if (saveProgress)
        {
            StartOver();
        }
    }

    private void Resume(int step)
    {
        if (MapMarkerSpawner.instance != null)
            foreach (int id in GameProgress.Markers) MapMarkerSpawner.instance.SpawnMarker(id);
        GoToIndex(step);
    }

    private void StartOver()
    {
        GameProgress.Finish(); // the places discovered in an earlier adventure stay in the list
        if (InventoryManager.instance != null) InventoryManager.instance.Reload();
    }

    public int getIndex() {
        return currentIndex;
    }

    public void GoForward()
    {
        GoToIndex(currentIndex + 1);
    }

    public void GoBack()
    {
        GoToIndex(currentIndex - 1);
    }

    public void GoToIndex(int index)
    {
        GoToIndex(index, saveProgress);
    }

    private void GoToIndex(int index, bool save)
    {
        if (index < 0 || index >= GameObjectElement.Count)
        {
            Debug.LogWarning("Index is out of range: " + index);
            return;
        }

        GameObjectElement[currentIndex].SetActive(false);
        currentIndex = index;
        PageFade.Open(GameObjectElement[currentIndex]);

        backButton.gameObject.SetActive(saveProgress ? QuestRoute.MayGoBack(index) : index > 0);
        forwardButton.gameObject.SetActive(index < GameObjectElement.Count - 1);

        if (save) GameProgress.SetStep(index);
        onSequenceUpdate?.Invoke();
        if (index == GameObjectElement.Count - 1) onSequenceEnd?.Invoke();
    }
}

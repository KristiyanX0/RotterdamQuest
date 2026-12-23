using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class SideQuestQuestion : MonoBehaviour
{
    public SideQuestRewardsData rewardsData;

    public GameObject sideQuestQuestions;
    public GameObject SelectedSideQuest;
    public GameObject wellDonePanel;
    public GameObject rewardPanel;

    private ImageLoader loader;
    private int currentSideQuestId;

    public ImageLoader getImageLoader()
    {
        // The hints ask for this before Start has run.
        if (loader == null) loader = SelectedSideQuest.GetComponentInChildren<ImageLoader>(true);
        return loader;
    }

    public void ShowSideQuestPanel() => ShowOnly(sideQuestQuestions);

    public void BackToSideQuestQuestion() => ShowOnly(sideQuestQuestions);

    public void ShowSelectedQuest(int index)
    {
        ShowOnly(SelectedSideQuest);
        getImageLoader().SetImage(index);
    }

    public void ShowWellDone() => ShowOnly(wellDonePanel);

    public void ShowReward()
    {
        ShowOnly(rewardPanel);

        var reward = rewardsData.Find(currentSideQuestId);
        Image image = rewardPanel.GetComponentsInChildren<Image>()
                                 .FirstOrDefault(img => img.CompareTag("SideQuestRewardPanel"));
        if (image == null || reward == null)
        {
            Debug.LogWarning("Cannot show the reward of side quest " + currentSideQuestId);
            return;
        }
        image.sprite = reward.icon;
    }

    public void Locate()
    {
        if (MapMarkerSpawner.instance != null) MapMarkerSpawner.instance.SpawnMarker(currentSideQuestId);
    }

    public void Hide()
    {
        ShowOnly(sideQuestQuestions);
        gameObject.SetActive(false);
    }

    public void SetSideQuestId(int id)
    {
        currentSideQuestId = id;
    }

    private void ShowOnly(GameObject panel)
    {
        sideQuestQuestions.SetActive(panel == sideQuestQuestions);
        SelectedSideQuest.SetActive(panel == SelectedSideQuest);
        wellDonePanel.SetActive(panel == wellDonePanel);
        rewardPanel.SetActive(panel == rewardPanel);
    }
}

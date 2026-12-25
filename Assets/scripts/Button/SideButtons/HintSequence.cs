using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using RotterdamQuestGameUtils;
using System.Runtime.CompilerServices;

public class HintSequence : MonoBehaviour
{
    public Image target;
    public List<PairData<GameObject, List<Sprite>, Boolean>> hints;
    private Sprite currentHint;

    void Start()
    {
        UpdateCurrentHint();

        if (target != null)
        {
            target.gameObject.SetActive(false);
        }
    }

    public void Toggle() {
        target.gameObject.SetActive(!target.gameObject.activeSelf);
        UpdateCurrentHint();
    }

    private void UpdateCurrentHint() 
    {
        Sprite temp = getUpdatedSprite();
        
        
        if (temp != null && temp != currentHint) 
        {
            currentHint = temp;
            ImageResizer.AdjustImageToSprite(target, currentHint);
        }
    }

    void Update()
    {
        UpdateCurrentHint();
    }

    private Sprite getUpdatedSprite() {
        Sprite hint = null;
        int index = 0;
        for (int i = 0; i < hints.Count; i++) 
        {
            if (hints[i].first != null && hints[i].first.activeSelf && hints[i].second.Count > 0)
            {
                if (hints[i].first.CompareTag("SideQuestChooser")) {
                    SideQuestQuestion sideQuestQuestion = hints[i].first.GetComponent<SideQuestQuestion>();
                    if (sideQuestQuestion != null && sideQuestQuestion.SelectedSideQuest.activeSelf) {
                        ImageLoader imageLoader = sideQuestQuestion.getImageLoader();
                        index = imageLoader.currentIndex + 1; // the first hint is about the list itself
                    }
                }
                // Some side quests have fewer hints than questions.
                hint = hints[i].second[Mathf.Clamp(index, 0, hints[i].second.Count - 1)];
            }
        }
        return hint;
    }
}
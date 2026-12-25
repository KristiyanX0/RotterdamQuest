using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Hides the given buttons on steps with one of the tags, for example on full-screen pages.</summary>
public class ButtonController : MonoBehaviour
{
    private const string FullScreenTag = "FullScreen";

    public SequenceManager manager;
    public List<string> tags;
    public List<GameObject> buttonsToToggle;

    private bool? shown;

    private void Update()
    {
        bool show = !MustHide(manager.GameObjectElement[manager.getIndex()]);
        if (show == shown && buttonsToToggle.All(button => button.activeSelf == show)) return;
        shown = show;
        buttonsToToggle.ForEach(button => button.SetActive(show));
    }

    private bool MustHide(GameObject step)
    {
        if (tags.Contains(step.tag)) return true;
        // The last two pages of a side quest cover the whole screen too.
        return tags.Contains(FullScreenTag)
            && step.TryGetComponent(out SideQuestQuestion sideQuest)
            && (sideQuest.wellDonePanel.activeSelf || sideQuest.rewardPanel.activeSelf);
    }
}

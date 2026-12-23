using UnityEngine;

public class JumpToTag : MonoBehaviour
{
    public SequenceManager manager;

    public void JumpToNextTag(string tag)
    {
        for (int i = manager.getIndex(); i < manager.GameObjectElement.Count; i++)
        {
            if (manager.GameObjectElement[i].tag != tag) continue;
            manager.GoToIndex(i);
            return;
        }
        Debug.LogWarning("No later step has the tag " + tag);
    }
}

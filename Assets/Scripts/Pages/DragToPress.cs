using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Pulling the button works like pressing it. The tutorial says "Drag shield for protection!",
/// and a button alone ignores a finger that lets go somewhere else.
/// </summary>
[RequireComponent(typeof(Button))]
public class DragToPress : MonoBehaviour, IBeginDragHandler, IDragHandler
{
    public void OnBeginDrag(PointerEventData eventData)
    {
        eventData.eligibleForClick = false; // once is enough
        var button = GetComponent<Button>();
        if (button.IsInteractable()) button.onClick.Invoke();
    }

    public void OnDrag(PointerEventData eventData) { } // without it Unity does not report the beginning
}

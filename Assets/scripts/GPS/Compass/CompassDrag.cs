using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Reports a finger that pulls the compass. Added to the compass by CompassToggle.</summary>
public class CompassDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public event Action Began;
    /// <summary>Movement on the screen in pixels.</summary>
    public event Action<Vector2> Dragged;
    public event Action Ended;

    public void OnBeginDrag(PointerEventData data)
    {
        data.eligibleForClick = false; // or the button of the compass would open or hide it as well
        Began?.Invoke();
    }

    public void OnDrag(PointerEventData data) => Dragged?.Invoke(data.delta);

    public void OnEndDrag(PointerEventData data) => Ended?.Invoke();
}

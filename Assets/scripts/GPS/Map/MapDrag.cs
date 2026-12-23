using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Reports a finger (or the mouse) moving the map. Added to the map picture by the DynamicMapController.</summary>
public class MapDrag : MonoBehaviour, IBeginDragHandler, IDragHandler
{
    /// <summary>Movement on the screen in pixels: from, to.</summary>
    public event Action<Vector2, Vector2> Dragged;

    // Unity sends OnDrag only to objects that also handle the beginning of the drag.
    public void OnBeginDrag(PointerEventData data) { }

    public void OnDrag(PointerEventData data)
    {
        if (Input.touchCount > 1) return; // two fingers zoom
        Dragged?.Invoke(data.position - data.delta, data.position);
    }
}

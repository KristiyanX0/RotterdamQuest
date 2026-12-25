using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Notices when the player touches the things that the hand of the tutorial points at.
/// The hand waits for a touch before it goes on.
/// </summary>
public static class GlobalInteractionManager
{
    private static readonly HashSet<GameObject> Listening = new HashSet<GameObject>();
    private static readonly HashSet<GameObject> Touched = new HashSet<GameObject>();
    private static readonly List<RaycastResult> Hits = new List<RaycastResult>();

    private static InteractionUpdater _updater;

    public static IEnumerable<GameObject> Waiting => Listening.Where(obj => obj != null);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Listening.Clear();
        Touched.Clear();
        _updater = null;
    }

    /// <summary>Waits for a touch of the object. It needs a Raycast Target or a collider.</summary>
    public static void RegisterObject(GameObject obj)
    {
        if (_updater == null)
        {
            _updater = new GameObject("InteractionUpdater").AddComponent<InteractionUpdater>();
            Object.DontDestroyOnLoad(_updater.gameObject);
        }
        // Forget the objects of scenes that are closed.
        Listening.RemoveWhere(old => old == null);
        Touched.RemoveWhere(old => old == null);
        if (!Touched.Contains(obj)) Listening.Add(obj);
    }

    /// <summary>Counts as a touch of the object.</summary>
    public static void Touch(GameObject obj)
    {
        if (Listening.Remove(obj)) Touched.Add(obj);
    }

    /// <summary>The hand does not point at it any more.</summary>
    public static void Forget(GameObject obj) => Listening.Remove(obj);

    public static bool WasInteracted(GameObject obj) => Touched.Contains(obj);

    /// <summary>Called every frame.</summary>
    public static void ProcessInput()
    {
        if (Listening.Count == 0 || !TryGetTouch(out Vector2 position)) return;

        if (EventSystem.current != null)
        {
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, Hits);
            foreach (RaycastResult hit in Hits)
            {
                if (!Listening.Contains(hit.gameObject)) continue;
                Touch(hit.gameObject);
                return;
            }
        }

        Camera camera = Camera.main;
        if (camera != null && Physics.Raycast(camera.ScreenPointToRay(position), out RaycastHit body)) Touch(body.collider.gameObject);
    }

    private static bool TryGetTouch(out Vector2 position)
    {
        position = Input.mousePosition;
        if (Input.GetMouseButtonDown(0)) return true;
        if (Input.touchCount == 0 || Input.GetTouch(0).phase != TouchPhase.Began) return false;
        position = Input.GetTouch(0).position;
        return true;
    }
}

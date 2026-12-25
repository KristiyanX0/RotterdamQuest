using UnityEngine;

/// <summary>Tells a short touch on one place from moving and zooming with the fingers.</summary>
public class TapWatcher
{
    private enum State { Free, Down, Ignored }

    private State state = State.Ignored; // a finger that was there before does not count

    /// <summary>Where the finger came down.</summary>
    public Vector2 Start { get; private set; }

    /// <summary>Call it in every frame. True in the frame in which a tap ends.</summary>
    public bool Step(int fingers, Vector2 position, float moveLimit)
    {
        if (fingers == 0)
        {
            bool tapped = state == State.Down;
            state = State.Free;
            return tapped;
        }
        if (fingers > 1) state = State.Ignored;
        else if (state == State.Free)
        {
            state = State.Down;
            Start = position;
        }
        else if (state == State.Down && (position - Start).magnitude > moveLimit) state = State.Ignored;
        return false;
    }
}

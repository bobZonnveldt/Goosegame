using UnityEngine;

/// <summary>
/// Plain C# class that snapshots the interact input each frame.
///
/// Setup:
/// - Not a component. GooseInteractor owns one and calls Refresh() every Update.
/// - Uses the legacy Input class. If your project uses the new Input System only,
///   set Project Settings > Player > Active Input Handling to "Both".
/// </summary>
public class InputState
{
    public Vector2 pointerPosition { get; private set; }
    public bool isHeld { get; private set; }

    private bool wasHeld;

    /// <summary>Reads the key/button and remembers last frame's state.</summary>
    public void Refresh(KeyCode interactKey)
    {
        wasHeld = isHeld;
        isHeld = Input.GetKey(interactKey);
        pointerPosition = Input.mousePosition;
    }

    /// <summary>True only on the frame the input went down.</summary>
    public bool IsPressed() => isHeld && !wasHeld;

    /// <summary>True only on the frame the input was let go.</summary>
    public bool IsReleased() => !isHeld && wasHeld;
}

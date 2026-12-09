using UnityEngine;

/// <summary>
/// Base class for anything an InteractableBehavior can trigger.
///
/// Setup:
/// - Inherit from this and override Activate() (see ValveTarget).
/// - Assign the component to InteractableBehavior's Target Script field.
/// </summary>
public abstract class TargetScript : MonoBehaviour
{
    public abstract void Activate();
}

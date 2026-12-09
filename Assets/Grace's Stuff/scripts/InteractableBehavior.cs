using UnityEngine;

/// <summary>
/// INTERACTABLE mode: a single press triggers a TargetScript (e.g. the valve).
///
/// Setup:
/// 1. Add to the object together with an InteractionScript and a Collider.
/// 2. Assign the TargetScript to activate.
/// 3. Use an InteractableData asset with mode INTERACTABLE.
/// </summary>
public class InteractableBehavior : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The script that gets activated when the goose interacts with this object.")]
    [SerializeField] private TargetScript targetScript;

    /// <summary>Called by InteractionScript when the input is pressed.</summary>
    public void OnInput()
    {
        ActivateTargetScript();
    }

    public void ActivateTargetScript()
    {
        if (targetScript == null)
        {
            Debug.LogWarning("[InteractableBehavior] No target script assigned.", this);
            return;
        }

        targetScript.Activate();
    }
}

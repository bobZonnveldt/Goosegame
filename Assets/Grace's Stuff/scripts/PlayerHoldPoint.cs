using UnityEngine;

/// <summary>
/// The player's side of a grab: the mouse "hand" or the goose's beak. Only one object can be
/// held through it at a time. The grabbed object's HoldPoint is pulled toward this point.
///
/// Setup:
/// 1. Goose: create an empty child at the beak tip, add this component and assign it to GooseInteractor.
/// 2. Mouse: MouseInteractor creates one automatically, or assign your own.
/// 3. Follow Smooth Time only applies when something sets a target (MouseInteractor does,
///    GooseInteractor does not, so a parented beak is never fought over).
/// </summary>
public class PlayerHoldPoint : MonoBehaviour
{
    [Header("Follow")]
    [Tooltip("Seconds the hold point takes to catch up with its target. 0 = instant.")]
    [Min(0f)]
    [SerializeField] private float followSmoothTime = 0.04f;

    public InteractionScript Occupant { get; private set; }
    public bool IsOccupied => Occupant != null;
    public Vector3 Position => transform.position;

    /// <summary>Fired when an interaction takes the hold point.</summary>
    public event System.Action<InteractionScript> OnClaimed;

    /// <summary>Fired when the hold point is freed again.</summary>
    public event System.Action<InteractionScript> OnReleased;

    private Vector3 targetPosition;
    private Vector3 followVelocity;
    private bool hasTarget;

    /// <summary>Jumps to a position instantly and makes it the target.</summary>
    public void SnapTo(Vector3 position)
    {
        transform.position = position;
        targetPosition = position;
        followVelocity = Vector3.zero;
        hasTarget = true;
    }

    /// <summary>Sets where the hold point should move to.</summary>
    public void SetTarget(Vector3 position)
    {
        targetPosition = position;
        hasTarget = true;
    }

    /// <summary>Stops following a target, so the hold point can be moved by its parent again.</summary>
    public void ClearTarget()
    {
        hasTarget = false;
        followVelocity = Vector3.zero;
    }

    private void LateUpdate()
    {
        if (!hasTarget) return;

        if (followSmoothTime <= 0f)
        {
            transform.position = targetPosition;
            return;
        }

        transform.position = Vector3.SmoothDamp(transform.position, targetPosition, ref followVelocity, followSmoothTime);
    }

    /// <summary>Reserves the hold point for an interaction. Returns false if it is already busy.</summary>
    public bool TryClaim(InteractionScript claimant)
    {
        if (claimant == null)
        {
            Debug.LogWarning("[PlayerHoldPoint] Cannot claim the hold point with a null InteractionScript.", this);
            return false;
        }

        if (IsOccupied) return false;

        Occupant = claimant;
        OnClaimed?.Invoke(claimant);
        return true;
    }

    /// <summary>Frees the hold point. Ignored if the caller is not the current occupant.</summary>
    public void Release(InteractionScript claimant)
    {
        if (Occupant != claimant) return;

        Occupant = null;
        OnReleased?.Invoke(claimant);
    }
}

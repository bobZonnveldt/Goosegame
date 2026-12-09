using UnityEngine;

/// <summary>
/// Hub on every interactable object. Reads its InteractableData and hands the interaction
/// to exactly one behavior (Interactable, Dragable or Pickupable).
///
/// Setup:
/// 1. Add to the object (needs a Collider on this object or a child).
/// 2. Assign an InteractableData asset.
/// 3. Add the matching behavior component for the chosen mode:
///    INTERACTABLE > InteractableBehavior, DRAGABLE > DragableBehavior, PICKUPABLE > PickupableBehavior.
/// 4. For DRAGABLE / PICKUPABLE add a child with a HoldPoint at the spot it is grabbed from.
/// 5. Optional: turn on Trigger On Grab and assign a Grab Target to make something happen when it is grabbed.
/// 6. MouseInteractor or GooseInteractor finds this component and drives Begin/Update/EndInteraction.
/// </summary>
public class InteractionScript : MonoBehaviour
{
    [Header("Data")]
    [Tooltip("Settings for this object, including which interaction mode it uses.")]
    [SerializeField] private InteractableData data;

    [Header("Grab Trigger (DRAGABLE / PICKUPABLE)")]
    [Tooltip("If on, grabbing this object activates the Grab Target (e.g. the radio turns on when picked up).")]
    [SerializeField] private bool triggerTargetOnGrab = false;

    [Tooltip("If on, letting go of this object also activates the Grab Target.")]
    [SerializeField] private bool triggerTargetOnRelease = false;

    [Tooltip("The script activated on grab and/or release, depending on the toggles above.")]
    [SerializeField] private TargetScript grabTarget;

    private InteractableBehavior interactable;
    private DragableBehavior dragable;
    private PickupableBehavior pickupable;
    private HoldPoint[] holdPoints;
    private PlayerHoldPoint activePlayerHoldPoint;

    public bool IsActive { get; private set; }
    public bool IsHovered { get; private set; }

    /// <summary>The HoldPoint being used right now. Null when idle or when the click point is used.</summary>
    public HoldPoint ActiveHoldPoint { get; private set; }

    public InteractionMode Mode => data != null ? data.Mode : InteractionMode.INTERACTABLE;

    public event System.Action<InteractionScript> OnInteractionStarted;
    public event System.Action<InteractionScript> OnInteractionEnded;

    /// <summary>Fired when the mouse starts or stops hovering this object.</summary>
    public event System.Action<bool> OnHoverChanged;

    private void Awake()
    {
        if (data == null)
        {
            Debug.LogWarning("[InteractionScript] No InteractableData assigned, disabling.", this);
            enabled = false;
            return;
        }

        holdPoints = GetComponentsInChildren<HoldPoint>();

        switch (data.Mode)
        {
            case InteractionMode.INTERACTABLE:
                if (!TryGetComponent(out interactable)) DisableMissing(nameof(InteractableBehavior));
                break;

            case InteractionMode.DRAGABLE:
                if (TryGetComponent(out dragable)) dragable.Initialize(data);
                else DisableMissing(nameof(DragableBehavior));
                break;

            case InteractionMode.PICKUPABLE:
                if (TryGetComponent(out pickupable)) pickupable.Initialize(data);
                else DisableMissing(nameof(PickupableBehavior));
                break;
        }
    }

    private void OnDisable()
    {
        EndInteraction();
    }

    /// <summary>Lets the interactor tell the object it is being hovered, so HoldPointHighlight can react.</summary>
    public void SetHovered(bool value)
    {
        if (IsHovered == value) return;

        IsHovered = value;
        OnHoverChanged?.Invoke(value);
    }

    /// <summary>
    /// Starts the interaction. grabWorldPoint is where the object was clicked or touched; the nearest
    /// HoldPoint to it is used. Returns true if it needs the input to stay held (drag/pickup),
    /// false if it finished instantly (interactable) or could not start.
    /// </summary>
    public bool BeginInteraction(PlayerHoldPoint playerHoldPoint, Vector3 grabWorldPoint)
    {
        if (!isActiveAndEnabled || IsActive) return false;

        if (data.Mode == InteractionMode.INTERACTABLE)
        {
            interactable.OnInput();
            OnInteractionStarted?.Invoke(this);
            return false;
        }

        if (playerHoldPoint == null)
        {
            Debug.LogWarning("[InteractionScript] Drag/pickup needs a PlayerHoldPoint.", this);
            return false;
        }

        if (!TryResolveAnchor(grabWorldPoint, out HoldPoint chosenHoldPoint, out Vector3 anchorWorld)) return false;
        if (!playerHoldPoint.TryClaim(this)) return false;

        activePlayerHoldPoint = playerHoldPoint;
        ActiveHoldPoint = chosenHoldPoint;

        if (data.Mode == InteractionMode.DRAGABLE) dragable.BeginDrag(playerHoldPoint, anchorWorld);
        else pickupable.BeginPickup(playerHoldPoint, anchorWorld);

        IsActive = true;

        if (triggerTargetOnGrab) ActivateGrabTarget();
        OnInteractionStarted?.Invoke(this);
        return true;
    }

    /// <summary>Called every frame while the input is held.</summary>
    public void UpdateInteraction()
    {
        if (!IsActive) return;

        if (data.Mode == InteractionMode.DRAGABLE) dragable.Drag();
        else if (data.Mode == InteractionMode.PICKUPABLE) pickupable.Hold();
    }

    /// <summary>Called when the input is released.</summary>
    public void EndInteraction()
    {
        if (!IsActive) return;

        if (data.Mode == InteractionMode.DRAGABLE) dragable.EndDrag();
        else if (data.Mode == InteractionMode.PICKUPABLE) pickupable.Release();

        activePlayerHoldPoint.Release(this);
        activePlayerHoldPoint = null;
        ActiveHoldPoint = null;
        IsActive = false;

        if (triggerTargetOnRelease) ActivateGrabTarget();
        OnInteractionEnded?.Invoke(this);
    }

    /// <summary>World position of the spot the object is currently held by. Falls back to the object's position when idle.</summary>
    public Vector3 GetGrabAnchorWorld()
    {
        if (IsActive && data.Mode == InteractionMode.DRAGABLE) return dragable.AnchorWorld;
        if (IsActive && data.Mode == InteractionMode.PICKUPABLE) return pickupable.AnchorWorld;
        return transform.position;
    }

    /// <summary>Move speed multiplier the goose should use right now (1 when nothing slows it).</summary>
    public float GetMoveSpeedMultiplier()
    {
        if (IsActive && data.Mode == InteractionMode.DRAGABLE) return dragable.GetDragSpeed();
        return 1f;
    }

    /// <summary>Picks the HoldPoint nearest to the click. Falls back to the click point if allowed.</summary>
    private bool TryResolveAnchor(Vector3 grabWorldPoint, out HoldPoint chosen, out Vector3 anchorWorld)
    {
        chosen = null;
        anchorWorld = grabWorldPoint;
        float nearestDistance = float.MaxValue;

        foreach (HoldPoint candidate in holdPoints)
        {
            float distance = (candidate.WorldPosition - grabWorldPoint).sqrMagnitude;
            if (distance >= nearestDistance) continue;

            chosen = candidate;
            nearestDistance = distance;
        }

        if (chosen != null)
        {
            anchorWorld = chosen.WorldPosition;
            return true;
        }

        if (data.UseClickPointIfNoHoldPoint) return true;

        Debug.LogWarning("[InteractionScript] No HoldPoint found on this object and Use Click Point If No Hold Point is off.", this);
        return false;
    }

    private void ActivateGrabTarget()
    {
        if (grabTarget == null)
        {
            Debug.LogWarning("[InteractionScript] Grab trigger is on but no Grab Target is assigned.", this);
            return;
        }

        grabTarget.Activate();
    }

    private void DisableMissing(string behaviorName)
    {
        Debug.LogWarning($"[InteractionScript] Mode is {data.Mode} but {behaviorName} is missing, disabling.", this);
        enabled = false;
    }
}

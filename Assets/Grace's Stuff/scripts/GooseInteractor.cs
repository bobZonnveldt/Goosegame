using UnityEngine;

/// <summary>
/// Lives on the goose. Reads the input, finds the closest InteractionScript and drives it.
///
/// Setup:
/// 1. Add to the goose object.
/// 2. Assign the PlayerHoldPoint (empty child at the beak, no target set so it simply follows the goose).
/// 3. Set the interact key (default left mouse button) and the layers your interactables are on.
/// 4. In your goose movement script, multiply move speed by MoveSpeedMultiplier
///    so dragging heavy objects slows the goose down.
/// 5. The object's HoldPoint is pulled toward the beak, so the goose does not need to snap anything.
/// </summary>
public class GooseInteractor : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The beak hold point used for dragging and carrying.")]
    [SerializeField] private PlayerHoldPoint holdPoint;

    [Header("Input")]
    [Tooltip("Key or mouse button used to interact. Hold it to drag or carry.")]
    [SerializeField] private KeyCode interactKey = KeyCode.Mouse0;

    [Header("Detection")]
    [Tooltip("How far from the goose objects can be interacted with.")]
    [Min(0f)]
    [SerializeField] private float searchRadius = 1.5f;

    [Tooltip("Layers that contain interactable objects.")]
    [SerializeField] private LayerMask interactableLayers = ~0;

    private readonly InputState input = new InputState();
    private InteractionScript activeInteraction;

    /// <summary>Multiply the goose's move speed by this. 1 when nothing is being dragged.</summary>
    public float MoveSpeedMultiplier => activeInteraction != null ? activeInteraction.GetMoveSpeedMultiplier() : 1f;

    public event System.Action<InteractionScript> OnInteractionBegan;
    public event System.Action<InteractionScript> OnInteractionEnded;

    private void Awake()
    {
        if (holdPoint == null)
        {
            Debug.LogWarning("[GooseInteractor] No PlayerHoldPoint assigned, disabling.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        input.Refresh(interactKey);

        if (activeInteraction == null)
        {
            if (input.IsPressed()) TryBeginInteraction();
            return;
        }

        // The interaction may have ended on its own (e.g. the object was disabled).
        if (!activeInteraction.IsActive || !input.isHeld)
        {
            EndActiveInteraction();
            return;
        }

        activeInteraction.UpdateInteraction();
    }

    private void TryBeginInteraction()
    {
        if (!TryFindNearestInteractable(out InteractionScript nearest, out Vector3 grabPoint)) return;

        // Returns true only for drag/pickup, which need to stay active while held.
        if (!nearest.BeginInteraction(holdPoint, grabPoint)) return;

        activeInteraction = nearest;
        OnInteractionBegan?.Invoke(nearest);
    }

    private void EndActiveInteraction()
    {
        InteractionScript ended = activeInteraction;
        activeInteraction = null;

        ended.EndInteraction();
        OnInteractionEnded?.Invoke(ended);
    }

    /// <summary>Finds the closest interactable and the point on it closest to the goose.</summary>
    private bool TryFindNearestInteractable(out InteractionScript nearest, out Vector3 grabPoint)
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, searchRadius, interactableLayers);

        nearest = null;
        grabPoint = Vector3.zero;
        float nearestDistance = float.MaxValue;

        foreach (Collider hit in hits)
        {
            InteractionScript candidate = hit.GetComponentInParent<InteractionScript>();
            if (candidate == null || !candidate.isActiveAndEnabled) continue;

            Vector3 closestPoint = hit.bounds.ClosestPoint(transform.position);
            float distance = (closestPoint - transform.position).sqrMagnitude;
            if (distance >= nearestDistance) continue;

            nearest = candidate;
            grabPoint = closestPoint;
            nearestDistance = distance;
        }

        return nearest != null;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, searchRadius);
    }
}

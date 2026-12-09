using UnityEngine;

/// <summary>
/// Stand-in for the goose while it is being built by someone else. The mouse hovers, clicks, drags and
/// carries interactables through the same InteractionScript / HoldPoint system that GooseInteractor uses.
///
/// Setup:
/// 1. Add to any object in the scene (e.g. an empty "MouseInteractor").
/// 2. Leave View Camera empty to use the Main Camera.
/// 3. Leave Player Hold Point empty to have one created automatically.
/// 4. On grab, the player hold point jumps to the object's HoldPoint and then moves with the mouse,
///    so the object never snaps to the cursor. The mouse moves on a flat plane at the height of the grabbed spot.
/// 5. Remove or disable this once the real goose uses GooseInteractor.
/// </summary>
public class MouseInteractor : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Camera used to cast the mouse ray. Falls back to Camera.main if empty.")]
    [SerializeField] private Camera viewCamera;

    [Tooltip("Optional. If empty, a PlayerHoldPoint object is created automatically.")]
    [SerializeField] private PlayerHoldPoint playerHoldPoint;

    [Header("Input")]
    [Tooltip("Mouse button or key used to interact. Hold it to drag or carry.")]
    [SerializeField] private KeyCode interactKey = KeyCode.Mouse0;

    [Header("Detection")]
    [Tooltip("How far from the camera objects can be picked.")]
    [Min(0f)]
    [SerializeField] private float maxPickDistance = 100f;

    [Tooltip("Layers that contain interactable objects.")]
    [SerializeField] private LayerMask interactableLayers = ~0;

    [Tooltip("If on, objects under the cursor are marked as hovered (shows HoldPointHighlight).")]
    [SerializeField] private bool detectHover = true;

    [Header("Grab")]
    [Tooltip("If on, the player hold point keeps its distance from the cursor from the moment of the grab, so nothing snaps. If off, it follows the cursor exactly.")]
    [SerializeField] private bool keepGrabOffset = true;

    private readonly InputState input = new InputState();
    private InteractionScript activeInteraction;
    private InteractionScript hoveredInteraction;
    private float holdPlaneHeight;
    private Vector3 grabOffset;

    public event System.Action<InteractionScript> OnInteractionBegan;
    public event System.Action<InteractionScript> OnInteractionEnded;

    private void Awake()
    {
        if (viewCamera == null) viewCamera = Camera.main;

        if (viewCamera == null)
        {
            Debug.LogWarning("[MouseInteractor] No camera assigned and no Main Camera found, disabling.", this);
            enabled = false;
            return;
        }

        if (playerHoldPoint == null)
        {
            GameObject holdObject = new GameObject("PlayerHoldPoint");
            playerHoldPoint = holdObject.AddComponent<PlayerHoldPoint>();
        }
    }

    private void OnDisable()
    {
        SetHovered(null);
        if (activeInteraction != null) EndActiveInteraction();
    }

    private void Update()
    {
        input.Refresh(interactKey);
        Ray ray = viewCamera.ScreenPointToRay(input.pointerPosition);

        if (activeInteraction == null)
        {
            UpdateHover(ray);
            if (input.IsPressed()) TryBeginInteraction(ray);
            return;
        }

        // The interaction may have ended on its own (e.g. the object was disabled).
        if (!activeInteraction.IsActive || !input.isHeld)
        {
            EndActiveInteraction();
            return;
        }

        UpdateHoldPointTarget(ray);
        activeInteraction.UpdateInteraction();
    }

    private void UpdateHover(Ray ray)
    {
        if (!detectHover)
        {
            SetHovered(null);
            return;
        }

        SetHovered(RaycastInteraction(ray, out RaycastHit hit));
    }

    private void SetHovered(InteractionScript next)
    {
        if (next == hoveredInteraction) return;

        if (hoveredInteraction != null) hoveredInteraction.SetHovered(false);
        hoveredInteraction = next;
        if (hoveredInteraction != null) hoveredInteraction.SetHovered(true);
    }

    private void TryBeginInteraction(Ray ray)
    {
        InteractionScript candidate = RaycastInteraction(ray, out RaycastHit hit);
        if (candidate == null) return;

        // Returns true only for drag/pickup, which need to stay active while held.
        if (!candidate.BeginInteraction(playerHoldPoint, hit.point)) return;

        activeInteraction = candidate;
        SetHovered(null);

        // The hold point goes to the object's grab spot, so the object does not snap to the cursor.
        Vector3 anchorWorld = candidate.GetGrabAnchorWorld();
        holdPlaneHeight = anchorWorld.y;
        playerHoldPoint.SnapTo(anchorWorld);

        grabOffset = Vector3.zero;
        if (keepGrabOffset && TryGetPlanePoint(ray, out Vector3 cursorPoint))
        {
            grabOffset = anchorWorld - cursorPoint;
        }

        OnInteractionBegan?.Invoke(candidate);
    }

    private void EndActiveInteraction()
    {
        InteractionScript ended = activeInteraction;
        activeInteraction = null;

        ended.EndInteraction();
        OnInteractionEnded?.Invoke(ended);
    }

    /// <summary>Moves the hold point target to where the mouse ray hits the hold plane, plus the grab offset.</summary>
    private void UpdateHoldPointTarget(Ray ray)
    {
        // Ray parallel to the plane or pointing away: keep the last target.
        if (!TryGetPlanePoint(ray, out Vector3 point)) return;

        playerHoldPoint.SetTarget(point + grabOffset);
    }

    private bool TryGetPlanePoint(Ray ray, out Vector3 point)
    {
        Plane holdPlane = new Plane(Vector3.up, new Vector3(0f, holdPlaneHeight, 0f));

        if (holdPlane.Raycast(ray, out float distance))
        {
            point = ray.GetPoint(distance);
            return true;
        }

        point = Vector3.zero;
        return false;
    }

    private InteractionScript RaycastInteraction(Ray ray, out RaycastHit hit)
    {
        if (!Physics.Raycast(ray, out hit, maxPickDistance, interactableLayers, QueryTriggerInteraction.Ignore)) return null;

        InteractionScript candidate = hit.collider.GetComponentInParent<InteractionScript>();
        if (candidate == null || !candidate.isActiveAndEnabled) return null;

        return candidate;
    }
}

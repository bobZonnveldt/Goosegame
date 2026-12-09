using UnityEngine;

/// <summary>
/// What the player's hold point is doing.
/// </summary>
public enum PlayerHoldPointState
{
    Idle,
    Reaching,
    Holding,
    Returning
}

/// <summary>
/// The player's side of a grab (the beak/hand). It rests at its origin on the player's body, travels to
/// an object's HoldPoint when grabbing, and drifts back toward the origin while holding. The held
/// object follows this point, so how slowly it returns decides how hard the object is to drag.
///
/// Setup:
/// 1. Create an empty child of the player at the beak (e.g. slightly in front of the body) and add this component.
///    Keep it outside any waddling model so the origin stays steady. Where you place it is the origin.
/// 2. Assign it to PlayerGrabber.
/// 3. Return speed and leash while holding come from the object's InteractableData.
/// 4. A gizmo shows the hold point (and its origin while playing).
/// </summary>
public class PlayerHoldPoint : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The player's body. The origin is remembered relative to it. Defaults to the parent object.")]
    [SerializeField] private Transform playerBody;

    [Header("Reach")]
    [Tooltip("Speed (m/s) the hold point travels toward an object's HoldPoint when grabbing.")]
    [Min(0.1f)]
    [SerializeField] private float reachSpeed = 12f;

    [Tooltip("How close (metres) the hold point must get before the object is actually grabbed.")]
    [Min(0.001f)]
    [SerializeField] private float reachArriveDistance = 0.05f;

    [Header("Release")]
    [Tooltip("Speed (m/s) the hold point travels back to its origin after letting go.")]
    [Min(0.1f)]
    [SerializeField] private float releaseReturnSpeed = 8f;

    [Header("Gizmo")]
    [Tooltip("Draw the hold point and its origin in the Scene/Game view.")]
    [SerializeField] private bool showGizmo = true;

    [Tooltip("Radius of the gizmo spheres.")]
    [Min(0.01f)]
    [SerializeField] private float gizmoRadius = 0.06f;

    [Tooltip("Color of the gizmo.")]
    [SerializeField] private Color gizmoColor = new Color(1f, 0.4f, 0.1f, 1f);

    private HoldPoint reachTarget;
    private Vector3 originLocal;
    private Vector3 currentPosition;
    private float holdReturnSpeed;
    private float holdLeash;

    public PlayerHoldPointState State { get; private set; } = PlayerHoldPointState.Idle;
    public InteractionScript Occupant { get; private set; }
    public bool IsOccupied => Occupant != null;

    /// <summary>Where the hold point is right now.</summary>
    public Vector3 Position => currentPosition;

    /// <summary>Where the hold point rests, relative to the player's body.</summary>
    public Vector3 OriginWorld => playerBody != null ? playerBody.TransformPoint(originLocal) : transform.position;

    /// <summary>True once the hold point has arrived at the HoldPoint it is reaching for.</summary>
    public bool HasReached =>
        State == PlayerHoldPointState.Reaching &&
        reachTarget != null &&
        (reachTarget.WorldPosition - currentPosition).sqrMagnitude <= reachArriveDistance * reachArriveDistance;

    /// <summary>Fired when an interaction takes the hold point.</summary>
    public event System.Action<InteractionScript> OnClaimed;

    /// <summary>Fired when the hold point is freed again.</summary>
    public event System.Action<InteractionScript> OnReleased;

    private void Awake()
    {
        if (playerBody == null) playerBody = transform.parent;

        if (playerBody == null)
        {
            Debug.LogWarning("[PlayerHoldPoint] No player body assigned and no parent found, disabling.", this);
            enabled = false;
            return;
        }

        originLocal = playerBody.InverseTransformPoint(transform.position);
        currentPosition = transform.position;
    }

    /// <summary>Starts travelling toward an object's HoldPoint.</summary>
    public void ReachFor(HoldPoint target)
    {
        if (target == null)
        {
            Debug.LogWarning("[PlayerHoldPoint] Cannot reach for a null HoldPoint.", this);
            return;
        }

        reachTarget = target;
        State = PlayerHoldPointState.Reaching;
    }

    /// <summary>
    /// Called once the object is grabbed. The hold point now drifts back toward the origin at returnSpeed (m/s)
    /// and can never be further than leash (metres) from it. A leash of 0 means unlimited.
    /// </summary>
    public void BeginHolding(float returnSpeed, float leash)
    {
        holdReturnSpeed = Mathf.Max(0f, returnSpeed);
        holdLeash = Mathf.Max(0f, leash);
        reachTarget = null;
        State = PlayerHoldPointState.Holding;
    }

    /// <summary>Lets go: the hold point travels back to its origin.</summary>
    public void ReleaseToOrigin()
    {
        reachTarget = null;
        State = PlayerHoldPointState.Returning;
    }

    private void LateUpdate()
    {
        float delta = Time.deltaTime;
        Vector3 origin = OriginWorld;

        switch (State)
        {
            case PlayerHoldPointState.Idle:
                currentPosition = origin;
                break;

            case PlayerHoldPointState.Reaching:
                if (reachTarget == null)
                {
                    State = PlayerHoldPointState.Returning;
                    break;
                }

                currentPosition = Vector3.MoveTowards(currentPosition, reachTarget.WorldPosition, reachSpeed * delta);
                break;

            case PlayerHoldPointState.Holding:
                currentPosition = Vector3.MoveTowards(currentPosition, origin, holdReturnSpeed * delta);
                currentPosition = ClampToLeash(currentPosition, origin, holdLeash);
                break;

            case PlayerHoldPointState.Returning:
                currentPosition = Vector3.MoveTowards(currentPosition, origin, releaseReturnSpeed * delta);
                if ((currentPosition - origin).sqrMagnitude < 0.0001f) State = PlayerHoldPointState.Idle;
                break;
        }

        transform.position = currentPosition;
    }

    private static Vector3 ClampToLeash(Vector3 position, Vector3 origin, float leash)
    {
        if (leash <= 0f) return position;

        Vector3 offset = position - origin;
        if (offset.sqrMagnitude <= leash * leash) return position;

        return origin + offset.normalized * leash;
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

    private void OnDrawGizmos()
    {
        if (!showGizmo) return;

        Gizmos.color = gizmoColor;
        Gizmos.DrawSphere(transform.position, gizmoRadius);

        if (!Application.isPlaying || State == PlayerHoldPointState.Idle) return;

        Vector3 origin = OriginWorld;
        Gizmos.DrawWireSphere(origin, gizmoRadius);
        Gizmos.DrawLine(origin, transform.position);
    }
}
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// How a HoldPoint is currently highlighted. Drawn as a gizmo for now.
/// </summary>
public enum HoldPointHighlightState
{
    None,
    Hover,
    Held
}

/// <summary>
/// A grab spot on an interactable: the point it is dragged or picked up from. The player highlights the
/// nearest one it can reach, then its own hold point travels here before the object starts following it.
///
/// Setup:
/// 1. Create an empty child of the interactable at the spot it should be grabbed from (handle, antenna...).
/// 2. Add this component. Add more than one for several grab spots.
/// 3. An InteractionScript must be on this object or one of its parents.
/// 4. The highlight is a gizmo: turn on the Gizmos button in the Game view to see it while playing.
/// </summary>
public class HoldPoint : MonoBehaviour
{
    /// <summary>All enabled hold points in the scene. The player searches this list for something to grab.</summary>
    public static readonly List<HoldPoint> Active = new List<HoldPoint>();

    [Header("Gizmo")]
    [Tooltip("Draw a faint sphere on every hold point, even when nothing is highlighted.")]
    [SerializeField] private bool showIdleGizmo = true;

    [Tooltip("Radius of the gizmo sphere.")]
    [Min(0.01f)]
    [SerializeField] private float gizmoRadius = 0.08f;

    [Tooltip("Multiplier on the radius while highlighted, so the highlight stands out.")]
    [Min(1f)]
    [SerializeField] private float highlightScale = 1.6f;

    [Tooltip("Gizmo color when nothing is highlighted.")]
    [SerializeField] private Color idleColor = new Color(1f, 0.92f, 0.2f, 0.5f);

    [Tooltip("Gizmo color while the player could grab this point (close enough and mouse hovering).")]
    [SerializeField] private Color hoverColor = new Color(0.2f, 1f, 0.9f, 0.85f);

    [Tooltip("Gizmo color while this point is being held.")]
    [SerializeField] private Color heldColor = new Color(1f, 0.55f, 0.1f, 0.85f);

    private InteractionScript owner;

    public HoldPointHighlightState HighlightState { get; private set; }
    public Vector3 WorldPosition => transform.position;

    /// <summary>The InteractionScript this hold point belongs to (found on this object or a parent).</summary>
    public InteractionScript Owner
    {
        get
        {
            if (owner == null) owner = GetComponentInParent<InteractionScript>();
            return owner;
        }
    }

    /// <summary>True if the player may grab this point right now.</summary>
    public bool IsGrabbable => Owner != null && Owner.CanBeGrabbed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Active.Clear();
    }

    private void Awake()
    {
        if (Owner == null)
        {
            Debug.LogWarning("[HoldPoint] No InteractionScript found on this object or a parent, it cannot be grabbed.", this);
        }
    }

    private void OnEnable()
    {
        Active.Add(this);
    }

    private void OnDisable()
    {
        Active.Remove(this);
        HighlightState = HoldPointHighlightState.None;
    }

    public void SetHighlight(HoldPointHighlightState state)
    {
        HighlightState = state;
    }

    private void OnDrawGizmos()
    {
        if (HighlightState == HoldPointHighlightState.None)
        {
            if (!showIdleGizmo) return;

            Gizmos.color = idleColor;
            Gizmos.DrawWireSphere(transform.position, gizmoRadius);
            return;
        }

        Color color = HighlightState == HoldPointHighlightState.Held ? heldColor : hoverColor;
        float radius = gizmoRadius * highlightScale;

        Gizmos.color = color;
        Gizmos.DrawSphere(transform.position, radius);

        color.a = 1f;
        Gizmos.color = color;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
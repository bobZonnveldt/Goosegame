using System.Text;
using UnityEngine;

/// <summary>
/// Lets the player grab objects. When the player's body is close enough to a HoldPoint AND the mouse
/// hovers over it, that HoldPoint is highlighted. Pressing the button sends the player's hold point to it;
/// once it arrives the object starts following the hold point.
///
/// Setup:
/// 1. Add to the player object. Works next to any player controller.
/// 2. Assign the PlayerHoldPoint (empty child of the player at the beak).
/// 3. Leave View Camera empty to use the Main Camera (it needs the MainCamera tag).
/// 4. In your player controller, multiply move speed by MoveSpeedMultiplier so dragging heavy objects slows the player.
/// 5. Interactable-mode objects (the valve) are ignored for now.
/// 6. Debug: the on-screen overlay explains why nothing is highlighted or grabbed. Turn it off once it works.
/// </summary>
public class PlayerGrabber : MonoBehaviour
{
    private enum GrabPhase
    {
        None,
        Reaching,
        Holding
    }

    [Header("References")]
    [Tooltip("Camera used to see where the mouse points. Falls back to Camera.main.")]
    [SerializeField] private Camera viewCamera;

    [Tooltip("The player's body. Distances are measured from here. Defaults to this object.")]
    [SerializeField] private Transform playerBody;

    [Tooltip("The player's hold point (beak/hand).")]
    [SerializeField] private PlayerHoldPoint playerHoldPoint;

    [Header("Input")]
    [Tooltip("Button used to grab. Mouse0 is the left mouse button.")]
    [SerializeField] private KeyCode grabKey = KeyCode.Mouse0;

    [Tooltip("If off, hold the button to keep grabbing and let go to release. If on, press once to grab and again to release.")]
    [SerializeField] private bool toggleGrab = false;

    [Header("Detection")]
    [Tooltip("How close (metres) the player's body must be to a HoldPoint to grab it.")]
    [Min(0f)]
    [SerializeField] private float grabRange = 2f;

    [Tooltip("How close (screen pixels) the mouse must be to a HoldPoint for it to count as hovered.")]
    [Min(0f)]
    [SerializeField] private float hoverPixelRadius = 60f;

    [Header("Reach")]
    [Tooltip("If the HoldPoint gets further than this (metres) from the body while reaching, the grab is cancelled.")]
    [Min(0f)]
    [SerializeField] private float cancelReachDistance = 3.5f;

    [Tooltip("If the hold point has not arrived after this many seconds, the grab is cancelled. 0 = never.")]
    [Min(0f)]
    [SerializeField] private float maxReachTime = 1.5f;

    [Header("Debug")]
    [Tooltip("Show an on-screen readout of what the grabber sees and why a point is or is not grabbable. Turn off once it works.")]
    [SerializeField] private bool showDebugOverlay = true;

    [Tooltip("Log a Console warning with the reason whenever a grab is cancelled.")]
    [SerializeField] private bool logCancelReasons = true;

    private readonly InputState input = new InputState();
    private GrabPhase phase = GrabPhase.None;
    private HoldPoint highlightedPoint;
    private HoldPoint grabbedPoint;
    private InteractionScript activeInteraction;
    private float reachTimer;
    private GUIStyle debugStyle;

    public bool IsGrabbing => phase != GrabPhase.None;

    /// <summary>Multiply the player's move speed by this. 1 when nothing slows it.</summary>
    public float MoveSpeedMultiplier => activeInteraction != null ? activeInteraction.GetMoveSpeedMultiplier() : 1f;

    public event System.Action<InteractionScript> OnGrabbed;
    public event System.Action<InteractionScript> OnReleased;

    private bool ReleaseRequested => toggleGrab ? input.IsPressed() : !input.isHeld;

    private void Awake()
    {
        if (viewCamera == null) viewCamera = Camera.main;
        if (playerBody == null) playerBody = transform;

        if (viewCamera == null)
        {
            Debug.LogWarning("[PlayerGrabber] No camera assigned and no Main Camera found (does your camera have the MainCamera tag?), disabling.", this);
            enabled = false;
            return;
        }

        if (playerHoldPoint == null)
        {
            Debug.LogWarning("[PlayerGrabber] No PlayerHoldPoint assigned, disabling.", this);
            enabled = false;
        }
    }

    private void OnDisable()
    {
        SetHovered(null);

        if (phase == GrabPhase.Holding) EndGrab();
        else if (phase == GrabPhase.Reaching) CancelGrab("the grabber was disabled");
    }

    private void Update()
    {
        input.Refresh(grabKey);

        switch (phase)
        {
            case GrabPhase.None:
                UpdateSearching();
                break;

            case GrabPhase.Reaching:
                UpdateReaching();
                break;

            case GrabPhase.Holding:
                UpdateHolding();
                break;
        }
    }

    private void UpdateSearching()
    {
        SetHovered(FindBestHoldPoint());

        if (highlightedPoint != null && input.IsPressed()) BeginReach(highlightedPoint);
    }

    private void BeginReach(HoldPoint point)
    {
        if (!playerHoldPoint.isActiveAndEnabled)
        {
            Debug.LogWarning("[PlayerGrabber] The PlayerHoldPoint is disabled (check its warning in the Console), so it cannot reach.", this);
            return;
        }

        grabbedPoint = point;
        highlightedPoint = null;
        reachTimer = 0f;

        grabbedPoint.SetHighlight(HoldPointHighlightState.Held);
        playerHoldPoint.ReachFor(grabbedPoint);
        phase = GrabPhase.Reaching;
    }

    private void UpdateReaching()
    {
        reachTimer += Time.deltaTime;

        if (grabbedPoint == null || !grabbedPoint.IsGrabbable)
        {
            CancelGrab("the HoldPoint is gone or can no longer be grabbed");
            return;
        }

        if (ReleaseRequested)
        {
            CancelGrab("the button was released before the hold point arrived (hold it until the object follows)");
            return;
        }

        float distanceToBody = (grabbedPoint.WorldPosition - playerBody.position).magnitude;
        if (distanceToBody > cancelReachDistance)
        {
            CancelGrab($"the HoldPoint is {distanceToBody:F1} m from the body (limit {cancelReachDistance:F1} m)");
            return;
        }

        if (maxReachTime > 0f && reachTimer > maxReachTime)
        {
            CancelGrab("the hold point did not arrive in time (is the PlayerHoldPoint moving?)");
            return;
        }

        if (!playerHoldPoint.HasReached) return;

        // The hold point arrived, so now the object starts following it.
        InteractionScript script = grabbedPoint.Owner;
        if (!script.BeginInteraction(playerHoldPoint, grabbedPoint))
        {
            CancelGrab("the object refused the grab (look for a warning from InteractionScript or the behavior)");
            return;
        }

        activeInteraction = script;
        playerHoldPoint.BeginHolding(script.GetHoldReturnSpeed(), script.GetHoldLeash());
        phase = GrabPhase.Holding;
        OnGrabbed?.Invoke(script);
    }

    private void UpdateHolding()
    {
        if (activeInteraction == null || !activeInteraction.IsActive || ReleaseRequested)
        {
            EndGrab();
            return;
        }

        activeInteraction.UpdateInteraction();
    }

    /// <summary>Lets go of the held object and sends the hold point home.</summary>
    private void EndGrab()
    {
        InteractionScript ended = activeInteraction;
        if (ended != null && ended.IsActive) ended.EndInteraction();

        playerHoldPoint.ReleaseToOrigin();
        ClearGrabState();

        if (ended != null) OnReleased?.Invoke(ended);
    }

    /// <summary>Gives up before the object was grabbed and sends the hold point home.</summary>
    private void CancelGrab(string reason)
    {
        if (logCancelReasons) Debug.LogWarning($"[PlayerGrabber] Grab cancelled: {reason}.", this);

        playerHoldPoint.ReleaseToOrigin();
        ClearGrabState();
    }

    private void ClearGrabState()
    {
        if (grabbedPoint != null) grabbedPoint.SetHighlight(HoldPointHighlightState.None);

        grabbedPoint = null;
        activeInteraction = null;
        phase = GrabPhase.None;
    }

    /// <summary>Finds the HoldPoint that is both close to the body and under the mouse. The one nearest the mouse wins.</summary>
    private HoldPoint FindBestHoldPoint()
    {
        Vector2 mouse = input.pointerPosition;
        float rangeSqr = grabRange * grabRange;

        HoldPoint best = null;
        float bestDistance = hoverPixelRadius;

        foreach (HoldPoint candidate in HoldPoint.Active)
        {
            if (!candidate.IsGrabbable) continue;
            if ((candidate.WorldPosition - playerBody.position).sqrMagnitude > rangeSqr) continue;

            Vector3 screen = viewCamera.WorldToScreenPoint(candidate.WorldPosition);
            if (screen.z <= 0f) continue;

            float distance = Vector2.Distance(mouse, screen);
            if (distance > bestDistance) continue;

            best = candidate;
            bestDistance = distance;
        }

        return best;
    }

    private void SetHovered(HoldPoint next)
    {
        if (next == highlightedPoint) return;

        if (highlightedPoint != null) highlightedPoint.SetHighlight(HoldPointHighlightState.None);
        highlightedPoint = next;
        if (highlightedPoint != null) highlightedPoint.SetHighlight(HoldPointHighlightState.Hover);
    }

    private void OnGUI()
    {
        if (!showDebugOverlay) return;

        if (debugStyle == null)
        {
            debugStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.UpperLeft };
            debugStyle.normal.textColor = Color.white;
        }

        Rect area = new Rect(10f, 10f, 620f, 190f);
        GUI.Box(area, GUIContent.none);
        GUI.Label(new Rect(area.x + 8f, area.y + 6f, area.width - 16f, area.height - 12f), BuildDiagnostics(), debugStyle);
    }

    /// <summary>Explains what the grabber sees, so a point that cannot be grabbed shows its reason.</summary>
    private string BuildDiagnostics()
    {
        StringBuilder text = new StringBuilder();
        text.AppendLine($"PlayerGrabber: {phase} | hold point: {playerHoldPoint.State}");
        text.AppendLine($"Mouse: {input.pointerPosition} | cursor lock: {Cursor.lockState}");
        text.AppendLine($"HoldPoints registered: {HoldPoint.Active.Count}");

        if (HoldPoint.Active.Count == 0)
        {
            text.AppendLine("-> None found. Add a HoldPoint component to a child of the object you want to grab.");
        }
        else
        {
            HoldPoint nearest = FindNearestToBody();
            float bodyDistance = (nearest.WorldPosition - playerBody.position).magnitude;

            text.AppendLine($"Nearest to body: {Describe(nearest)}");
            text.AppendLine($"  distance to body: {bodyDistance:F1} m (range {grabRange:F1}) {(bodyDistance <= grabRange ? "OK" : "TOO FAR")}");

            Vector3 screen = viewCamera.WorldToScreenPoint(nearest.WorldPosition);
            if (screen.z <= 0f)
            {
                text.AppendLine("  mouse: the point is behind the camera");
            }
            else
            {
                float pixels = Vector2.Distance(input.pointerPosition, screen);
                text.AppendLine($"  mouse distance: {pixels:F0} px (radius {hoverPixelRadius:F0}) {(pixels <= hoverPixelRadius ? "OK" : "TOO FAR")}");
            }

            text.AppendLine($"  grabbable: {GrabbableReason(nearest)}");
        }

        text.AppendLine($"Highlighted: {(highlightedPoint != null ? Describe(highlightedPoint) : "none")}");
        return text.ToString();
    }

    private HoldPoint FindNearestToBody()
    {
        HoldPoint nearest = null;
        float nearestDistance = float.MaxValue;

        foreach (HoldPoint candidate in HoldPoint.Active)
        {
            float distance = (candidate.WorldPosition - playerBody.position).sqrMagnitude;
            if (distance >= nearestDistance) continue;

            nearest = candidate;
            nearestDistance = distance;
        }

        return nearest;
    }

    private static string Describe(HoldPoint point)
    {
        string owner = point.Owner != null ? point.Owner.name : point.transform.root.name;
        return $"{owner}/{point.name}";
    }

    private static string GrabbableReason(HoldPoint point)
    {
        InteractionScript owner = point.Owner;

        if (owner == null) return "no, there is no InteractionScript on this object or a parent";
        if (!owner.isActiveAndEnabled) return "no, the InteractionScript is disabled (check the Console for a warning)";
        if (owner.IsActive) return "no, it is already being held";
        if (owner.Mode == InteractionMode.INTERACTABLE) return "no, its mode is INTERACTABLE (not grabbable yet)";
        return "yes";
    }

    private void OnDrawGizmosSelected()
    {
        Transform body = playerBody != null ? playerBody : transform;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(body.position, grabRange);
    }
}
using UnityEngine;

/// <summary>
/// DRAGABLE mode: the object is pulled along the floor from its HoldPoint by a spring, so it turns
/// and trails behind the player's hold point instead of sliding rigidly (e.g. the cooler).
///
/// Setup:
/// 1. Add to the object together with an InteractionScript and a Collider (Rigidbody is added automatically).
/// 2. Add a child with a HoldPoint where it should be grabbed (the handle).
/// 3. Use an InteractableData asset with mode DRAGABLE. All feel settings live there.
/// 4. A physics material with some friction on the floor makes the turning more believable.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class DragableBehavior : MonoBehaviour
{
    private InteractableData data;
    private Rigidbody body;
    private PlayerHoldPoint playerHoldPoint;
    private SpringJoint joint;
    private Vector3 anchorLocal;
    private Vector3 holdPosition;
    private float dragHeight;
    private bool isDragging;

    private float originalMass;
    private float originalLinearDamping;
    private float originalAngularDamping;
    private RigidbodyConstraints originalConstraints;

    /// <summary>World position of the grabbed spot. Follows the object as it moves and turns.</summary>
    public Vector3 AnchorWorld => transform.TransformPoint(anchorLocal);

    /// <summary>Called once by InteractionScript so the behavior can read its settings.</summary>
    public void Initialize(InteractableData interactableData)
    {
        data = interactableData;
        body = GetComponent<Rigidbody>();
    }

    public void BeginDrag(PlayerHoldPoint point, Vector3 anchorWorld)
    {
        if (data == null || point == null)
        {
            Debug.LogWarning("[DragableBehavior] Missing data or hold point, cannot start drag.", this);
            return;
        }

        if (isDragging) return;

        playerHoldPoint = point;
        anchorLocal = transform.InverseTransformPoint(anchorWorld);
        holdPosition = anchorWorld;
        dragHeight = anchorWorld.y;

        originalMass = body.mass;
        originalLinearDamping = GrabPhysics.GetLinearDamping(body);
        originalAngularDamping = GrabPhysics.GetAngularDamping(body);
        originalConstraints = body.constraints;

        if (data.ApplyWeightAsMass) body.mass = Mathf.Max(0.01f, data.Weight);
        if (data.LockTilt) body.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        GrabPhysics.SetLinearDamping(body, data.DragLinearDamping);
        GrabPhysics.SetAngularDamping(body, data.DragAngularDamping);

        joint = GrabPhysics.CreateJoint(body, anchorLocal, anchorWorld, data.DragSpring, data.DragDampingRatio, data.DragSlack);
        body.WakeUp();
        isDragging = true;
    }

    /// <summary>Reads where the player's hold point is. The pull itself is applied in FixedUpdate.</summary>
    public void Drag()
    {
        if (!isDragging) return;

        holdPosition = playerHoldPoint.Position;

        // Keep the pull at the height the object was grabbed, so it stays on the floor.
        if (data.ConstrainDragToFloor) holdPosition.y = dragHeight;
    }

    public void EndDrag()
    {
        if (!isDragging) return;

        isDragging = false;

        if (joint != null) Destroy(joint);
        joint = null;

        body.mass = originalMass;
        body.constraints = originalConstraints;
        GrabPhysics.SetLinearDamping(body, originalLinearDamping);
        GrabPhysics.SetAngularDamping(body, originalAngularDamping);

        if (data.StopOnRelease)
        {
            GrabPhysics.SetVelocity(body, Vector3.zero);
            body.angularVelocity = Vector3.zero;
        }
    }

    /// <summary>Multiplier the player should apply to its move speed while dragging this object.</summary>
    public float GetDragSpeed()
    {
        if (data == null) return 1f;
        return Mathf.Clamp(data.DragSpeedMultiplier / Mathf.Max(data.Weight, 1f), 0.1f, 1f);
    }

    private void FixedUpdate()
    {
        if (!isDragging || joint == null) return;

        GrabPhysics.SetJointTarget(joint, AnchorWorld, holdPosition, data.MaxDragStretch);
        LimitSpeed();
    }

    private void LimitSpeed()
    {
        if (data.MaxDragSpeed <= 0f) return;

        Vector3 velocity = GrabPhysics.GetVelocity(body);
        Vector3 planar = new Vector3(velocity.x, 0f, velocity.z);
        if (planar.sqrMagnitude <= data.MaxDragSpeed * data.MaxDragSpeed) return;

        planar = planar.normalized * data.MaxDragSpeed;
        GrabPhysics.SetVelocity(body, new Vector3(planar.x, velocity.y, planar.z));
    }
}
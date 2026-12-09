using UnityEngine;

/// <summary>
/// PICKUPABLE mode: the object is lifted by its HoldPoint and hangs and swings from it, keeping the
/// pose it had on the floor instead of snapping into a preset carry pose (e.g. the radio).
///
/// Setup:
/// 1. Add to the object together with an InteractionScript and a Collider (Rigidbody is added automatically).
/// 2. Add a child with a HoldPoint where it should be picked up from (antenna, handle...).
/// 3. Use an InteractableData asset with mode PICKUPABLE. All feel settings live there.
/// 4. To make something happen on pickup (music on), use the Grab Trigger on the InteractionScript.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PickupableBehavior : MonoBehaviour
{
    private InteractableData data;
    private Rigidbody body;
    private Collider[] colliders;
    private PlayerHoldPoint playerHoldPoint;
    private SpringJoint joint;
    private Vector3 anchorLocal;
    private Vector3 holdPosition;
    private Quaternion heldRotation;
    private float liftProgress;
    private bool isCarried;

    private float originalMass;
    private float originalLinearDamping;
    private float originalAngularDamping;
    private bool originalUseGravity;

    public bool IsCarried => isCarried;

    /// <summary>World position of the grabbed spot. Follows the object as it swings.</summary>
    public Vector3 AnchorWorld => transform.TransformPoint(anchorLocal);

    /// <summary>Called once by InteractionScript so the behavior can read its settings.</summary>
    public void Initialize(InteractableData interactableData)
    {
        data = interactableData;
        body = GetComponent<Rigidbody>();
        colliders = GetComponentsInChildren<Collider>();
    }

    public void BeginPickup(PlayerHoldPoint point, Vector3 anchorWorld)
    {
        if (data == null || point == null)
        {
            Debug.LogWarning("[PickupableBehavior] Missing data or hold point, cannot pick up.", this);
            return;
        }

        if (isCarried) return;

        playerHoldPoint = point;
        anchorLocal = transform.InverseTransformPoint(anchorWorld);
        holdPosition = anchorWorld;
        heldRotation = body.rotation;
        liftProgress = 0f;

        originalMass = body.mass;
        originalLinearDamping = GrabPhysics.GetLinearDamping(body);
        originalAngularDamping = GrabPhysics.GetAngularDamping(body);
        originalUseGravity = body.useGravity;

        if (data.ApplyWeightAsMass) body.mass = Mathf.Max(0.01f, data.Weight);
        GrabPhysics.SetLinearDamping(body, data.CarryLinearDamping);
        GrabPhysics.SetAngularDamping(body, data.SwingAngularDamping);
        body.useGravity = data.UseGravityWhileCarried;
        if (data.DisableCollidersWhileCarried) SetCollidersEnabled(false);

        joint = GrabPhysics.CreateJoint(body, anchorLocal, anchorWorld, data.PickupSpring, data.PickupDampingRatio, data.PickupSlack);
        body.WakeUp();
        isCarried = true;
    }

    /// <summary>Advances the lift and reads where the player's hold point is. The pull is applied in FixedUpdate.</summary>
    public void Hold()
    {
        if (!isCarried) return;

        if (data.LiftDuration <= 0f) liftProgress = 1f;
        else liftProgress = Mathf.MoveTowards(liftProgress, 1f, Time.deltaTime / data.LiftDuration);

        float lift = data.CarryHeight * Mathf.SmoothStep(0f, 1f, liftProgress);
        holdPosition = playerHoldPoint.Position + Vector3.up * lift;
    }

    public void Release()
    {
        if (!isCarried) return;

        isCarried = false;

        if (joint != null) Destroy(joint);
        joint = null;

        body.mass = originalMass;
        body.useGravity = originalUseGravity;
        GrabPhysics.SetLinearDamping(body, originalLinearDamping);
        GrabPhysics.SetAngularDamping(body, originalAngularDamping);
        if (data.DisableCollidersWhileCarried) SetCollidersEnabled(true);
    }

    private void FixedUpdate()
    {
        if (!isCarried || joint == null) return;

        GrabPhysics.SetJointTarget(joint, AnchorWorld, holdPosition, data.MaxPickupStretch);

        if (data.KeepGrabbedRotation) ApplyRotationHold();
    }

    /// <summary>Gently turns the object back toward the orientation it had when it was grabbed.</summary>
    private void ApplyRotationHold()
    {
        Quaternion delta = heldRotation * Quaternion.Inverse(body.rotation);
        delta.ToAngleAxis(out float angle, out Vector3 axis);

        if (angle > 180f) angle -= 360f;
        if (float.IsInfinity(axis.x) || Mathf.Abs(angle) < 0.01f) return;

        Vector3 torque = axis * (angle * Mathf.Deg2Rad * data.RotationStiffness) - body.angularVelocity * data.RotationDamping;
        body.AddTorque(torque, ForceMode.Acceleration);
    }

    private void SetCollidersEnabled(bool value)
    {
        foreach (Collider col in colliders)
        {
            col.enabled = value;
        }
    }
}

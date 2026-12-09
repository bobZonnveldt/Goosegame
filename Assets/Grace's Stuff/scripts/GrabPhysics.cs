using UnityEngine;

/// <summary>
/// Shared physics helpers for DragableBehavior and PickupableBehavior.
///
/// Setup:
/// - Not a component, nothing to add to the scene.
/// - Handles the Unity 6 Rigidbody renames (drag > linearDamping, angularDrag > angularDamping, velocity > linearVelocity).
/// - CreateJoint builds the spring that connects an object's HoldPoint to the player's hold point.
///   The joint is connected to the world, so its target is moved by setting connectedAnchor each FixedUpdate.
/// </summary>
public static class GrabPhysics
{
    public static float GetLinearDamping(Rigidbody body)
    {
#if UNITY_6000_0_OR_NEWER
        return body.linearDamping;
#else
        return body.drag;
#endif
    }

    public static void SetLinearDamping(Rigidbody body, float value)
    {
#if UNITY_6000_0_OR_NEWER
        body.linearDamping = value;
#else
        body.drag = value;
#endif
    }

    public static float GetAngularDamping(Rigidbody body)
    {
#if UNITY_6000_0_OR_NEWER
        return body.angularDamping;
#else
        return body.angularDrag;
#endif
    }

    public static void SetAngularDamping(Rigidbody body, float value)
    {
#if UNITY_6000_0_OR_NEWER
        body.angularDamping = value;
#else
        body.angularDrag = value;
#endif
    }

    public static Vector3 GetVelocity(Rigidbody body)
    {
#if UNITY_6000_0_OR_NEWER
        return body.linearVelocity;
#else
        return body.velocity;
#endif
    }

    public static void SetVelocity(Rigidbody body, Vector3 value)
    {
#if UNITY_6000_0_OR_NEWER
        body.linearVelocity = value;
#else
        body.velocity = value;
#endif
    }

    /// <summary>
    /// Adds a spring that pulls the point anchorLocal (in the object's local space) toward targetWorld.
    /// The damper is derived from the damping ratio and the body's current mass, so it feels the same for any weight.
    /// Call after the mass has been set.
    /// </summary>
    public static SpringJoint CreateJoint(Rigidbody body, Vector3 anchorLocal, Vector3 targetWorld, float spring, float dampingRatio, float slack)
    {
        SpringJoint joint = body.gameObject.AddComponent<SpringJoint>();
        joint.autoConfigureConnectedAnchor = false;
        joint.anchor = anchorLocal;
        joint.connectedAnchor = targetWorld;
        joint.spring = spring;
        joint.damper = 2f * dampingRatio * Mathf.Sqrt(spring * body.mass);
        joint.minDistance = 0f;
        joint.maxDistance = Mathf.Max(0f, slack);
        joint.tolerance = 0.005f;
        return joint;
    }

    /// <summary>
    /// Moves the joint's target to desiredWorld, but never further than maxStretch from the anchor
    /// (0 = no limit). The stretch limit acts as a cap on the pulling force.
    /// </summary>
    public static void SetJointTarget(SpringJoint joint, Vector3 anchorWorld, Vector3 desiredWorld, float maxStretch)
    {
        Vector3 offset = desiredWorld - anchorWorld;

        if (maxStretch > 0f && offset.sqrMagnitude > maxStretch * maxStretch)
        {
            offset = offset.normalized * maxStretch;
        }

        joint.connectedAnchor = anchorWorld + offset;
    }
}

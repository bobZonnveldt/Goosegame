using UnityEngine;

/// <summary>
/// Goose-game style camera: one fixed viewing angle that loosely follows the player and zooms in and out.
///
/// Setup:
/// 1. Add to the Camera object and assign the player as Target.
/// 2. Pick the angle (Pitch / Yaw), the zoom distances and the follow feel.
/// 3. Scroll the mouse wheel to zoom. Optional zoom keys can be set too.
/// 4. Make player movement relative to this camera (GoosePlayerController does this).
/// </summary>
public class GooseCamera : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("What the camera follows (the player).")]
    [SerializeField] private Transform target;

    [Tooltip("Offset from the target's pivot that the camera looks at (e.g. up to the body).")]
    [SerializeField] private Vector3 focusOffset = new Vector3(0f, 0.6f, 0f);

    [Header("Angle")]
    [Tooltip("How far the camera looks down, in degrees.")]
    [Range(10f, 89f)]
    [SerializeField] private float pitch = 50f;

    [Tooltip("Compass direction the camera looks toward, in degrees.")]
    [Range(-180f, 180f)]
    [SerializeField] private float yaw = 35f;

    [Header("Zoom")]
    [Tooltip("Distance from the focus point when the game starts.")]
    [Min(0.1f)]
    [SerializeField] private float startDistance = 12f;

    [Tooltip("Closest the camera can zoom in.")]
    [Min(0.1f)]
    [SerializeField] private float minDistance = 5f;

    [Tooltip("Furthest the camera can zoom out.")]
    [Min(0.1f)]
    [SerializeField] private float maxDistance = 22f;

    [Tooltip("How much one notch of the scroll wheel changes the distance.")]
    [Min(0f)]
    [SerializeField] private float scrollZoomSpeed = 2f;

    [Tooltip("Seconds the zoom takes to settle. 0 = instant.")]
    [Min(0f)]
    [SerializeField] private float zoomSmoothTime = 0.15f;

    [Tooltip("Optional key that zooms in while held.")]
    [SerializeField] private KeyCode zoomInKey = KeyCode.None;

    [Tooltip("Optional key that zooms out while held.")]
    [SerializeField] private KeyCode zoomOutKey = KeyCode.None;

    [Tooltip("Zoom speed (metres per second) of the optional keys.")]
    [Min(0f)]
    [SerializeField] private float keyZoomSpeed = 8f;

    [Header("Follow")]
    [Tooltip("Seconds the camera takes to catch up with the target. Higher = looser.")]
    [Min(0f)]
    [SerializeField] private float followSmoothTime = 0.35f;

    [Tooltip("The target can wander this far (metres, sideways) before the camera starts to follow. 0 = always follow.")]
    [Min(0f)]
    [SerializeField] private float deadZoneRadius = 0.75f;

    private Vector3 focusAnchor;
    private Vector3 focusPosition;
    private Vector3 focusVelocity;
    private float targetDistance;
    private float currentDistance;
    private float zoomVelocity;

    private void OnValidate()
    {
        maxDistance = Mathf.Max(maxDistance, minDistance);
        startDistance = Mathf.Clamp(startDistance, minDistance, maxDistance);
    }

    private void Start()
    {
        SnapToTarget();
    }

    private void LateUpdate()
    {
        if (target == null) return;

        UpdateZoom();
        UpdateFocus();
        ApplyTransform();
    }

    /// <summary>Jumps straight to the target with no smoothing. Call after teleporting the player.</summary>
    public void SnapToTarget()
    {
        if (target == null)
        {
            Debug.LogWarning("[GooseCamera] No target assigned.", this);
            return;
        }

        targetDistance = Mathf.Clamp(startDistance, minDistance, maxDistance);
        currentDistance = targetDistance;
        zoomVelocity = 0f;

        focusAnchor = target.position + focusOffset;
        focusPosition = focusAnchor;
        focusVelocity = Vector3.zero;

        ApplyTransform();
    }

    private void UpdateZoom()
    {
        float keyInput = 0f;
        if (Input.GetKey(zoomInKey)) keyInput -= 1f;
        if (Input.GetKey(zoomOutKey)) keyInput += 1f;

        targetDistance -= Input.mouseScrollDelta.y * scrollZoomSpeed;
        targetDistance += keyInput * keyZoomSpeed * Time.deltaTime;
        targetDistance = Mathf.Clamp(targetDistance, minDistance, maxDistance);

        currentDistance = zoomSmoothTime <= 0f
            ? targetDistance
            : Mathf.SmoothDamp(currentDistance, targetDistance, ref zoomVelocity, zoomSmoothTime);
    }

    private void UpdateFocus()
    {
        Vector3 desired = target.position + focusOffset;

        // Dead zone: the anchor only moves once the target leaves a circle around it.
        Vector3 sideways = desired - focusAnchor;
        sideways.y = 0f;

        float distance = sideways.magnitude;
        if (distance > deadZoneRadius)
        {
            focusAnchor += sideways / distance * (distance - deadZoneRadius);
        }

        focusAnchor.y = desired.y;

        focusPosition = followSmoothTime <= 0f
            ? focusAnchor
            : Vector3.SmoothDamp(focusPosition, focusAnchor, ref focusVelocity, followSmoothTime);
    }

    private void ApplyTransform()
    {
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        transform.rotation = rotation;
        transform.position = focusPosition - rotation * Vector3.forward * currentDistance;
    }
}

using UnityEngine;

/// <summary>
/// Optional goose-style movement: camera-relative, weighty acceleration, a smooth turn toward where
/// you are going, walk and run, and a waddle. Use it, or just copy the speed multiplier line into your own controller.
///
/// Setup:
/// 1. Add to the player (a CharacterController is added automatically).
/// 2. Assign the PlayerGrabber so dragging heavy objects slows the player down.
/// 3. Optional: assign the model root as Visual Root so it waddles. Keep the PlayerHoldPoint outside it.
/// 4. Uses the legacy Input class (Horizontal / Vertical axes and the Run Key).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class GoosePlayerController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Camera that movement is relative to. Falls back to Camera.main.")]
    [SerializeField] private Transform cameraTransform;

    [Tooltip("Optional. Its MoveSpeedMultiplier slows the player while dragging.")]
    [SerializeField] private PlayerGrabber grabber;

    [Tooltip("Optional model root that waddles while moving.")]
    [SerializeField] private Transform visualRoot;

    [Header("Movement")]
    [Tooltip("Walking speed (m/s).")]
    [Min(0f)]
    [SerializeField] private float walkSpeed = 2.5f;

    [Tooltip("Running speed (m/s) while the run key is held.")]
    [Min(0f)]
    [SerializeField] private float runSpeed = 5f;

    [Tooltip("Key held to run.")]
    [SerializeField] private KeyCode runKey = KeyCode.LeftShift;

    [Tooltip("How fast the player speeds up (m/s per second). Lower = heavier.")]
    [Min(0.1f)]
    [SerializeField] private float acceleration = 14f;

    [Tooltip("How fast the player slows down (m/s per second).")]
    [Min(0.1f)]
    [SerializeField] private float deceleration = 18f;

    [Tooltip("How fast the player turns toward the move direction (degrees per second).")]
    [Min(0f)]
    [SerializeField] private float turnSpeed = 540f;

    [Header("Gravity")]
    [Tooltip("Gravity applied to the player (negative = down).")]
    [SerializeField] private float gravity = -20f;

    [Header("Waddle")]
    [Tooltip("Side-to-side sway of the model at full speed, in degrees.")]
    [Min(0f)]
    [SerializeField] private float waddleAngle = 8f;

    [Tooltip("Waddles per second at run speed.")]
    [Min(0f)]
    [SerializeField] private float waddleFrequency = 1.6f;

    [Tooltip("Height (metres) of the little hop in each waddle at full speed.")]
    [Min(0f)]
    [SerializeField] private float waddleBob = 0.03f;

    private CharacterController controller;
    private Vector3 horizontalVelocity;
    private float verticalVelocity;
    private float waddlePhase;
    private Vector3 visualBasePosition;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;

        if (cameraTransform == null)
        {
            Debug.LogWarning("[GoosePlayerController] No camera assigned and no Main Camera found, disabling.", this);
            enabled = false;
            return;
        }

        if (visualRoot != null) visualBasePosition = visualRoot.localPosition;
    }

    private void Update()
    {
        float delta = Time.deltaTime;

        Vector2 move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        move = Vector2.ClampMagnitude(move, 1f);

        Vector3 forward = cameraTransform.forward;
        forward.y = 0f;
        forward.Normalize();

        Vector3 right = cameraTransform.right;
        right.y = 0f;
        right.Normalize();

        Vector3 desiredDirection = forward * move.y + right * move.x;
        bool hasInput = desiredDirection.sqrMagnitude > 0.0001f;

        float speed = Input.GetKey(runKey) ? runSpeed : walkSpeed;
        if (grabber != null) speed *= grabber.MoveSpeedMultiplier;

        Vector3 desiredVelocity = hasInput ? desiredDirection.normalized * speed * move.magnitude : Vector3.zero;
        float rate = hasInput ? acceleration : deceleration;
        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, desiredVelocity, rate * delta);

        if (hasInput)
        {
            Quaternion targetRotation = Quaternion.LookRotation(desiredDirection.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * delta);
        }

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * delta;

        controller.Move((horizontalVelocity + Vector3.up * verticalVelocity) * delta);

        UpdateWaddle(delta);
    }

    private void UpdateWaddle(float delta)
    {
        if (visualRoot == null) return;

        float speedRatio = runSpeed > 0f ? Mathf.Clamp01(horizontalVelocity.magnitude / runSpeed) : 0f;
        waddlePhase += delta * waddleFrequency * speedRatio * Mathf.PI * 2f;

        float sway = Mathf.Sin(waddlePhase);
        visualRoot.localRotation = Quaternion.Euler(0f, 0f, sway * waddleAngle * speedRatio);
        visualRoot.localPosition = visualBasePosition + Vector3.up * Mathf.Abs(sway) * waddleBob * speedRatio;
    }
}

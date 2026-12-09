using UnityEngine;

/// <summary>
/// ScriptableObject holding the settings of one interactable object type.
///
/// Setup:
/// 1. Right-click in Project > Create > Interaction > Interactable Data.
/// 2. Pick the mode and fill in only the sections that match it.
/// 3. Assign the asset to the InteractionScript on the object.
/// 4. Spring = how tightly the object follows the player's hold point (higher = tighter, lower = looser and swingier).
///    Damping Ratio = 0 keeps bouncing, 1 settles without overshoot.
///    Slack = distance the hold point can move before the object is pulled at all.
///    Max Stretch = how far the spring can be stretched, which also caps the pulling force.
///    Return Speed = how fast the player's hold point drifts back to its origin while holding.
///    Leash = the furthest the hold point may be from its origin while holding (0 = unlimited).
/// </summary>
[CreateAssetMenu(fileName = "NewInteractableData", menuName = "Interaction/Interactable Data")]
public class InteractableData : ScriptableObject
{
    [Header("General")]
    [Tooltip("Which interaction this object supports.")]
    [SerializeField] private InteractionMode mode = InteractionMode.INTERACTABLE;

    [Header("Physics")]
    [Tooltip("How heavy the object is. Heavier objects lag more and slow the player down more while dragging.")]
    [Min(0f)]
    [SerializeField] private float weight = 1f;

    [Tooltip("If on, the Rigidbody's mass is set to Weight while the object is held (and restored afterwards).")]
    [SerializeField] private bool applyWeightAsMass = true;

    [Header("Drag Settings (DRAGABLE)")]
    [Tooltip("Spring strength pulling the HoldPoint toward the player's hold point.")]
    [Min(0f)]
    [SerializeField] private float dragSpring = 60f;

    [Tooltip("Spring damping. Low = loose and wobbly, high = stiff and heavy.")]
    [Range(0f, 2f)]
    [SerializeField] private float dragDampingRatio = 0.8f;

    [Tooltip("Distance (metres) the hold point can move before the object starts being pulled.")]
    [Min(0f)]
    [SerializeField] private float dragSlack = 0f;

    [Tooltip("Maximum spring stretch (metres). Limits the pulling force. 0 = no limit.")]
    [Min(0f)]
    [SerializeField] private float maxDragStretch = 1.5f;

    [Tooltip("Maximum horizontal speed (m/s) of the object while dragged. 0 = no limit.")]
    [Min(0f)]
    [SerializeField] private float maxDragSpeed = 5f;

    [Tooltip("Pull only sideways at the height the object was grabbed, so a hold point that rises toward the beak never lifts it off the floor.")]
    [SerializeField] private bool constrainDragToFloor = true;

    [Tooltip("Freeze X/Z rotation while dragged so the object stays upright and only turns around its Y axis.")]
    [SerializeField] private bool lockTilt = true;

    [Tooltip("Rigidbody linear damping while dragged. Higher = the object stops sooner (floor friction feel).")]
    [Min(0f)]
    [SerializeField] private float dragLinearDamping = 1.5f;

    [Tooltip("Rigidbody angular damping while dragged. Higher = turns less wildly.")]
    [Min(0f)]
    [SerializeField] private float dragAngularDamping = 3f;

    [Tooltip("If on, the object stops dead when released. If off, it keeps sliding with its momentum.")]
    [SerializeField] private bool stopOnRelease = false;

    [Tooltip("Speed (m/s) the player's hold point drifts back to its origin while dragging. Keep it low: the object is hard to bring home.")]
    [Min(0f)]
    [SerializeField] private float dragReturnSpeed = 0.5f;

    [Tooltip("If on, Drag Return Speed is divided by Weight (never below 1), so heavier objects resist even more.")]
    [SerializeField] private bool weightSlowsReturn = true;

    [Tooltip("Furthest (metres) the hold point may be from its origin while dragging. The player pulls the object once it is reached. 0 = unlimited.")]
    [Min(0f)]
    [SerializeField] private float dragLeash = 2f;

    [Tooltip("Base multiplier on the player's move speed while dragging, before weight is applied.")]
    [Range(0.1f, 1f)]
    [SerializeField] private float dragSpeedMultiplier = 0.6f;

    [Header("Pickup Settings (PICKUPABLE)")]
    [Tooltip("Speed (m/s) the player's hold point drifts back to its origin while carrying. After that the object hangs from the origin.")]
    [Min(0f)]
    [SerializeField] private float pickupReturnSpeed = 2f;

    [Tooltip("Furthest (metres) the hold point may be from its origin while carrying, so the object trails the player by at most this much. 0 = unlimited.")]
    [Min(0f)]
    [SerializeField] private float pickupLeash = 1.5f;

    [Tooltip("Extra height (metres) the object is lifted above the player's hold point. 0 = hangs exactly from it.")]
    [Min(0f)]
    [SerializeField] private float carryHeight = 0f;

    [Tooltip("Seconds the extra lift takes, so the object rises smoothly instead of snapping up. 0 = instant.")]
    [Min(0f)]
    [SerializeField] private float liftDuration = 0.35f;

    [Tooltip("Spring strength holding the object up from its HoldPoint.")]
    [Min(0f)]
    [SerializeField] private float pickupSpring = 300f;

    [Tooltip("Spring damping while carried. Low = bouncier, high = stiffer.")]
    [Range(0f, 2f)]
    [SerializeField] private float pickupDampingRatio = 0.5f;

    [Tooltip("Distance (metres) the hold point can move before the carried object is pulled.")]
    [Min(0f)]
    [SerializeField] private float pickupSlack = 0f;

    [Tooltip("Maximum spring stretch (metres) while carried. Limits the pulling force. 0 = no limit.")]
    [Min(0f)]
    [SerializeField] private float maxPickupStretch = 1f;

    [Tooltip("Rigidbody linear damping while carried.")]
    [Min(0f)]
    [SerializeField] private float carryLinearDamping = 0.2f;

    [Tooltip("Rigidbody angular damping while carried. Lower = swings longer.")]
    [Min(0f)]
    [SerializeField] private float swingAngularDamping = 0.5f;

    [Tooltip("If on, gravity keeps pulling the carried object so it hangs and swings from its HoldPoint.")]
    [SerializeField] private bool useGravityWhileCarried = true;

    [Tooltip("If on, the object's colliders are turned off while carried so it never bumps into things.")]
    [SerializeField] private bool disableCollidersWhileCarried = false;

    [Tooltip("If on, the object tries to keep the orientation it had when grabbed instead of swinging freely.")]
    [SerializeField] private bool keepGrabbedRotation = false;

    [Tooltip("How strongly the object returns to its grabbed orientation (only with Keep Grabbed Rotation).")]
    [Min(0f)]
    [SerializeField] private float rotationStiffness = 6f;

    [Tooltip("Damping of that rotation (only with Keep Grabbed Rotation).")]
    [Min(0f)]
    [SerializeField] private float rotationDamping = 2f;

    public InteractionMode Mode => mode;

    public float Weight => weight;
    public bool ApplyWeightAsMass => applyWeightAsMass;

    public float DragSpring => dragSpring;
    public float DragDampingRatio => dragDampingRatio;
    public float DragSlack => dragSlack;
    public float MaxDragStretch => maxDragStretch;
    public float MaxDragSpeed => maxDragSpeed;
    public bool ConstrainDragToFloor => constrainDragToFloor;
    public bool LockTilt => lockTilt;
    public float DragLinearDamping => dragLinearDamping;
    public float DragAngularDamping => dragAngularDamping;
    public bool StopOnRelease => stopOnRelease;
    public float DragReturnSpeed => dragReturnSpeed;
    public bool WeightSlowsReturn => weightSlowsReturn;
    public float DragLeash => dragLeash;
    public float DragSpeedMultiplier => dragSpeedMultiplier;

    public float PickupReturnSpeed => pickupReturnSpeed;
    public float PickupLeash => pickupLeash;
    public float CarryHeight => carryHeight;
    public float LiftDuration => liftDuration;
    public float PickupSpring => pickupSpring;
    public float PickupDampingRatio => pickupDampingRatio;
    public float PickupSlack => pickupSlack;
    public float MaxPickupStretch => maxPickupStretch;
    public float CarryLinearDamping => carryLinearDamping;
    public float SwingAngularDamping => swingAngularDamping;
    public bool UseGravityWhileCarried => useGravityWhileCarried;
    public bool DisableCollidersWhileCarried => disableCollidersWhileCarried;
    public bool KeepGrabbedRotation => keepGrabbedRotation;
    public float RotationStiffness => rotationStiffness;
    public float RotationDamping => rotationDamping;
}
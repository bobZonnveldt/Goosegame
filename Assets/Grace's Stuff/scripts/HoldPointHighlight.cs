using UnityEngine;

/// <summary>
/// Marks an interactable's HoldPoint: shows up when the mouse hovers the object (so you can see
/// where it can be grabbed) and stays visible in another color while the object is held.
///
/// Setup:
/// 1. Add to the same object as a HoldPoint (which sits under an InteractionScript).
/// 2. Optional: assign your own marker (ring, sprite...) as a child of this object, or a prefab.
///    If left empty, a small sphere is created automatically.
/// 3. Pick the colors. Colors need a material with a _BaseColor or _Color property.
/// </summary>
[RequireComponent(typeof(HoldPoint))]
public class HoldPointHighlight : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Optional marker object. Use a child of this object or a prefab. If empty, a sphere is created.")]
    [SerializeField] private GameObject highlightVisual;

    [Header("Visibility")]
    [Tooltip("Show the marker while the mouse hovers the object.")]
    [SerializeField] private bool showOnHover = true;

    [Tooltip("Show the marker while the object is being dragged or carried.")]
    [SerializeField] private bool showWhileHeld = true;

    [Tooltip("While held, only show the marker on the HoldPoint that is actually being used.")]
    [SerializeField] private bool showOnlyUsedPointWhileHeld = true;

    [Header("Colors")]
    [Tooltip("Marker color while hovering.")]
    [SerializeField] private Color hoverColor = Color.white;

    [Tooltip("Marker color while the object is held.")]
    [SerializeField] private Color heldColor = new Color(1f, 0.85f, 0.2f);

    [Header("Fallback Sphere")]
    [Tooltip("Radius of the automatically created sphere.")]
    [Min(0.005f)]
    [SerializeField] private float fallbackRadius = 0.08f;

    private HoldPoint holdPoint;
    private InteractionScript interaction;
    private Renderer[] renderers;

    private void Awake()
    {
        holdPoint = GetComponent<HoldPoint>();
        interaction = GetComponentInParent<InteractionScript>();

        if (interaction == null)
        {
            Debug.LogWarning("[HoldPointHighlight] No InteractionScript found on a parent object, disabling.", this);
            enabled = false;
            return;
        }

        if (highlightVisual == null)
        {
            highlightVisual = CreateFallbackVisual();
        }
        else if (!highlightVisual.scene.IsValid())
        {
            // A prefab asset was assigned, so spawn a copy under this object.
            highlightVisual = Instantiate(highlightVisual, transform);
        }
        else if (highlightVisual.transform.parent != transform)
        {
            Debug.LogWarning("[HoldPointHighlight] The highlight visual is not a child of this object, so it will not follow the hold point.", this);
        }

        renderers = highlightVisual.GetComponentsInChildren<Renderer>();
    }

    private void OnEnable()
    {
        interaction.OnHoverChanged += HandleHoverChanged;
        interaction.OnInteractionStarted += HandleInteractionChanged;
        interaction.OnInteractionEnded += HandleInteractionChanged;
        Refresh();
    }

    private void OnDisable()
    {
        interaction.OnHoverChanged -= HandleHoverChanged;
        interaction.OnInteractionStarted -= HandleInteractionChanged;
        interaction.OnInteractionEnded -= HandleInteractionChanged;
    }

    private void HandleHoverChanged(bool isHovered)
    {
        Refresh();
    }

    private void HandleInteractionChanged(InteractionScript script)
    {
        Refresh();
    }

    private void Refresh()
    {
        bool visible;
        Color color;

        if (interaction.IsActive)
        {
            visible = showWhileHeld && (!showOnlyUsedPointWhileHeld || interaction.ActiveHoldPoint == holdPoint);
            color = heldColor;
        }
        else
        {
            visible = showOnHover && interaction.IsHovered;
            color = hoverColor;
        }

        highlightVisual.SetActive(visible);
        if (!visible) return;

        foreach (Renderer rend in renderers)
        {
            Material mat = rend.material;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        }
    }

    private GameObject CreateFallbackVisual()
    {
        GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere.name = "HoldPointHighlightSphere";

        // Remove the collider so the marker never blocks the mouse raycast.
        Collider sphereCollider = sphere.GetComponent<Collider>();
        if (sphereCollider != null) Destroy(sphereCollider);

        sphere.transform.SetParent(transform, false);
        sphere.transform.localPosition = Vector3.zero;

        // Compensate the parent's scale so the radius is in metres.
        Vector3 parentScale = transform.lossyScale;
        float diameter = fallbackRadius * 2f;
        sphere.transform.localScale = new Vector3(
            parentScale.x != 0f ? diameter / parentScale.x : diameter,
            parentScale.y != 0f ? diameter / parentScale.y : diameter,
            parentScale.z != 0f ? diameter / parentScale.z : diameter);

        return sphere;
    }
}

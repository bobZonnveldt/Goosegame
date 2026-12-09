using UnityEngine;

/// <summary>
/// A grab spot on an interactable: the point the object is dragged or picked up from.
/// The player's hold point connects to this one.
///
/// Setup:
/// 1. Create an empty child of the interactable at the spot it should be grabbed from
///    (cooler handle, radio antenna, rim...) and add this component.
/// 2. Add more than one for several grab spots. The one nearest to the click is used.
/// 3. Optional: add HoldPointHighlight to the same object to show the spot on hover and while held.
/// 4. With no HoldPoint, the object is grabbed where it was clicked (see Interactable Data).
/// </summary>
public class HoldPoint : MonoBehaviour
{
    
    [Header("Gizmo")]
    [Tooltip("Size of the sphere drawn in the Scene view.")]
    [Min(0.01f)]
    [SerializeField] private float gizmoRadius = 0.08f;

    [Tooltip("Color of the sphere drawn in the Scene view.")]
    [SerializeField] private Color gizmoColor = Color.yellow;

    public Vector3 WorldPosition => transform.position;

    void Awake()
    {
        Debug.Log("Holdpointishere");
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = gizmoColor;
        Gizmos.DrawWireSphere(transform.position, gizmoRadius);
    }
}
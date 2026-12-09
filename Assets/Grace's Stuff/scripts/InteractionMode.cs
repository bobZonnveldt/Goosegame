/// <summary>
/// Which kind of interaction an object supports.
///
/// Setup:
/// - Not a component. Chosen per object through an InteractableData asset.
/// - INTERACTABLE: press once to trigger a TargetScript (valve).
/// - DRAGABLE: hold to drag the object behind the beak (cooler).
/// - PICKUPABLE: hold to carry the object in the beak (radio).
/// </summary>
public enum InteractionMode
{
    INTERACTABLE,
    DRAGABLE,
    PICKUPABLE
}

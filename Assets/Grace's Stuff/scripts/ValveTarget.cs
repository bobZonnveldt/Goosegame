using System.Collections;
using UnityEngine;

/// <summary>
/// A valve that spins its wheel and toggles between open and closed.
///
/// Setup:
/// 1. Add to the valve object (or any object in the scene).
/// 2. Assign the wheel transform that should spin.
/// 3. Optional: assign a ParticleSystem (water/steam) that plays while open.
/// 4. Assign this component to the InteractableBehavior on the valve.
/// </summary>
public class ValveTarget : TargetScript
{
    [Header("References")]
    [Tooltip("The wheel/handle transform that spins when the valve is toggled.")]
    [SerializeField] private Transform valveWheel;

    [Tooltip("Optional effect that plays while the valve is open.")]
    [SerializeField] private ParticleSystem flowEffect;

    [Header("Settings")]
    [Tooltip("Local axis the wheel rotates around.")]
    [SerializeField] private Vector3 turnAxis = Vector3.up;

    [Tooltip("Degrees the wheel turns per toggle.")]
    [SerializeField] private float turnDegrees = 360f;

    [Tooltip("Seconds the turn takes.")]
    [Min(0.01f)]
    [SerializeField] private float turnDuration = 0.6f;

    public bool IsOpen { get; private set; }

    /// <summary>Fired after each toggle with the new open state.</summary>
    public event System.Action<bool> OnValveToggled;

    private Coroutine turnRoutine;

    public override void Activate()
    {
        if (valveWheel == null)
        {
            Debug.LogWarning("[ValveTarget] No valve wheel assigned.", this);
            return;
        }

        IsOpen = !IsOpen;

        if (turnRoutine != null) StopCoroutine(turnRoutine);
        turnRoutine = StartCoroutine(TurnRoutine(IsOpen ? turnDegrees : -turnDegrees));

        if (flowEffect != null)
        {
            if (IsOpen) flowEffect.Play();
            else flowEffect.Stop();
        }

        OnValveToggled?.Invoke(IsOpen);
    }

    private IEnumerator TurnRoutine(float degrees)
    {
        float elapsed = 0f;
        float turned = 0f;

        while (elapsed < turnDuration)
        {
            elapsed += Time.deltaTime;
            float target = degrees * Mathf.Clamp01(elapsed / turnDuration);
            valveWheel.Rotate(turnAxis, target - turned, Space.Self);
            turned = target;
            yield return null;
        }

        turnRoutine = null;
    }
}

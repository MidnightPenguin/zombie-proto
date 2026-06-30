using UnityEngine;

/// <summary>
/// Translates the player's movement state into a current noise radius.
/// This is the stub the whole "noise economy" plugs into: zombies will later
/// query nearby NoiseEmitters (or receive noise events) to decide where to go.
///
/// Gunshots / thrown objects / breaking glass will raise a one-shot noise burst
/// far larger than footstep noise — that comes later. For now this gives the
/// player a continuous footstep-noise footprint you can SEE in the scene view,
/// which is the whole point of making noise "spatial and legible."
/// </summary>
[RequireComponent(typeof(PlayerMotor))]
public class NoiseEmitter : MonoBehaviour
{
    [Header("Footstep noise radius (metres) per state")]
    [SerializeField] private float idleRadius = 0f;
    [SerializeField] private float crouchRadius = 1.5f;
    [SerializeField] private float walkRadius = 6f;
    [SerializeField] private float sprintRadius = 14f;

    [Header("Smoothing")]
    [SerializeField] private float lerpSpeed = 8f;

    /// <summary>Current footstep noise radius. Zombies will read this.</summary>
    public float CurrentRadius { get; private set; }

    private PlayerMotor _motor;

    private void Awake() => _motor = GetComponent<PlayerMotor>();

    private void Update()
    {
        float target = _motor.State switch
        {
            PlayerMotor.MoveState.Crouching => crouchRadius,
            PlayerMotor.MoveState.Walking   => walkRadius,
            PlayerMotor.MoveState.Sprinting => sprintRadius,
            _                               => idleRadius
        };
        CurrentRadius = Mathf.Lerp(CurrentRadius, target, lerpSpeed * Time.deltaTime);
    }

    // Draws the live noise footprint in the scene view so you can tune it by eye.
    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, Application.isPlaying ? CurrentRadius : walkRadius);
    }
}

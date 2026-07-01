using UnityEngine;
using UnityEngine.AI; // NavMeshAgent

/// <summary>
/// Base zombie: perception (sight + hearing), NavMesh pursuit, melee attack,
/// death via the existing RagdollController, and driving an Animator "Speed"
/// float so Idle/Walk switch based on actual movement.
///
/// Perception is TUNABLE VALUES, not subclasses — a "type" is a preset of these
/// numbers. Blind = sightRange 0. Eagle-eye = huge sightRange. Deaf brute =
/// hearingEnabled false. Real subclasses are for zombies whose *behaviour*
/// differs (crawler, screamer), not just their stats.
///
/// Hearing reuses the player's NoiseEmitter: heard when distance < current noise
/// radius, so crouching sneaks past and gunfire/sprinting draws them.
///
/// Requires a NavMeshAgent and a RagdollController on the same object.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(RagdollController))]
public class ZombieBase : MonoBehaviour
{
    private enum State { Idle, Chase, Attack, Dead }

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 1.0f;
    [Tooltip("How fast he turns to face his path. Lower = less swivelly.")]
    [SerializeField] private float turnSpeed = 120f;

    [Header("Animation")]
    [Tooltip("Animator. Auto-found in children if left empty.")]
    [SerializeField] private Animator animator;
    [Tooltip("Float parameter that drives Idle<->Walk transitions.")]
    [SerializeField] private string speedParam = "Speed";
    [Tooltip("Let the walk animation's own (variable) forward motion move him, so his speed matches his steps instead of gliding. Requires Apply Root Motion ON.")]
    [SerializeField] private bool useRootMotion = false;

    [Header("Sight")]
    [Tooltip("0 = blind. How far it can see.")]
    [SerializeField] private float sightRange = 15f;
    [Tooltip("Total vision cone width in degrees (e.g. 120 = 60 each side).")]
    [SerializeField] private float sightAngle = 120f;
    [Tooltip("Layers that block vision (walls). Player should NOT be on these.")]
    [SerializeField] private LayerMask sightBlockers = ~0;

    [Header("Hearing")]
    [SerializeField] private bool hearingEnabled = true;
    [Tooltip("Multiplies the player's noise radius. >1 = sharp ears, <1 = dull.")]
    [SerializeField] private float hearingSensitivity = 1f;

    [Header("Attack")]
    [SerializeField] private float attackRange = 1.6f;
    [SerializeField] private float attackDamage = 12f;
    [SerializeField] private float attackInterval = 1.2f;

    [Header("Chase memory")]
    [Tooltip("Keeps chasing this long after losing the player, heading to last known spot.")]
    [SerializeField] private float loseInterestTime = 5f;

    private State _state = State.Idle;
    private NavMeshAgent _agent;
    private RagdollController _ragdoll;
    private Transform _player;
    private NoiseEmitter _playerNoise;
    private PlayerHealth _playerHealth;

    private Vector3 _lastKnownPos;
    private float _lostSightAt = -999f;
    private float _lastAttackAt = -999f;

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _ragdoll = GetComponent<RagdollController>();
        if (animator == null) animator = GetComponentInChildren<Animator>();

        _agent.speed = moveSpeed;
        _agent.angularSpeed = turnSpeed;

        // With root motion, the ANIMATION moves him (variable speed per step) and
        // the AGENT only steers. updatePosition=false stops the agent from also
        // translating him, which is what caused the constant-glide mismatch.
        if (useRootMotion && animator != null)
            _agent.updatePosition = false;

        var playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            _player = playerObj.transform;
            _playerNoise = playerObj.GetComponent<NoiseEmitter>();
            _playerHealth = playerObj.GetComponent<PlayerHealth>();
        }
    }

    private void Update()
    {
        if (_state == State.Dead || _player == null) return;

        DriveAnimator();

        bool perceives = CanSeePlayer() || CanHearPlayer();
        if (perceives)
        {
            _lastKnownPos = _player.position;
            _lostSightAt = Time.time;
        }

        switch (_state)
        {
            case State.Idle:
                if (perceives) _state = State.Chase;
                break;
            case State.Chase:
                Chase(perceives);
                break;
            case State.Attack:
                Attack();
                break;
        }
    }

    // Feed his real speed into the Animator so Idle/Walk switch automatically.
    private void DriveAnimator()
    {
        if (animator == null || string.IsNullOrEmpty(speedParam)) return;
        // Horizontal speed only (ignore any vertical), normalised isn't needed —
        // the transition threshold just checks > 0.1.
        Vector3 v = _agent.velocity;
        v.y = 0f;
        animator.SetFloat(speedParam, v.magnitude);
    }

    // Root motion drives actual movement: take the animation's proposed motion
    // (which carries the variable per-step velocity) and move him with it, then
    // sync the agent so it keeps pathing from his real position.
    private void OnAnimatorMove()
    {
        if (!useRootMotion || animator == null) return;

        // Read the animation's FORWARD movement this frame. We project the root
        // delta onto the character's facing and only keep forward motion — this
        // discards the big BACKWARD jump the clip produces at its loop seam
        // (the cause of the "snaps back to start" bug) while preserving the
        // variable per-step pace within the cycle.
        Vector3 rootDelta = animator.deltaPosition;
        float forward = Vector3.Dot(rootDelta, transform.forward);
        if (forward < 0f) forward = 0f; // ignore the loop-reset backstep

        // Steer in the agent's desired direction; move at the animation's pace.
        Vector3 dir = _agent.enabled ? _agent.desiredVelocity.normalized : transform.forward;
        transform.position += dir * forward;

        // Keep the agent's internal position synced to his real position.
        if (_agent.enabled) _agent.nextPosition = transform.position;
    }

    // ---- Perception ----

    private bool CanSeePlayer()
    {
        if (sightRange <= 0f) return false;

        Vector3 toPlayer = _player.position - transform.position;
        float dist = toPlayer.magnitude;
        if (dist > sightRange) return false;

        float angle = Vector3.Angle(transform.forward, toPlayer);
        if (angle > sightAngle * 0.5f) return false;

        if (Physics.Raycast(transform.position + Vector3.up, toPlayer.normalized, out RaycastHit hit, sightRange, sightBlockers))
        {
            if (!hit.collider.transform.IsChildOf(_player) && hit.collider.transform != _player)
                return false;
        }
        return true;
    }

    private bool CanHearPlayer()
    {
        if (!hearingEnabled || _playerNoise == null) return false;
        float dist = Vector3.Distance(transform.position, _player.position);
        return dist <= _playerNoise.CurrentRadius * hearingSensitivity;
    }

    // ---- Behaviour ----

    private void Chase(bool perceives)
    {
        float dist = Vector3.Distance(transform.position, _player.position);

        if (dist <= attackRange)
        {
            _agent.ResetPath();
            _state = State.Attack;
            return;
        }

        _agent.SetDestination(perceives ? _player.position : _lastKnownPos);

        if (!perceives && Time.time - _lostSightAt > loseInterestTime)
            _state = State.Idle;
    }

    private void Attack()
    {
        float dist = Vector3.Distance(transform.position, _player.position);
        if (dist > attackRange)
        {
            _state = State.Chase;
            return;
        }

        Vector3 look = _player.position - transform.position;
        look.y = 0f;
        if (look.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), 5f * Time.deltaTime);

        if (Time.time - _lastAttackAt >= attackInterval)
        {
            _lastAttackAt = Time.time;
            if (_playerHealth != null) _playerHealth.TakeDamage(attackDamage);
        }
    }

    // ---- Death ----

    public void Die(Vector3 force, Vector3 hitPoint)
    {
        if (_state == State.Dead) return;
        _state = State.Dead;
        _agent.enabled = false;
        _ragdoll.Activate(force, hitPoint);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 fwd = transform.forward * sightRange;
        Gizmos.DrawRay(transform.position, Quaternion.Euler(0, sightAngle * 0.5f, 0) * fwd);
        Gizmos.DrawRay(transform.position, Quaternion.Euler(0, -sightAngle * 0.5f, 0) * fwd);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}

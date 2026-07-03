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
    private enum State { Idle, Chase, Attack, Downed, Dead }

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 1.0f;
    [Tooltip("How fast he turns to face his path. Lower = less swivelly.")]
    [SerializeField] private float turnSpeed = 120f;

    [Header("Animation")]
    [Tooltip("Animator. Auto-found in children if left empty.")]
    [SerializeField] private Animator animator;
    [Tooltip("Float parameter that drives Idle<->Walk transitions.")]
    [SerializeField] private string speedParam = "Speed";
    [Tooltip("Bool parameter set true when the zombie is downed (crawling).")]
    [SerializeField] private string downedParam = "Downed";
    [Tooltip("Let the walk animation's own (variable) forward motion move him, so his speed matches his steps instead of gliding. Requires Apply Root Motion ON.")]
    [SerializeField] private bool useRootMotion = true;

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

    [Header("Downed / crawl")]
    [Tooltip("Crawl speed once a leg is destroyed.")]
    [SerializeField] private float crawlSpeed = 0.6f;
    [Tooltip("Attack range while crawling (usually shorter — he's on the floor).")]
    [SerializeField] private float crawlAttackRange = 1.3f;

    [Header("Damage model")]
    [Tooltip("Torso (non-head) hits needed to kill.")]
    [SerializeField] private int torsoHitsToKill = 4;

    [Header("Chase memory")]
    [Tooltip("Keeps chasing this long after losing the player, heading to last known spot.")]
    [SerializeField] private float loseInterestTime = 5f;

    private State _state = State.Idle;
    private NavMeshAgent _agent;
    private RagdollController _ragdoll;
    private Transform _player;
    private NoiseEmitter _playerNoise;
    private PlayerHealth _playerHealth;

    private int _torsoHits;
    private int _legsLost;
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
            case State.Downed:
                Crawl(perceives);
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

    /// <summary>Reveal the player and enter pursuit (or keep crawling toward
    /// them if already downed). Called when the zombie is hit.</summary>
    private void Alert()
    {
        if (_player == null || _state == State.Dead) return;
        _lastKnownPos = _player.position;
        _lostSightAt = Time.time;
        if (_state == State.Idle)
            _state = State.Chase;
        // If Downed, he stays Downed but now has a fresh destination via _lastKnownPos.
    }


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

    private void Crawl(bool perceives)
    {
        float dist = Vector3.Distance(transform.position, _player.position);

        if (dist <= crawlAttackRange)
        {
            // Attack from the floor (reuse the normal attack cadence/damage).
            AttackTarget();
            return;
        }

        _agent.SetDestination(perceives ? _player.position : _lastKnownPos);
    }

    private void Attack()
    {
        float dist = Vector3.Distance(transform.position, _player.position);
        if (dist > attackRange)
        {
            _state = State.Chase;
            return;
        }
        AttackTarget();
    }

    // Shared attack: face the player and deal damage on the interval.
    private void AttackTarget()
    {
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

    // ---- Taking hits ----

    /// <summary>
    /// Route a hit by which bone it landed on.
    ///   Head/Neck -> death.
    ///   Arm       -> that arm goes limp (dangles), zombie keeps coming.
    ///   Leg       -> that leg goes limp (collapses); loses ability to stand
    ///                cleanly. (Crawl locomotion comes in the next tier.)
    ///   Torso     -> chip damage toward death.
    /// Mixamo bone names: Head, Neck, LeftArm/ForeArm/Hand, LeftUpLeg/Leg/Foot,
    /// Hips/Spine/Spine1/Spine2/Chest.
    /// </summary>
    public void ReceiveHit(Collider hitCollider, Vector3 force, Vector3 hitPoint)
    {
        if (_state == State.Dead)
        {
            _ragdoll.Activate(force, hitPoint); // already down — shove the corpse
            return;
        }

        // Getting hit is the loudest "I'm here" signal there is: alert him to the
        // player's position and force pursuit, even if he never saw/heard you.
        Alert();

        string bone = hitCollider.name.ToLower();

        // Head shot: instant kill.
        if (bone.Contains("head") || bone.Contains("neck"))
        {
            Die(force, hitPoint);
            return;
        }

        // Arm: go limp from the upper-arm bone down.
        if (bone.Contains("arm") || bone.Contains("hand"))
        {
            Transform armRoot = FindBoneUp(hitCollider.transform, "arm", "fore", "shoulder");
            if (IsSafeLimbRoot(armRoot))
                _ragdoll.SetLimbLimp(armRoot, force, hitPoint);
            return;
        }

        // Leg: go limp from the thigh (UpLeg) down. "upleg" contains "leg", so
        // find the thigh explicitly as the chain root so the WHOLE leg limps.
        if (bone.Contains("leg") || bone.Contains("foot"))
        {
            Transform legRoot = FindBoneUp(hitCollider.transform, "upleg", null, null);
            if (IsSafeLimbRoot(legRoot))
                LoseLeg(legRoot, force, hitPoint);
            return;
        }

        // Torso (hips/spine/chest): pure chip damage. NEVER limp a torso bone —
        // everything is parented below the spine/hips, so limping one cascades
        // the whole body into physics (instant "death" + solver explosions).
        _torsoHits++;
        if (_torsoHits >= torsoHitsToKill)
            Die(force, hitPoint);
        // else: just a hit registered; add a flinch effect later if desired.
    }

    private void LoseLeg(Transform legRoot, Vector3 force, Vector3 hitPoint)
    {
        _legsLost++;

        // A zombie doesn't hop on one leg — the first destroyed leg drops him.
        // Option A: he collapses to an animation-driven crawl (no physics-limp
        // legs fighting the crawl anim). A quick knock reads as the collapse.
        if (_state != State.Downed && _state != State.Dead)
            GoDowned(force, hitPoint);
    }

    private void GoDowned(Vector3 force, Vector3 hitPoint)
    {
        _state = State.Downed;
        _agent.speed = crawlSpeed;

        // Hand the whole body back to animation (the crawl anim drives it),
        // clearing any limp limbs so they don't fight the crawl.
        _ragdoll.SetAnimatedMode();

        if (animator != null && !string.IsNullOrEmpty(downedParam))
            animator.SetBool(downedParam, true);
    }

    // A limb root must be an actual arm/leg bone, never a torso/root bone —
    // limping a torso bone would cascade the whole body into physics.
    private bool IsSafeLimbRoot(Transform t)
    {
        if (t == null) return false;
        string n = t.name.ToLower();
        if (n.Contains("spine") || n.Contains("hips") || n.Contains("chest")
            || n.Contains("neck") || n.Contains("head"))
            return false;
        return n.Contains("arm") || n.Contains("leg");
    }

    // Walk up from the hit bone to the first ancestor whose name contains
    // 'want' but not the excluded substrings. Returns that transform, or the
    // hit bone itself if none matches.
    private Transform FindBoneUp(Transform hitBone, string want, string not1, string not2)
    {
        Transform t = hitBone;
        while (t != null)
        {
            string n = t.name.ToLower();
            bool ok = n.Contains(want)
                      && (not1 == null || !n.Contains(not1))
                      && (not2 == null || !n.Contains(not2));
            if (ok) return t;
            t = t.parent;
        }
        return hitBone;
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

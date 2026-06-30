using UnityEngine;

/// <summary>
/// The two-mode body, straight from the design: every bone is either
///   ANIMATED (kinematic) — the Animator drives it, colliders track the pose,
///                          raycasts hit where you see the body; or
///   PHYSICS  (non-kinematic) — the bone falls and swings on its joint.
///
/// Alive = animated mode. Dead = physics mode + impact force = sack of bricks.
///
/// Put this on the zombie ROOT (same object as the Animator). It finds all the
/// ragdoll rigidbodies in the children automatically.
/// </summary>
[RequireComponent(typeof(Animator))]
public class RagdollController : MonoBehaviour
{
    private Animator _animator;
    private Rigidbody[] _bodies;
    private bool _isRagdoll;

    public bool IsRagdoll => _isRagdoll;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        _bodies = GetComponentsInChildren<Rigidbody>();
        SetAnimatedMode(); // start alive — this is also what fixes the raycast
    }

    /// <summary>
    /// Alive. Bones are kinematic, so the Animator drives them and the physics
    /// colliders are forced to follow the animated pose. This is why the raycast
    /// now hits the body instead of passing through to the wall behind it.
    /// </summary>
    public void SetAnimatedMode()
    {
        _animator.enabled = true;
        foreach (var rb in _bodies)
            rb.isKinematic = true;
        _isRagdoll = false;
    }

    /// <summary>
    /// Dead. Cut the animation, hand every bone to physics, and dump the shot's
    /// force in at the point of impact so it gets knocked the way it was hit.
    /// Calling this again on an already-downed body just adds more force.
    /// </summary>
    public void Activate(Vector3 force, Vector3 hitPoint)
    {
        if (!_isRagdoll)
        {
            _animator.enabled = false;
            foreach (var rb in _bodies)
                rb.isKinematic = false;
            _isRagdoll = true;
        }

        ApplyForceAt(force, hitPoint);
    }

    // Push the bone nearest the impact point, at that point — so a head shot
    // snaps the head, a leg shot kicks the leg. Cheap stand-in until per-bone
    // reactions (head = destroy, legs = crawl) get built on top.
    private void ApplyForceAt(Vector3 force, Vector3 hitPoint)
    {
        Rigidbody nearest = null;
        float best = float.MaxValue;
        foreach (var rb in _bodies)
        {
            float d = (rb.worldCenterOfMass - hitPoint).sqrMagnitude;
            if (d < best) { best = d; nearest = rb; }
        }
        if (nearest != null)
            nearest.AddForceAtPosition(force, hitPoint, ForceMode.Impulse);
    }
}

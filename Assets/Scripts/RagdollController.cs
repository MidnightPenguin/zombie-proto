using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The two-mode body, plus PARTIAL ragdoll (a single limb going limp while the
/// rest keeps animating).
///
/// Full death: disable the Animator, all bones -> physics, apply force.
/// Limp limb: keep the Animator running, but flip ONE bone chain to physics.
///   The catch: the Animator keeps writing to those bones and fights physics.
///   Fix: each frame we snapshot the limb's physics pose in Update (after the
///   physics step, before the Animator writes) and re-assert it in LateUpdate
///   (after the Animator writes). So physics wins for limp bones, animation wins
///   for everything else. That's what makes an arm dangle from a still-walking body.
///
/// Put this on the zombie root (with the Animator).
/// </summary>
[RequireComponent(typeof(Animator))]
public class RagdollController : MonoBehaviour
{
    private Animator _animator;
    private Rigidbody[] _bodies;
    private bool _isRagdoll;

    // Limp (partial) bones and their snapshotted physics poses.
    private readonly List<Rigidbody> _limp = new();
    private readonly HashSet<Rigidbody> _limpSet = new();
    private readonly List<Transform> _limpTf = new();
    private readonly List<Vector3> _limpPos = new();
    private readonly List<Quaternion> _limpRot = new();

    public bool IsRagdoll => _isRagdoll;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        _bodies = GetComponentsInChildren<Rigidbody>();
        SetAnimatedMode();
    }

    // Snapshot limp bones' physics poses AFTER the physics step, BEFORE the Animator.
    private void Update()
    {
        if (_isRagdoll || _limp.Count == 0) return;
        _limpPos.Clear(); _limpRot.Clear();
        for (int i = 0; i < _limpTf.Count; i++)
        {
            _limpPos.Add(_limpTf[i].position);
            _limpRot.Add(_limpTf[i].rotation);
        }
    }

    // Re-assert those poses AFTER the Animator has written, so physics wins for limp bones.
    private void LateUpdate()
    {
        if (_isRagdoll || _limpTf.Count == 0 || _limpPos.Count != _limpTf.Count) return;
        for (int i = 0; i < _limpTf.Count; i++)
            _limpTf[i].SetPositionAndRotation(_limpPos[i], _limpRot[i]);
    }

    public void SetAnimatedMode()
    {
        _animator.enabled = true;
        foreach (var rb in _bodies) rb.isKinematic = true;
        _limp.Clear(); _limpSet.Clear(); _limpTf.Clear();
        _isRagdoll = false;
    }

    /// <summary>Full death: whole body to physics + impact force.</summary>
    public void Activate(Vector3 force, Vector3 hitPoint)
    {
        if (!_isRagdoll)
        {
            _animator.enabled = false;
            foreach (var rb in _bodies) rb.isKinematic = false;
            _isRagdoll = true;
        }
        ApplyForceAt(_bodies, force, hitPoint);
    }

    /// <summary>
    /// Partial: flip one bone chain (arm/leg) to physics so it goes limp and
    /// dangles from its still-animated parent. The rest of the body keeps
    /// animating and chasing.
    /// </summary>
    public void SetLimbLimp(Transform limbRoot, Vector3 force, Vector3 hitPoint)
    {
        if (limbRoot == null || _isRagdoll) return;

        var chain = limbRoot.GetComponentsInChildren<Rigidbody>();
        var newlyLimp = new List<Rigidbody>();
        foreach (var rb in chain)
        {
            if (_limpSet.Contains(rb)) continue;
            rb.isKinematic = false;
            _limp.Add(rb);
            _limpSet.Add(rb);
            _limpTf.Add(rb.transform);
            newlyLimp.Add(rb);
        }
        ApplyForceAt(newlyLimp.ToArray(), force, hitPoint);
    }

    private void ApplyForceAt(Rigidbody[] pool, Vector3 force, Vector3 hitPoint)
    {
        Rigidbody nearest = null;
        float best = float.MaxValue;
        foreach (var rb in pool)
        {
            if (rb == null || rb.isKinematic) continue;
            float d = (rb.worldCenterOfMass - hitPoint).sqrMagnitude;
            if (d < best) { best = d; nearest = rb; }
        }
        if (nearest != null)
            nearest.AddForceAtPosition(force, hitPoint, ForceMode.Impulse);
    }
}

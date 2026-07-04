using UnityEngine;

/// <summary>
/// Melee branch: primary = a diagonal swing that drops zombies through the
/// ragdoll and knocks the body in the swing direction. Reads reach/knockback/etc
/// from the WeaponItem. The swing animation is driven on the spawned weapon model's
/// own transform.
///
/// (Bats, knives, sticks are all MeleeWeapon reading different WeaponItem stats.))
/// </summary>
public class MeleeWeapon : Weapon
{
    [Header("Swing animation (local, on this weapon model)")]
    [SerializeField] private Vector3 restPosition = new Vector3(0.3f, -0.25f, 0.55f);
    [SerializeField] private Vector3 restRotation = Vector3.zero;
    [SerializeField] private Vector3 windupPosOffset = new Vector3(0.25f, 0.25f, -0.05f);
    [SerializeField] private Vector3 followPosOffset = new Vector3(-0.35f, -0.25f, 0.1f);
    [SerializeField] private float swingRoll = 70f;
    [SerializeField] private float swingDuration = 0.35f;
    [Range(0f, 1f)] [SerializeField] private float contactPoint = 0.4f;
    [SerializeField] private LayerMask hittable = ~0;

    private bool _swinging;
    private float _swingT;
    private bool _contactDone;

    public override void OnEquip() => ApplyRest();

    protected override void OnPrimary()
    {
        if (_swinging) return;
        _swinging = true; _swingT = 0f; _contactDone = false;
    }

    private void Update()
    {
        if (_swinging) AnimateSwing();
    }

    private void ApplyRest()
    {
        transform.localPosition = restPosition;
        transform.localRotation = Quaternion.Euler(restRotation);
    }

    private void AnimateSwing()
    {
        _swingT += Time.deltaTime / Mathf.Max(swingDuration, 0.01f);
        Vector3 windup = restPosition + windupPosOffset;
        Vector3 follow = restPosition + followPosOffset;

        Vector3 pos; float roll;
        if (_swingT < 0.7f)
        {
            float t = Mathf.SmoothStep(0f, 1f, _swingT / 0.7f);
            pos = Vector3.Lerp(windup, follow, t); roll = -swingRoll * t;
        }
        else
        {
            float t = Mathf.SmoothStep(0f, 1f, (_swingT - 0.7f) / 0.3f);
            pos = Vector3.Lerp(follow, restPosition, t); roll = Mathf.Lerp(-swingRoll, 0f, t);
        }
        transform.localPosition = pos;
        transform.localRotation = Quaternion.Euler(restRotation) * Quaternion.Euler(0, 0, roll);

        if (!_contactDone && _swingT >= contactPoint) { _contactDone = true; DoHit(); }
        if (_swingT >= 1f) { _swinging = false; ApplyRest(); }
    }

    private Vector3 _lastHitCenter;
    private float _lastHitGizmoUntil;

    private void DoHit()
    {
        if (OwnerCamera == null)
        {
            Debug.LogWarning("[MeleeWeapon] OwnerCamera is null — can't compute hit.");
            return;
        }

        Vector3 center = OwnerCamera.transform.position + OwnerCamera.transform.forward * Data.reach;
        _lastHitCenter = center;
        _lastHitGizmoUntil = Time.time + 1f;

        Collider[] hits = Physics.OverlapSphere(center, Data.hitRadius, hittable);
        Debug.Log($"[MeleeWeapon] Swing hit-check at reach={Data.reach}, radius={Data.hitRadius}, " +
                  $"found {hits.Length} colliders.");

        ZombieBase nearest = null; Collider nearestCol = null; float best = float.MaxValue;
        foreach (var col in hits)
        {
            var z = col.GetComponentInParent<ZombieBase>();
            if (z == null) continue;
            float d = (col.transform.position - center).sqrMagnitude;
            if (d < best) { best = d; nearest = z; nearestCol = col; }
        }

        if (nearest != null)
        {
            Debug.Log($"[MeleeWeapon] HIT zombie bone: {nearestCol.name}");
            Vector3 dir = OwnerCamera.transform.right * Data.knockBias.x
                        + OwnerCamera.transform.up * Data.knockBias.y
                        + OwnerCamera.transform.forward * Data.knockBias.z;
            nearest.ReceiveHit(nearestCol, dir.normalized * Data.knockback, nearestCol.ClosestPoint(center));
        }
        else
        {
            Debug.Log("[MeleeWeapon] No zombie in range of the swing.");
        }
    }

    private void OnDrawGizmos()
    {
        if (Time.time < _lastHitGizmoUntil)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(_lastHitCenter, Data != null ? Data.hitRadius : 0.8f);
        }
    }
}

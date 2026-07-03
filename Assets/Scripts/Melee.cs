using UnityEngine;

/// <summary>
/// Melee weapon. Primary = a diagonal chop that sweeps the stick THROUGH SPACE —
/// from up-right, down across the view to lower-left — with a rolling tilt.
/// The swing is position-driven (a spatial arc), which reads as a real chop and
/// is immune to the rotated-axis twirl that pure rotation lerps produce when the
/// rest pose has large angles.
///
/// Secondary = charge heavy swing (stubbed; hooks ready).
/// Drops zombies through the existing ragdoll, knocking the body down-left to
/// match the swing.
///
/// Quiet close-range combat: no noise burst, but you're in bite range.
/// Put this on the Player; assign the weapon (stick) transform.
/// </summary>
public class Melee : Weapon
{
    [Header("References")]
    [SerializeField] private Camera aimCamera;
    [Tooltip("The held weapon (stick), childed under the camera.")]
    [SerializeField] private Transform weapon;

    [Header("Weapon rest pose (local, relative to camera)")]
    [Tooltip("Resting local position of the stick in hand.")]
    [SerializeField] private Vector3 restPosition = new Vector3(0.3f, -0.25f, 0.55f);
    [Tooltip("Resting local rotation — whatever looks right in hand (your 120,40,40).")]
    [SerializeField] private Vector3 restRotation = Vector3.zero;

    [Header("Swing arc (position offsets from rest)")]
    [Tooltip("Where the stick pulls back to before the chop — up and right of rest.")]
    [SerializeField] private Vector3 windupPosOffset = new Vector3(0.25f, 0.25f, -0.05f);
    [Tooltip("Where the stick sweeps to at follow-through — down and left of rest.")]
    [SerializeField] private Vector3 followPosOffset = new Vector3(-0.35f, -0.25f, 0.1f);
    [Tooltip("How far the stick tilts (rolls) through the chop, in degrees.")]
    [SerializeField] private float swingRoll = 70f;

    [Header("Swing timing")]
    [SerializeField] private float swingDuration = 0.35f;
    [Range(0f, 1f)]
    [SerializeField] private float contactPoint = 0.4f;
    [SerializeField] private float cooldown = 0.55f;

    [Header("Hit")]
    [SerializeField] private float range = 2f;
    [SerializeField] private float radius = 0.8f;
    [SerializeField] private float impactForce = 7f;
    [Tooltip("Direction bias of the knock, matching the swing (down-left-forward).")]
    [SerializeField] private Vector3 knockBias = new Vector3(-0.6f, -0.5f, 1f);
    [SerializeField] private LayerMask hittable = ~0;

    private float _lastSwingAt = -999f;
    private bool _swinging;
    private float _swingT;
    private bool _contactDone;

    private void Awake()
    {
        if (aimCamera == null) aimCamera = Camera.main;
        ApplyRestPose();
    }

    // --- input intents ---
    protected override void OnPrimaryDown()
    {
        if (!_swinging && Time.time - _lastSwingAt >= cooldown)
            StartSwing();
    }

    // Secondary = charge heavy swing (TODO): OnSecondaryDown begin windup,
    // OnSecondaryUp release a stronger hit.

    protected override void WeaponUpdate()
    {
        if (_swinging) AnimateSwing();
    }

    public override void OnEquip()
    {
        _swinging = false;
        ApplyRestPose();
    }

    private void ApplyRestPose()
    {
        if (weapon == null) return;
        weapon.localPosition = restPosition;
        weapon.localRotation = Quaternion.Euler(restRotation);
    }

    private void StartSwing()
    {
        _swinging = true;
        _swingT = 0f;
        _contactDone = false;
        _lastSwingAt = Time.time;
        // (Layer 2: swing whoosh here.)
    }

    private void AnimateSwing()
    {
        _swingT += Time.deltaTime / Mathf.Max(swingDuration, 0.01f);

        if (weapon != null)
        {
            Vector3 windupPos = restPosition + windupPosOffset;
            Vector3 followPos = restPosition + followPosOffset;

            Vector3 pos;
            float roll;
            if (_swingT < 0.7f)
            {
                // The chop: sweep from up-right to down-left, roll building across it.
                float t = Mathf.SmoothStep(0f, 1f, _swingT / 0.7f);
                pos = Vector3.Lerp(windupPos, followPos, t);
                roll = -swingRoll * t;
            }
            else
            {
                // Recovery: ease back to rest.
                float t = Mathf.SmoothStep(0f, 1f, (_swingT - 0.7f) / 0.3f);
                pos = Vector3.Lerp(followPos, restPosition, t);
                roll = Mathf.Lerp(-swingRoll, 0f, t);
            }

            weapon.localPosition = pos;
            weapon.localRotation = Quaternion.Euler(restRotation) * Quaternion.Euler(0f, 0f, roll);
        }

        if (!_contactDone && _swingT >= contactPoint)
        {
            _contactDone = true;
            DoHit();
        }

        if (_swingT >= 1f)
        {
            _swinging = false;
            ApplyRestPose();
        }
    }

    private void DoHit()
    {
        Vector3 center = aimCamera.transform.position + aimCamera.transform.forward * range;
        Collider[] hits = Physics.OverlapSphere(center, radius, hittable);

        ZombieBase nearest = null;
        Collider nearestCol = null;
        float best = float.MaxValue;
        foreach (var col in hits)
        {
            var z = col.GetComponentInParent<ZombieBase>();
            if (z == null) continue;
            float d = (col.transform.position - center).sqrMagnitude;
            if (d < best) { best = d; nearest = z; nearestCol = col; }
        }

        if (nearest != null)
        {
            Vector3 dir = aimCamera.transform.right * knockBias.x
                        + aimCamera.transform.up * knockBias.y
                        + aimCamera.transform.forward * knockBias.z;
            Vector3 point = nearestCol.ClosestPoint(center);
            nearest.ReceiveHit(nearestCol, dir.normalized * impactForce, point);
            // (Layer 2: impact sound + hit-stop here.)
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (aimCamera == null) aimCamera = Camera.main;
        if (aimCamera == null) return;
        Gizmos.color = new Color(0.2f, 0.7f, 1f, 0.4f);
        Vector3 center = aimCamera.transform.position + aimCamera.transform.forward * range;
        Gizmos.DrawWireSphere(center, radius);
    }
}

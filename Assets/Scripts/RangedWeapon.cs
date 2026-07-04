using UnityEngine;

/// <summary>
/// Ranged branch: primary = fire (hitscan), secondary = ADS (aim down sights).
/// Reads range/damage/impact/adsFov/etc from the WeaponItem. Handles the tracer,
/// muzzle flash, gunshot audio, ammo, and routes hits into the zombie's
/// ReceiveHit (the same dismemberment path as before).
///
/// Guns, and later bows/crossbows, are all RangedWeapon reading different stats.
/// This is a component on the spawned weapon prefab (model B).
/// </summary>
public class RangedWeapon : Weapon
{
    [Header("Muzzle / firing")]
    [Tooltip("Empty at the barrel tip where shots/tracers originate. Falls back to camera.")]
    [SerializeField] private Transform muzzle;
    [SerializeField] private LayerMask hittable = ~0;

    [Header("Tracer")]
    [SerializeField] private Material tracerMaterial;
    [SerializeField] private float tracerWidth = 0.02f;
    [SerializeField] private float tracerLife = 0.05f;
    [SerializeField] private bool showTracer = true;

    [Header("Muzzle flash")]
    [SerializeField] private Light muzzleFlash;
    [SerializeField] private float muzzleFlashTime = 0.05f;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip gunshot;
    [SerializeField] private float pitchJitter = 0.08f;

    [Header("ADS")]
    [SerializeField] private float adsLerpSpeed = 12f;
    [SerializeField] private AimDepthOfField aimDof; // optional, on the player
    [Tooltip("Local position of the gun model when NOT aiming (hip/rest).")]
    [SerializeField] private Vector3 hipPosition = new Vector3(0.25f, -0.2f, 0.4f);
    [SerializeField] private Vector3 hipRotation = Vector3.zero;
    [Tooltip("Local position when aiming — raised & centred so the sights line up.")]
    [SerializeField] private Vector3 adsPosition = new Vector3(0f, -0.08f, 0.35f);
    [SerializeField] private Vector3 adsRotation = Vector3.zero;

    [Header("Reload")]
    [SerializeField] private KeyCode reloadKey = KeyCode.R;

    [Header("Blood")]
    [SerializeField] private BloodDecalSpawner bloodSpawner; // optional, on the player

    private int _ammo;
    private float _muzzleFlashOff;
    private float _defaultFov;
    private bool _aiming;
    private float _aimT; // 0 = hip, 1 = ADS

    // --- Editor helpers: position the gun model by hand in the Scene view, then
    // right-click the RangedWeapon component header and pick "Capture ... Pose"
    // to store the current localPosition/Rotation. No blind number-typing.
    [ContextMenu("Capture Hip Pose (from current transform)")]
    private void CaptureHip()
    {
        hipPosition = transform.localPosition;
        hipRotation = transform.localEulerAngles;
        Debug.Log($"Captured HIP pose: pos={hipPosition}, rot={hipRotation}");
    }

    [ContextMenu("Capture ADS Pose (from current transform)")]
    private void CaptureAds()
    {
        adsPosition = transform.localPosition;
        adsRotation = transform.localEulerAngles;
        Debug.Log($"Captured ADS pose: pos={adsPosition}, rot={adsRotation}");
    }

    [ContextMenu("Preview Hip Pose")]
    private void PreviewHip()
    {
        transform.localPosition = hipPosition;
        transform.localRotation = Quaternion.Euler(hipRotation);
    }

    [ContextMenu("Preview ADS Pose")]
    private void PreviewAds()
    {
        transform.localPosition = adsPosition;
        transform.localRotation = Quaternion.Euler(adsRotation);
    }

    public override void OnEquip()
    {
        _ammo = Data.magazineSize;
        transform.localPosition = hipPosition;
        transform.localRotation = Quaternion.Euler(hipRotation);
        if (muzzleFlash != null) muzzleFlash.enabled = false;
        if (OwnerCamera != null) _defaultFov = OwnerCamera.fieldOfView;
        if (aimDof == null && Owner != null) aimDof = Owner.GetComponent<AimDepthOfField>();
        if (bloodSpawner == null && Owner != null) bloodSpawner = Owner.GetComponent<BloodDecalSpawner>();
        if (bloodSpawner == null) bloodSpawner = FindFirstObjectByType<BloodDecalSpawner>(); // scene singleton
        Debug.Log($"[RangedWeapon] Equipped. bloodSpawner={(bloodSpawner ? "found" : "NULL — no BloodDecalSpawner in scene")}, " +
                  $"ownerCamera={(OwnerCamera ? OwnerCamera.name : "NULL")}");
    }

    public override void OnUnequip()
    {
        // Restore FOV/DoF when putting the gun away.
        if (OwnerCamera != null) OwnerCamera.fieldOfView = _defaultFov;
        if (aimDof != null) aimDof.AimAmount = 0f;
    }

    protected override void OnPrimary() => Fire();

    protected override void OnSecondaryDown()
    {
        _aiming = true;
        Debug.Log($"[RangedWeapon] ADS down. hipPos={hipPosition}, adsPos={adsPosition}, " +
                  $"current localPos={transform.localPosition}");
    }
    protected override void OnSecondaryUp() => _aiming = false;

    private void Update()
    {
        if (Input.GetKeyDown(reloadKey)) Reload();

        // Muzzle flash timeout.
        if (muzzleFlash != null && muzzleFlash.enabled && Time.time >= _muzzleFlashOff)
            muzzleFlash.enabled = false;

        // ADS lerp: move the gun model from hip to aimed, and zoom the FOV.
        _aimT = Mathf.MoveTowards(_aimT, _aiming ? 1f : 0f, adsLerpSpeed * Time.deltaTime);

        transform.localPosition = Vector3.Lerp(hipPosition, adsPosition, _aimT);
        transform.localRotation = Quaternion.Slerp(Quaternion.Euler(hipRotation),
                                                   Quaternion.Euler(adsRotation), _aimT);

        if (OwnerCamera != null)
            OwnerCamera.fieldOfView = Mathf.Lerp(_defaultFov, Data.adsFov, _aimT);
        if (aimDof != null) aimDof.AimAmount = _aimT;
    }

    private void Reload()
    {
        _ammo = Data.magazineSize;
        Debug.Log($"[RangedWeapon] Reloaded. Ammo: {_ammo}");
    }

    private Vector3 _lastShotOrigin, _lastShotEnd;
    private float _lastShotGizmoUntil;

    private void OnDrawGizmos()
    {
        if (Time.time < _lastShotGizmoUntil)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(_lastShotOrigin, _lastShotEnd);
            Gizmos.DrawWireSphere(_lastShotEnd, 0.1f);
        }
    }

    private void Fire()
    {
        if (_ammo <= 0) { Debug.Log("[RangedWeapon] Empty — press R to reload."); return; }
        _ammo--;

        PlayGunshot();
        FlashMuzzle();

        Ray ray = new Ray(OwnerCamera.transform.position, OwnerCamera.transform.forward);
        bool didHit = Physics.Raycast(ray, out RaycastHit hit, Data.range, hittable);
        Vector3 endPoint = didHit ? hit.point : ray.origin + ray.direction * Data.range;
        SpawnTracer(endPoint);

        // Debug: remember the ACTUAL shot line (camera-based) to draw as a gizmo.
        _lastShotOrigin = ray.origin;
        _lastShotEnd = endPoint;
        _lastShotGizmoUntil = Time.time + 2f;

        if (!didHit) return;

        var zombie = hit.collider.GetComponentInParent<ZombieBase>();
        if (zombie != null)
        {
            zombie.ReceiveHit(hit.collider, ray.direction * Data.impactForce, hit.point);

            // Blood: entry spatter at the hit, exit spatter on whatever is behind.
            if (bloodSpawner != null)
            {
                Debug.Log("[RangedWeapon] Spawning blood at hit.");
                bloodSpawner.SpawnAt(hit.point, hit.normal);
                Ray exit = new Ray(hit.point + ray.direction * 0.05f, ray.direction);
                if (Physics.Raycast(exit, out RaycastHit behind, 6f, hittable))
                    bloodSpawner.SpawnAt(behind.point, behind.normal);
            }
            else Debug.Log("[RangedWeapon] Hit zombie but bloodSpawner is NULL.");
        }
    }

    private void SpawnTracer(Vector3 endPoint)
    {
        if (!showTracer || tracerMaterial == null) return;
        Vector3 start = muzzle != null ? muzzle.position
                                       : OwnerCamera.transform.position + OwnerCamera.transform.forward * 0.5f;
        BulletTracer.Spawn(tracerMaterial, start, endPoint, tracerWidth, tracerLife);
    }

    private void FlashMuzzle()
    {
        if (muzzleFlash == null) return;
        muzzleFlash.enabled = true;
        _muzzleFlashOff = Time.time + muzzleFlashTime;
    }

    private void PlayGunshot()
    {
        if (audioSource == null || gunshot == null) return;
        audioSource.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        audioSource.PlayOneShot(gunshot);
    }
}

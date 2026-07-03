using UnityEngine;

/// <summary>
/// Gun weapon. Primary = fire (raycast, ragdoll drop, exit blood, sound, muzzle
/// flash). Secondary = aim down sights (gun slides to aim pose, FOV zooms).
/// Folds in what used to be PlayerShooter + WeaponAim.
///
/// Exposes AimAmount (0 hip, 1 aimed) for the depth-of-field system to read.
/// Put this on the Player; assign the gun model transform.
/// </summary>
public class Gun : Weapon
{
    [Header("References")]
    [SerializeField] private Camera shootCamera;
    [SerializeField] private BloodDecalSpawner blood;
    [Tooltip("The gun model transform (childed under the camera) — moved for ADS.")]
    [SerializeField] private Transform gunModel;

    [Header("Shot")]
    [SerializeField] private float range = 100f;
    [SerializeField] private float impactForce = 8f;

    [Header("Audio")]
    [SerializeField] private AudioSource gunAudio;
    [SerializeField] private AudioClip gunshotClip;
    [SerializeField] private float pitchJitter = 0.08f;

    [Header("Muzzle flash")]
    [SerializeField] private Light muzzleFlash;
    [SerializeField] private float muzzleFlashTime = 0.05f;

    [Header("Tracer (debug + juice)")]
    [Tooltip("Where the tracer starts (muzzle tip). Falls back to the camera if empty.")]
    [SerializeField] private Transform muzzlePoint;
    [Tooltip("Material for the tracer line. Use an Unlit/Color or Sprites-Default material.")]
    [SerializeField] private Material tracerMaterial;
    [SerializeField] private float tracerWidth = 0.02f;
    [SerializeField] private float tracerLife = 1f;
    [SerializeField] private bool showTracer = true;

    [Header("Debug")]
    [Tooltip("Log the name of the bone/collider each shot hits.")]
    [SerializeField] private bool logHits = true;

    [Header("ADS — position (local, relative to camera)")]
    [SerializeField] private Vector3 hipPosition = new Vector3(0.25f, -0.2f, 0.6f);
    [SerializeField] private Vector3 aimPosition = new Vector3(0f, -0.12f, 0.5f);

    [Header("ADS — rotation (euler degrees)")]
    [SerializeField] private Vector3 hipRotation = Vector3.zero;
    [SerializeField] private Vector3 aimRotation = new Vector3(8.8f, 0f, 0f);

    [Header("ADS — field of view / feel")]
    [SerializeField] private float hipFov = 60f;
    [SerializeField] private float aimFov = 48f;
    [SerializeField] private float aimSpeed = 12f;

    /// <summary>0 = hip, 1 = fully aimed. DoF and future steadiness systems read this.</summary>
    public float AimAmount { get; private set; }

    private bool _aimHeld;
    private float _muzzleOffAt = -1f;

    private void Awake()
    {
        if (shootCamera == null) shootCamera = Camera.main;
        if (blood == null) blood = FindFirstObjectByType<BloodDecalSpawner>();
        if (gunAudio == null) gunAudio = GetComponent<AudioSource>();
        if (muzzleFlash != null) muzzleFlash.enabled = false;
        ApplyAim(); // start at hip
    }

    // --- input intents ---
    protected override void OnPrimaryDown() => Fire();
    protected override void OnSecondaryDown() => _aimHeld = true;
    protected override void OnSecondaryUp() => _aimHeld = false;

    protected override void WeaponUpdate()
    {
        if (_muzzleOffAt > 0f && Time.time >= _muzzleOffAt)
        {
            if (muzzleFlash != null) muzzleFlash.enabled = false;
            _muzzleOffAt = -1f;
        }

        float target = _aimHeld ? 1f : 0f;
        AimAmount = Mathf.MoveTowards(AimAmount, target, aimSpeed * Time.deltaTime);
        ApplyAim();
    }

    // Reset aim when equipped/holstered so switching weapons doesn't leave the
    // FOV zoomed or the gun stuck in aim pose.
    public override void OnEquip()   { _aimHeld = false; AimAmount = 0f; ApplyAim(); }
    public override void OnHolster() { _aimHeld = false; AimAmount = 0f; ApplyAim(); }

    private void ApplyAim()
    {
        if (gunModel != null)
        {
            gunModel.localPosition = Vector3.Lerp(hipPosition, aimPosition, AimAmount);
            gunModel.localRotation = Quaternion.Slerp(
                Quaternion.Euler(hipRotation), Quaternion.Euler(aimRotation), AimAmount);
        }
        if (shootCamera != null)
            shootCamera.fieldOfView = Mathf.Lerp(hipFov, aimFov, AimAmount);
    }

    private void Fire()
    {
        PlayGunshot();
        FlashMuzzle();

        Ray ray = new Ray(shootCamera.transform.position, shootCamera.transform.forward);
        bool didHit = Physics.Raycast(ray, out RaycastHit hit, range);

        // Tracer: from the muzzle to the hit point (or off into the distance).
        Vector3 endPoint = didHit ? hit.point : ray.origin + ray.direction * range;
        SpawnTracer(endPoint);

        if (!didHit) return;

        if (logHits) Debug.Log($"Hit bone: {hit.collider.name}", hit.collider);

        var zombie = hit.collider.GetComponentInParent<ZombieBase>();
        if (zombie != null)
        {
            // Route by which bone we hit — head kills, arm goes limp, etc.
            zombie.ReceiveHit(hit.collider, ray.direction * impactForce, hit.point);
            PaintExitSpatter(ray, hit);
        }
        else if (hit.collider.GetComponentInParent<RagdollController>() is { } ragdoll)
        {
            ragdoll.Activate(ray.direction * impactForce, hit.point);
            PaintExitSpatter(ray, hit);
        }
        else if (hit.rigidbody != null)
        {
            hit.rigidbody.AddForceAtPosition(ray.direction * impactForce, hit.point, ForceMode.Impulse);
        }
    }

    private void SpawnTracer(Vector3 endPoint)
    {
        if (!showTracer || tracerMaterial == null) return;
        Vector3 start = muzzlePoint != null ? muzzlePoint.position
                                            : shootCamera.transform.position + shootCamera.transform.forward * 0.5f;
        BulletTracer.Spawn(tracerMaterial, start, endPoint, tracerWidth, tracerLife);
    }

    private void PlayGunshot()
    {
        if (gunAudio == null || gunshotClip == null) return;
        gunAudio.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        gunAudio.PlayOneShot(gunshotClip);
    }

    private void FlashMuzzle()
    {
        if (muzzleFlash == null) return;
        muzzleFlash.enabled = true;
        _muzzleOffAt = Time.time + muzzleFlashTime;
    }

    private void PaintExitSpatter(Ray ray, RaycastHit bodyHit)
    {
        if (blood == null) return;
        Vector3 start = bodyHit.point + ray.direction * 0.05f;
        if (Physics.Raycast(start, ray.direction, out RaycastHit wall, range) &&
            wall.collider.GetComponentInParent<RagdollController>() == null)
        {
            blood.SpawnAt(wall.point, wall.normal);
        }
    }
}

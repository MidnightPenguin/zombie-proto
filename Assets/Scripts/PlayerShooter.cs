using UnityEngine;

/// <summary>
/// Raycast "shooting" — the foundation of the whole combat system.
/// Fires a ray from the camera, reports WHICH collider (bone) it hit, drops
/// zombies into ragdoll physics, paints blood behind a zombie hit, and plays
/// the gunshot sound + muzzle flash. Bare walls/props do NOT bleed.
///
/// The gunshot sound is also the thing zombies will "hear" — this is the noise
/// the AI reacts to next.
///
/// Put this on the Player (or the Camera). Leave the camera slot empty for Camera.main.
/// </summary>
public class PlayerShooter : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Camera the ray fires from. Defaults to Camera.main if left empty.")]
    [SerializeField] private Camera shootCamera;
    [Tooltip("Blood decal spawner. Auto-found if left empty.")]
    [SerializeField] private BloodDecalSpawner blood;

    [Header("Audio")]
    [Tooltip("AudioSource that plays the gunshot. Auto-found on this object if left empty.")]
    [SerializeField] private AudioSource gunAudio;
    [Tooltip("The gunshot clip.")]
    [SerializeField] private AudioClip gunshotClip;
    [Tooltip("Randomises pitch a touch per shot so repeated fire doesn't sound robotic.")]
    [SerializeField] private float pitchJitter = 0.08f;

    [Header("Muzzle flash")]
    [Tooltip("A Light at the muzzle. Flashes briefly on fire. Optional.")]
    [SerializeField] private Light muzzleFlash;
    [SerializeField] private float muzzleFlashTime = 0.05f;

    [Header("Shot")]
    [SerializeField] private float range = 100f;
    [Tooltip("Impulse at the hit point. Low = crumple in place (horror); high = launch.")]
    [SerializeField] private float impactForce = 8f;
    [SerializeField] private KeyCode fireKey = KeyCode.Mouse0;

    [Header("Debug")]
    [SerializeField] private bool drawDebugRay = true;

    private float _muzzleFlashOffAt = -1f;

    private void Awake()
    {
        if (shootCamera == null) shootCamera = Camera.main;
        if (blood == null) blood = FindFirstObjectByType<BloodDecalSpawner>();
        if (gunAudio == null) gunAudio = GetComponent<AudioSource>();
        if (muzzleFlash != null) muzzleFlash.enabled = false; // start off
    }

    private void Update()
    {
        if (Input.GetKeyDown(fireKey))
            Fire();

        // Turn the muzzle flash back off a moment after it fired.
        if (_muzzleFlashOffAt > 0f && Time.time >= _muzzleFlashOffAt)
        {
            if (muzzleFlash != null) muzzleFlash.enabled = false;
            _muzzleFlashOffAt = -1f;
        }
    }

    private void Fire()
    {
        PlayGunshot();
        FlashMuzzle();

        Ray ray = new Ray(shootCamera.transform.position, shootCamera.transform.forward);

        if (drawDebugRay)
            Debug.DrawRay(ray.origin, ray.direction * range, Color.red, 1f);

        if (!Physics.Raycast(ray, out RaycastHit hit, range))
            return;

        Debug.Log($"Hit: {hit.collider.name}  (point {hit.point})", hit.collider);

        var zombie = hit.collider.GetComponentInParent<ZombieBase>();
        if (zombie != null)
        {
            // Route through the brain so the AI stops, then the body drops.
            zombie.Die(ray.direction * impactForce, hit.point);
            PaintExitSpatter(ray, hit);
        }
        else if (hit.collider.GetComponentInParent<RagdollController>() is { } ragdoll)
        {
            // A ragdoll with no brain (test dummy) — just drop it.
            ragdoll.Activate(ray.direction * impactForce, hit.point);
            PaintExitSpatter(ray, hit);
        }
        else if (hit.rigidbody != null)
        {
            hit.rigidbody.AddForceAtPosition(ray.direction * impactForce, hit.point, ForceMode.Impulse);
        }
        // Bare walls/floor: nothing. They don't bleed.
    }

    private void PlayGunshot()
    {
        if (gunAudio == null || gunshotClip == null) return;
        gunAudio.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        gunAudio.PlayOneShot(gunshotClip); // PlayOneShot lets rapid shots overlap cleanly
    }

    private void FlashMuzzle()
    {
        if (muzzleFlash == null) return;
        muzzleFlash.enabled = true;
        _muzzleFlashOffAt = Time.time + muzzleFlashTime;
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

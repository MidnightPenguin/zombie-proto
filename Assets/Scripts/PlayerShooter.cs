using UnityEngine;

/// <summary>
/// Raycast "shooting" — the foundation of the whole combat system.
/// Fires a ray from the camera, reports WHICH collider (bone) it hit, drops
/// zombies into ragdoll physics, and paints blood on the surface behind a
/// zombie hit. Bare walls/props do NOT bleed.
///
/// "Which bone did I hit" is the read everything branches from. Per-bone
/// reactions (head = destroy, legs = crawl, arm = limp) build on this same read.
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

    [Header("Shot")]
    [SerializeField] private float range = 100f;
    [Tooltip("Impulse at the hit point. Low = crumple in place (horror); high = launch.")]
    [SerializeField] private float impactForce = 8f;
    [SerializeField] private KeyCode fireKey = KeyCode.Mouse0;

    [Header("Debug")]
    [SerializeField] private bool drawDebugRay = true;

    private void Awake()
    {
        if (shootCamera == null) shootCamera = Camera.main;
        if (blood == null) blood = FindFirstObjectByType<BloodDecalSpawner>();
    }

    private void Update()
    {
        if (Input.GetKeyDown(fireKey))
            Fire();
    }

    private void Fire()
    {
        Ray ray = new Ray(shootCamera.transform.position, shootCamera.transform.forward);

        if (drawDebugRay)
            Debug.DrawRay(ray.origin, ray.direction * range, Color.red, 1f);

        if (!Physics.Raycast(ray, out RaycastHit hit, range))
            return;

        Debug.Log($"Hit: {hit.collider.name}  (point {hit.point})", hit.collider);

        var ragdoll = hit.collider.GetComponentInParent<RagdollController>();
        if (ragdoll != null)
        {
            // Hit a zombie: drop it, and paint blood on whatever's behind it.
            ragdoll.Activate(ray.direction * impactForce, hit.point);
            PaintExitSpatter(ray, hit);
        }
        else if (hit.rigidbody != null)
        {
            // Hit a physics prop (cube, etc.): shove it, but no blood.
            hit.rigidbody.AddForceAtPosition(ray.direction * impactForce, hit.point, ForceMode.Impulse);
        }
        // Bare walls/floor: nothing. They don't bleed.
    }

    // Continues the ray past the body so blood lands on the surface behind the
    // zombie. Won't paint if the thing behind is just another part of the zombie.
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

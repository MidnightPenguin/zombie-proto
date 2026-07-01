using UnityEngine;

/// <summary>
/// Aim down sights. Hold the aim button and the gun smoothly slides AND rotates
/// from its hip pose to a centred, levelled aim pose while the camera FOV eases
/// in for a subtle zoom. Release to ease back. The feel lives in the smooth
/// transition.
///
/// Natural home for the future "aim steadiness" system (adrenaline shake +
/// weapon skill): both would modulate an offset on top of the aim pose here.
/// Kept separate from PlayerShooter on purpose.
///
/// Put this on the Player. Assign the gun transform and the camera.
/// </summary>
public class WeaponAim : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The weapon model (your gun cube), childed under the camera.")]
    [SerializeField] private Transform gun;
    [Tooltip("The camera whose FOV we zoom. Defaults to Camera.main.")]
    [SerializeField] private Camera cam;

    [Header("Gun local position (relative to camera)")]
    [Tooltip("Where the gun sits when NOT aiming — your existing hip position.")]
    [SerializeField] private Vector3 hipPosition = new Vector3(0.25f, -0.2f, 0.6f);
    [Tooltip("Where the gun sits when aiming — centred, and pushed forward enough to clear the near plane.")]
    [SerializeField] private Vector3 aimPosition = new Vector3(0f, -0.12f, 0.5f);

    [Header("Gun local rotation (euler degrees)")]
    [Tooltip("Gun's resting angle at the hip — the natural look you already set.")]
    [SerializeField] private Vector3 hipRotation = Vector3.zero;
    [Tooltip("Gun's angle when aiming — level/parallel to the view so you sight straight down it.")]
    [SerializeField] private Vector3 aimRotation = new(8.8f, 0, 0);

    [Header("Field of view")]
    [SerializeField] private float hipFov = 60f;
    [SerializeField] private float aimFov = 48f;

    [Header("Feel")]
    [Tooltip("How fast we move between hip and aim. Higher = snappier.")]
    [SerializeField] private float aimSpeed = 12f;
    [SerializeField] private KeyCode aimKey = KeyCode.Mouse1; // right mouse

    /// <summary>0 = hip, 1 = fully aimed. Other systems (recoil, steadiness) read this.</summary>
    public float AimAmount { get; private set; }

    private void Awake()
    {
        if (cam == null) cam = Camera.main;
        if (gun != null)
        {
            gun.localPosition = hipPosition;
            gun.localRotation = Quaternion.Euler(hipRotation);
        }
        if (cam != null) cam.fieldOfView = hipFov;
    }

    private void Update()
    {
        bool aiming = Input.GetKey(aimKey);

        float target = aiming ? 1f : 0f;
        AimAmount = Mathf.MoveTowards(AimAmount, target, aimSpeed * Time.deltaTime);

        // Drive position, rotation, and FOV from the single 0..1 aim value.
        if (gun != null)
        {
            gun.localPosition = Vector3.Lerp(hipPosition, aimPosition, AimAmount);
            gun.localRotation = Quaternion.Slerp(
                Quaternion.Euler(hipRotation),
                Quaternion.Euler(aimRotation),
                AimAmount);
        }

        if (cam != null)
            cam.fieldOfView = Mathf.Lerp(hipFov, aimFov, AimAmount);
    }
}

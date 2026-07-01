using UnityEngine;
using UnityEngine.Rendering; // Volume

/// <summary>
/// Fades a post-processing Volume in and out with aiming, so the foreground
/// blurs (depth of field) as you sight down the gun and everything stays sharp
/// at the hip. Drives the Volume's overall WEIGHT from WeaponAim.AimAmount.
///
/// Option A (current): the Volume's Depth of Field keeps a fixed FAR focus, so
/// aiming softens near things and locks focus downrange. Option B (rack focus
/// to the aimed target) is a future upgrade — see the design doc.
///
/// Setup: make a Global Volume with a Depth of Field override (fixed far focus),
/// set its weight to 0 in the Inspector, and assign it below.
///
/// Put this on the Player alongside WeaponAim.
/// </summary>
public class AimDepthOfField : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The aim system we read AimAmount from. Auto-found if left empty.")]
    [SerializeField] private WeaponAim weaponAim;
    [Tooltip("The Global Volume holding the Depth of Field override.")]
    [SerializeField] private Volume dofVolume;

    [Header("Feel")]
    [Tooltip("Max weight of the blur when fully aimed. Keep it subtle — heavy DoF feels like smeared vaseline.")]
    [Range(0f, 1f)]
    [SerializeField] private float maxWeight = 0.7f;

    private void Awake()
    {
        if (weaponAim == null) weaponAim = GetComponent<WeaponAim>();
        if (dofVolume != null) dofVolume.weight = 0f;
    }

    private void Update()
    {
        if (weaponAim == null || dofVolume == null) return;

        // Sharp at the hip (weight 0), foreground blur eases in as you aim.
        dofVolume.weight = weaponAim.AimAmount * maxWeight;
    }
}

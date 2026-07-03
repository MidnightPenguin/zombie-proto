using UnityEngine;
using UnityEngine.Rendering; // Volume

/// <summary>
/// Fades a post-processing Volume in/out with gun aiming, blurring the
/// foreground as you sight down the gun. Reads the Gun's AimAmount (0..1).
/// When the gun is holstered, AimAmount is 0, so DoF is naturally off.
///
/// Put this on the Player alongside the Gun.
/// </summary>
public class AimDepthOfField : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The Gun we read AimAmount from. Auto-found on this object if empty.")]
    [SerializeField] private Gun gun;
    [Tooltip("The Global Volume holding the Depth of Field override.")]
    [SerializeField] private Volume dofVolume;

    [Header("Feel")]
    [Range(0f, 1f)]
    [SerializeField] private float maxWeight = 0.7f;

    private void Awake()
    {
        if (gun == null) gun = GetComponent<Gun>();
        if (dofVolume != null) dofVolume.weight = 0f;
    }

    private void Update()
    {
        if (gun == null || dofVolume == null) return;
        dofVolume.weight = gun.AimAmount * maxWeight;
    }
}

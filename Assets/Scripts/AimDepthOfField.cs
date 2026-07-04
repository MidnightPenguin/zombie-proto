using UnityEngine;
using UnityEngine.Rendering; // Volume

/// <summary>
/// Fades a depth-of-field Volume in/out with gun aiming.
///
/// TEMPORARILY DORMANT: the gun is being rebuilt as a RangedWeapon (spawned
/// prefab). Once RangedWeapon exposes an aim amount, this reconnects to it. For
/// now it compiles and does nothing, so the project builds during the weapon
/// refactor. The Volume weight is forced to 0 so there's no stray blur.
/// </summary>
public class AimDepthOfField : MonoBehaviour
{
    [SerializeField] private Volume dofVolume;
    [Range(0f, 1f)] [SerializeField] private float maxWeight = 0.7f;

    // Set by the equipped RangedWeapon each frame once wired back up (0..1).
    public float AimAmount { get; set; }

    private void Awake()
    {
        if (dofVolume != null) dofVolume.weight = 0f;
    }

    private void Update()
    {
        if (dofVolume == null) return;
        dofVolume.weight = AimAmount * maxWeight;
    }
}

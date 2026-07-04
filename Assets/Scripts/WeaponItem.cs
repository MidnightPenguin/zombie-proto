using UnityEngine;

/// <summary>
/// A WEAPON — authored as ONE asset (Create > Item > Weapon). It IS an item
/// (it lives in your grid, has a footprint, an icon) AND carries its weapon kind,
/// in-hand prefab, and combat stats. No separate data asset, no capability to
/// wire: create it, pick Ranged/Melee, drop the prefab, fill the stats, done.
///
/// This is the "Item -> Weapon" hierarchy: WeaponItem : ItemDefinition.
/// A pistol vs a rifle vs a bow are all Weapon assets of kind Ranged with
/// different stats/prefabs — still no per-weapon subclasses.
/// </summary>
[CreateAssetMenu(fileName = "Weapon", menuName = "Item/Weapon")]
public class WeaponItem : ItemDefinition
{
    public enum WeaponKind { Ranged, Melee }

    [Header("── Weapon ──")]
    public WeaponKind kind = WeaponKind.Melee;

    [Tooltip("The model spawned into the player's hand when equipped. Must have " +
             "the matching Weapon behaviour (RangedWeapon / MeleeWeapon) on it.")]
    public GameObject weaponPrefab;

    [Header("Common stats")]
    public float damage = 25f;
    [Tooltip("Seconds between primary uses (fire rate / swing rate).")]
    public float useCooldown = 0.5f;
    [Tooltip("Noise radius on primary use (0 = quiet, e.g. melee).")]
    public float useNoise = 0f;

    [Header("Ranged stats (ignored for Melee)")]
    public float range = 100f;
    public float impactForce = 8f;
    public int magazineSize = 12;
    [Tooltip("Camera FOV when aiming down sights (secondary).")]
    public float adsFov = 48f;

    [Header("Melee stats (ignored for Ranged)")]
    public float reach = 2f;
    public float hitRadius = 0.8f;
    public float knockback = 7f;
    public Vector3 knockBias = new Vector3(-0.6f, -0.5f, 1f);

    public override bool IsHoldable => true; // weapons are holdable
}

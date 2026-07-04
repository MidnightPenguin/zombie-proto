using UnityEngine;

/// <summary>
/// Abstract base for all weapons (the thin, stable inheritance spine).
/// A Weapon is a component on a SPAWNED weapon prefab (model B): when you equip
/// a weapon item, its prefab is instantiated into the player's hand socket and
/// this behaviour drives it. Subclasses (RangedWeapon, MeleeWeapon) define what
/// primary/secondary actually DO.
///
/// The base owns: the data reference, cooldown timing, the owner (player), and
/// the equip/unequip lifecycle. It knows nothing about firing or swinging.
/// </summary>
public abstract class Weapon : MonoBehaviour
{
    protected WeaponItem Data { get; private set; }
    protected GameObject Owner { get; private set; }   // the player
    protected Camera OwnerCamera { get; private set; }

    private float _lastUseAt = -999f;

    /// <summary>Called right after the prefab is spawned into the hand.</summary>
    public virtual void Initialize(WeaponItem data, GameObject owner, Camera ownerCamera)
    {
        Data = data;
        Owner = owner;
        OwnerCamera = ownerCamera;
        OnEquip();
    }

    /// <summary>Called when this weapon becomes the held weapon.</summary>
    public virtual void OnEquip() { }

    /// <summary>Called just before this weapon is unequipped/destroyed.</summary>
    public virtual void OnUnequip() { }

    // Input entry points, routed by the held-item system.
    public void PrimaryDown()
    {
        if (Time.time - _lastUseAt < Data.useCooldown) return;
        _lastUseAt = Time.time;
        OnPrimary();
    }

    public void PrimaryHeld() => OnPrimaryHeld();
    public void PrimaryUp() => OnPrimaryUp();
    public void SecondaryDown() => OnSecondaryDown();
    public void SecondaryHeld() => OnSecondaryHeld();
    public void SecondaryUp() => OnSecondaryUp();

    // Subclasses override the ones they use.
    protected virtual void OnPrimary() { }
    protected virtual void OnPrimaryHeld() { }
    protected virtual void OnPrimaryUp() { }
    protected virtual void OnSecondaryDown() { }
    protected virtual void OnSecondaryHeld() { }
    protected virtual void OnSecondaryUp() { }

    /// <summary>Emit the weapon's use-noise so zombies can hear it.</summary>
    protected void EmitNoise()
    {
        // Hook for a one-shot noise pulse. For now weapons that are loud can
        // read Data.useNoise; wiring to the zombie hearing goes here later.
    }
}

using UnityEngine;

/// <summary>
/// Base class for all weapons. Owns the two input INTENTS — primary and
/// secondary — in one place, and exposes down/held/up hooks for each. Children
/// override only the intents they use:
///   Gun   → primary = fire, secondary = aim down sights
///   Melee → primary = swing, secondary = charge heavy swing (later)
///
/// The WeaponSwitcher enables only the active weapon, so only one weapon's
/// input is ever read — which is why weapons can safely share the same keys.
///
/// A weapon lives on the Player; its visible model is a separate object the
/// switcher shows/hides.
/// </summary>
public abstract class Weapon : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] protected KeyCode primaryKey = KeyCode.Mouse0;
    [SerializeField] protected KeyCode secondaryKey = KeyCode.Mouse1;

    // Base pumps input each frame, then lets the weapon do per-frame work.
    protected virtual void Update()
    {
        if (Input.GetKeyDown(primaryKey)) OnPrimaryDown();
        if (Input.GetKey(primaryKey))     OnPrimaryHeld();
        if (Input.GetKeyUp(primaryKey))   OnPrimaryUp();

        if (Input.GetKeyDown(secondaryKey)) OnSecondaryDown();
        if (Input.GetKey(secondaryKey))     OnSecondaryHeld();
        if (Input.GetKeyUp(secondaryKey))   OnSecondaryUp();

        WeaponUpdate();
    }

    /// <summary>Per-frame work for the weapon (smoothing, timers). Optional.</summary>
    protected virtual void WeaponUpdate() { }

    // Intent hooks — override the ones you need, ignore the rest.
    protected virtual void OnPrimaryDown() { }
    protected virtual void OnPrimaryHeld() { }
    protected virtual void OnPrimaryUp() { }
    protected virtual void OnSecondaryDown() { }
    protected virtual void OnSecondaryHeld() { }
    protected virtual void OnSecondaryUp() { }

    /// <summary>Called by the switcher when this becomes / stops being the active weapon.</summary>
    public virtual void OnEquip() { }
    public virtual void OnHolster() { }
}

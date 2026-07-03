using UnityEngine;

/// <summary>
/// Item CAPABILITIES — composition, not inheritance. An item's definition holds
/// a set of these; the item "can do" whatever capabilities it has. This is why
/// we don't have a Consumable/Weapon class tree: a key is {Usable}, a stim is
/// {Usable, Consumable}, a weapon is {Usable, Equippable}, a rock is {}.
///
/// Capabilities are ScriptableObjects so you author them in the editor and drop
/// them onto item definitions. Each describes WHAT happens and whether a use is
/// spent — the definition composes them.
/// </summary>
public abstract class ItemCapability : ScriptableObject
{
    /// <summary>
    /// Perform the capability's effect. Return true if it "did something"
    /// (so the caller can decide whether to spend a use, play a sound, etc.).
    /// </summary>
    public abstract bool Execute(ItemUseContext ctx);
}

/// <summary>
/// Everything a capability might need to act: who used it, on what, the stack it
/// came from. Passed by reference so capabilities can affect the world/player
/// without knowing the concrete types up front.
/// </summary>
public struct ItemUseContext
{
    public GameObject user;      // usually the player
    public ItemInstance item;    // the specific instance being used
    // Add more as needed (target, hit point, etc.) — kept minimal on purpose.
}

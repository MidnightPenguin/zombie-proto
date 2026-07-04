using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The immutable "what a TYPE of item is" — authored as an asset in the editor.
/// One asset per item type: a "Medkit" asset, a "Pistol" asset, a "Brass Key".
///
/// This is the IDENTITY side (shared, stable → fine as common data) separate
/// from BEHAVIOUR (the capabilities list → composition). It never changes at
/// runtime; the per-item state (uses left, grid position) lives on ItemInstance.
///
/// Grid footprint is width x height in cells (a 2x1 pistol, a 1x1 battery, a
/// 3x2 rifle). Rotation in the grid swaps width/height (handled by the grid).
/// </summary>
[CreateAssetMenu(fileName = "Item", menuName = "Item/Item")]
public class ItemDefinition : ScriptableObject
{
    [Header("Identity")]
    public string displayName = "Item";
    [TextArea] public string description;
    public Sprite icon;

    [Header("Grid footprint (cells)")]
    [Min(1)] public int width = 1;
    [Min(1)] public int height = 1;

    [Header("Stacking")]
    [Tooltip("1 = not stackable. >1 = how many fit in one grid slot.")]
    [Min(1)] public int maxStack = 1;

    [Header("Uses (for consumables/keys)")]
    [Tooltip("How many times it can be used. 0 = not usable via uses (e.g. weapon).")]
    [Min(0)] public int maxUses = 0;
    [Tooltip("If true, a use decrements the count and the item is destroyed at 0.")]
    public bool consumedOnUse = false;

    [Header("Behaviours (composition)")]
    [Tooltip("What this item can DO. Empty = inert (just takes grid space).")]
    public List<ItemCapability> capabilities = new();

    [Header("World / equip")]
    [Tooltip("Prefab shown when this item is dropped/held in the world (optional for now).")]
    public GameObject worldPrefab;

    public bool IsStackable => maxStack > 1;
    public bool IsUsable => capabilities != null && capabilities.Count > 0;

    /// <summary>Can this be held in-hand (weapon/tool)? Auto-equipped on pickup
    /// when hands are empty. Currently true for weapons; tools extend this later.</summary>
    public virtual bool IsHoldable => false;
}

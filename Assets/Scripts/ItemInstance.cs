using UnityEngine;

/// <summary>
/// A RUNTIME item — the actual "this medkit, with 2 uses left, rotated, sitting
/// at grid cell (3,2)." Points at its immutable ItemDefinition and carries the
/// mutable per-item state.
///
/// This definition/instance split is the core of the whole design: the asset
/// says what a Medkit IS; the instance says what's true of THIS medkit right now.
/// </summary>
[System.Serializable]
public class ItemInstance
{
    public ItemDefinition definition;
    public int stackCount = 1;      // for stackable items
    public int usesLeft;            // for consumables/keys

    // Grid placement (set when placed in a grid; ignored in the world).
    public int gridX = -1;
    public int gridY = -1;
    public bool rotated = false;    // 90° rotation swaps footprint w/h

    public ItemInstance(ItemDefinition def, int stackCount = 1)
    {
        definition = def;
        this.stackCount = Mathf.Clamp(stackCount, 1, def.maxStack);
        usesLeft = def.maxUses;
    }

    // Footprint accounting for rotation.
    public int Width  => rotated ? definition.height : definition.width;
    public int Height => rotated ? definition.width  : definition.height;

    /// <summary>
    /// Use the item: run each capability, then spend a use if it's consumable.
    /// Returns true if the item was actually used.
    /// </summary>
    public bool Use(GameObject user)
    {
        if (definition == null || !definition.IsUsable) return false;

        var ctx = new ItemUseContext { user = user, item = this };
        bool didSomething = false;
        foreach (var cap in definition.capabilities)
            if (cap != null && cap.Execute(ctx))
                didSomething = true;

        if (didSomething && definition.consumedOnUse)
        {
            usesLeft = Mathf.Max(0, usesLeft - 1);
            // (Caller checks IsDepleted to remove it from the grid.)
        }
        return didSomething;
    }

    public bool IsDepleted => definition.consumedOnUse && usesLeft <= 0;

    /// <summary>Try to merge another stack into this one. Returns leftover count.</summary>
    public int TryStack(int incoming)
    {
        if (!definition.IsStackable) return incoming;
        int space = definition.maxStack - stackCount;
        int moved = Mathf.Min(space, incoming);
        stackCount += moved;
        return incoming - moved;
    }
}

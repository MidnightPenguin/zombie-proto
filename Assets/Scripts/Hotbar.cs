using System.Linq;
using UnityEngine;

/// <summary>
/// Hotbar data model: N slots, each holding a REFERENCE to an ItemInstance that
/// still lives in the player's grid (not a copy, not a move). Pressing a slot's
/// key uses/equips the referenced item. If the item is consumed or removed from
/// the grid, the slot auto-clears.
///
/// Reference model (like Tarkov/DayZ): assign in the menu, use in the heat of the
/// moment. Slots ignore item footprint — a 2x1 medkit assigns to a 1-wide slot fine.
///
/// Plain data owned by PlayerInventory; the UI and input read it.
/// </summary>
[System.Serializable]
public class Hotbar
{
    private readonly ItemInstance[] _slots;
    public int Count => _slots.Length;

    public Hotbar(int slots = 10) => _slots = new ItemInstance[slots];

    public ItemInstance Get(int index)
        => (index >= 0 && index < _slots.Length) ? _slots[index] : null;

    public void Assign(int index, ItemInstance item)
    {
        if (index < 0 || index >= _slots.Length) return;
        // If this item is already in another slot, clear that one (no dupes).
        for (int i = 0; i < _slots.Length; i++)
            if (_slots[i] == item) _slots[i] = null;
        _slots[index] = item;
    }

    public void Clear(int index)
    {
        if (index >= 0 && index < _slots.Length) _slots[index] = null;
    }

    /// <summary>Drop any slot references to items no longer in the grid.</summary>
    public void PruneMissing(InventoryGrid grid)
    {
        for (int i = 0; i < _slots.Length; i++)
        {
            var it = _slots[i];
            if (it == null) continue;
            if (!grid.Items.Contains(it)) _slots[i] = null;
        }
    }
}

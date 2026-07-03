using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A Tarkov/RE-style grid container. Pure data + placement logic, NO UI — this
/// is Layer A, the foundation the pickup and the drag-drop UI sit on later.
///
/// It knows: what cells exist, which cells are occupied by which item, and
/// whether a given item footprint fits at a given cell. That "does a 2x2 fit at
/// (3,3) given what's already here" question is the whole job, and it has to be
/// right before any UI touches it.
///
/// Cell (0,0) is top-left. An item occupies a rectangle [x, x+W) x [y, y+H).
/// </summary>
[System.Serializable]
public class InventoryGrid
{
    public int Width { get; private set; }
    public int Height { get; private set; }

    // Which item occupies each cell (null = empty). Indexed [x, y].
    private readonly ItemInstance[,] _cells;
    // All distinct items in this grid.
    private readonly List<ItemInstance> _items = new();

    public IReadOnlyList<ItemInstance> Items => _items;

    public InventoryGrid(int width, int height)
    {
        Width = Mathf.Max(1, width);
        Height = Mathf.Max(1, height);
        _cells = new ItemInstance[Width, Height];
    }

    // ---- Queries ----

    public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

    /// <summary>Does 'item' (at its current rotation) fit at (x,y)? Optionally ignore itself (for moves).</summary>
    public bool Fits(ItemInstance item, int x, int y, ItemInstance ignore = null)
    {
        int w = item.Width, h = item.Height;
        if (!InBounds(x, y) || !InBounds(x + w - 1, y + h - 1)) return false;

        for (int ix = x; ix < x + w; ix++)
            for (int iy = y; iy < y + h; iy++)
            {
                var occupant = _cells[ix, iy];
                if (occupant != null && occupant != ignore) return false;
            }
        return true;
    }

    // ---- Placement ----

    /// <summary>Place at a specific cell if it fits. Returns success.</summary>
    public bool PlaceAt(ItemInstance item, int x, int y)
    {
        if (!Fits(item, x, y)) return false;
        Stamp(item, x, y, item);
        item.gridX = x; item.gridY = y;
        if (!_items.Contains(item)) _items.Add(item);
        return true;
    }

    /// <summary>Find the first cell (row-major) the item fits, place it there. Returns success.</summary>
    public bool AutoPlace(ItemInstance item)
    {
        // Try to stack onto an existing compatible stack first.
        if (item.definition.IsStackable)
        {
            foreach (var existing in _items)
                if (existing.definition == item.definition && existing.stackCount < item.definition.maxStack)
                {
                    int leftover = existing.TryStack(item.stackCount);
                    if (leftover == 0) return true;       // fully merged
                    item.stackCount = leftover;            // partial — place the rest
                }
        }

        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                if (Fits(item, x, y)) { PlaceAt(item, x, y); return true; }
                // Also try rotated if the item isn't square.
                if (item.Width != item.Height)
                {
                    item.rotated = !item.rotated;
                    if (Fits(item, x, y)) { PlaceAt(item, x, y); return true; }
                    item.rotated = !item.rotated; // revert if it didn't fit
                }
            }
        return false; // no room
    }

    /// <summary>Move an already-placed item to a new cell (used by drag-drop later).</summary>
    public bool MoveTo(ItemInstance item, int x, int y)
    {
        if (!_items.Contains(item)) return false;
        if (!Fits(item, x, y, ignore: item)) return false;
        Stamp(item, item.gridX, item.gridY, null); // clear old
        Stamp(item, x, y, item);                    // stamp new
        item.gridX = x; item.gridY = y;
        return true;
    }

    public bool Remove(ItemInstance item)
    {
        if (!_items.Remove(item)) return false;
        Stamp(item, item.gridX, item.gridY, null);
        item.gridX = item.gridY = -1;
        return true;
    }

    public ItemInstance At(int x, int y) => InBounds(x, y) ? _cells[x, y] : null;

    // ---- internals ----

    // Fill/clear the item's footprint starting at (x,y) with 'value'.
    private void Stamp(ItemInstance item, int x, int y, ItemInstance value)
    {
        if (x < 0 || y < 0) return;
        for (int ix = x; ix < x + item.Width; ix++)
            for (int iy = y; iy < y + item.Height; iy++)
                if (InBounds(ix, iy)) _cells[ix, iy] = value;
    }
}

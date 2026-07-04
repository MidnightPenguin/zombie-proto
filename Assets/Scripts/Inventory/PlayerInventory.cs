using UnityEngine;

/// <summary>
/// Holds the player's grid inventory (the backpack). Owns the InventoryGrid data
/// model and exposes simple add/use operations. The grid UI (Layer C) will read
/// this; for now pickup (Layer B) writes to it.
///
/// Put this on the Player.
/// </summary>
public class PlayerInventory : MonoBehaviour
{
    [Header("Backpack size (cells)")]
    [SerializeField] private int width = 10;
    [SerializeField] private int height = 6;

    [Header("Hotbar")]
    [SerializeField] private int hotbarSlots = 10;

    public InventoryGrid Grid { get; private set; }
    public Hotbar Hotbar { get; private set; }

    private void Awake()
    {
        Grid = new InventoryGrid(width, height);
        Hotbar = new Hotbar(hotbarSlots);
    }

    /// <summary>Try to add an item instance to the grid. Returns false if no room.</summary>
    public bool TryAdd(ItemInstance item)
    {
        bool ok = Grid.AutoPlace(item);
        if (ok)
        {
            Debug.Log($"Picked up {item.definition.displayName} " +
                      $"(x{item.stackCount}) -> cell ({item.gridX},{item.gridY})");
            // Auto-equip weapons/tools when hands are empty.
            InventoryUI.Instance?.NotifyPickup(item);
        }
        else Debug.Log($"No room for {item.definition.displayName}");
        return ok;
    }

    /// <summary>Convenience: build an instance from a definition and add it.</summary>
    public bool TryAdd(ItemDefinition def, int count = 1)
        => TryAdd(new ItemInstance(def, count));

    /// <summary>Use the item in a hotbar slot (consumables/keys). Returns true if used.</summary>
    public bool UseHotbar(int slot, GameObject user)
    {
        var item = Hotbar.Get(slot);
        if (item == null) return false;

        bool used = item.Use(user);
        if (used && item.IsDepleted)
        {
            Grid.Remove(item);
            Hotbar.PruneMissing(Grid);
        }
        return used;
    }
}

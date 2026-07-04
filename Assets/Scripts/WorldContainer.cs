using UnityEngine;

/// <summary>
/// A lootable container in the world — locker, chest, wardrobe, corpse. It owns
/// its own InventoryGrid (same class as the backpack). Press E to open the
/// looting screen (backpack + this container side by side), drag items between.
///
/// Optionally seeded with starting loot via the Inspector.
/// Needs a Collider so the interactor's ray can hit it.
/// </summary>
public class WorldContainer : MonoBehaviour, IInteractable
{
    [Header("Container size (cells)")]
    [SerializeField] private int width = 6;
    [SerializeField] private int height = 6;
    [SerializeField] private string label = "Locker";

    [System.Serializable]
    public class Loot { public ItemDefinition item; public int count = 1; }

    [Header("Starting loot")]
    [SerializeField] private Loot[] startingLoot;

    public InventoryGrid Grid { get; private set; }

    private void Awake()
    {
        Grid = new InventoryGrid(width, height);
        if (startingLoot != null)
            foreach (var l in startingLoot)
                if (l != null && l.item != null)
                    Grid.AutoPlace(new ItemInstance(l.item, l.count));
    }

    public string GetPrompt() => $"Open {label}";

    public void Interact(GameObject interactor)
    {
        if (InventoryUI.Instance != null)
            InventoryUI.Instance.OpenContainer(Grid);
    }
}

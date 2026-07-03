using UnityEngine;

/// <summary>
/// A pickup sitting in the world. Holds which item it is (definition) and how
/// much. Implements IInteractable so the player's interactor can grab it with E.
/// On pickup it builds an ItemInstance, hands it to the inventory, and (if it
/// fit) removes itself from the world.
///
/// Needs a Collider so the interactor's raycast can hit it. Put this on a
/// pickup object (a cube for now; a real model later via the definition).
/// </summary>
public class WorldItem : MonoBehaviour, IInteractable
{
    [SerializeField] private ItemDefinition definition;
    [Min(1)] [SerializeField] private int count = 1;

    public string GetPrompt()
        => definition != null ? $"Pick up {definition.displayName}" : "Pick up";

    public void Interact(GameObject interactor)
    {
        if (definition == null) return;

        var inv = interactor.GetComponent<PlayerInventory>();
        if (inv == null) return;

        var instance = new ItemInstance(definition, count);
        if (inv.TryAdd(instance))
            Destroy(gameObject); // it fit — leave the world
        // else: no room, stays on the ground
    }
}

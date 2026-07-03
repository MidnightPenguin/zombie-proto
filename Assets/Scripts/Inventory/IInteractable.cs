using UnityEngine;

/// <summary>
/// Anything the player can look at and press E to use: item pickups now, doors /
/// buttons / levers later. The interactor doesn't care what it is — it just asks
/// for a prompt and calls Interact. One system, many interactables (composition
/// over a pile of special-case code).
/// </summary>
public interface IInteractable
{
    /// <summary>Text shown when looked at, e.g. "Pick up Medkit".</summary>
    string GetPrompt();

    /// <summary>Do the thing. 'interactor' is usually the player.</summary>
    void Interact(GameObject interactor);
}

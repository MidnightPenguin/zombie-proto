using UnityEngine;

/// <summary>
/// Always-on hotbar activation: pressing 1..0 uses the item referenced in that
/// slot, even during gameplay with the inventory closed. Assignment happens in
/// the inventory screen (drag-to-slot); this is the "use in the heat of the
/// moment" half.
///
/// For now this handles USABLE items (consumables/keys) via UseHotbar.
/// Equippable weapons fold in as a follow-up (hotbar replaces WeaponSwitcher).
///
/// Put this on the Player.
/// </summary>
public class HotbarInput : MonoBehaviour
{
    [SerializeField] private PlayerInventory inventory;

    // Keys 1..9 then 0 -> slots 0..9.
    private static readonly KeyCode[] Keys =
    {
        KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5,
        KeyCode.Alpha6, KeyCode.Alpha7, KeyCode.Alpha8, KeyCode.Alpha9, KeyCode.Alpha0
    };

    private void Awake()
    {
        if (inventory == null) inventory = GetComponent<PlayerInventory>();
    }

    private void Update()
    {
        // Don't fire hotbar while a blocking UI (inventory) is open — those keys
        // may be doing other things there, and you use hotbar during gameplay.
        if (UIState.Instance != null && UIState.Instance.AnyOpen) return;

        for (int i = 0; i < Keys.Length; i++)
            if (Input.GetKeyDown(Keys[i]))
            {
                inventory.UseHotbar(i, gameObject);
                break;
            }
    }
}

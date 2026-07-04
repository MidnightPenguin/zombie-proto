using UnityEngine;

/// <summary>
/// Lives on the player. Owns the "hand socket" and manages the CURRENTLY EQUIPPED
/// weapon (model B): equipping spawns the weapon's prefab into the hand and
/// initializes its Weapon behaviour; unequipping destroys it. Routes primary/
/// secondary input to the live weapon.
///
/// The held-item wheel tells this what weapon to equip (or none). Left/right
/// mouse are routed here for the equipped weapon.
/// </summary>
public class WeaponHolder : MonoBehaviour
{
    [Tooltip("Where weapons spawn — usually an empty childed under the camera at hand height.")]
    [SerializeField] private Transform handSocket;
    [SerializeField] private Camera playerCamera;

    private Weapon _equipped;
    private WeaponItem _equippedData;

    public bool HasWeapon => _equipped != null;

    private void Awake()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        if (handSocket == null) handSocket = playerCamera != null ? playerCamera.transform : transform;
    }

    /// <summary>Equip a weapon from its data (spawns the prefab). Null = bare hands.</summary>
    public void Equip(WeaponItem data)
    {
        Debug.Log($"[WeaponHolder] Equip called with data={(data ? data.displayName : "NULL")}, " +
                  $"prefab={(data && data.weaponPrefab ? data.weaponPrefab.name : "NULL")}, " +
                  $"handSocket={(handSocket ? handSocket.name : "NULL")}");
        if (data == _equippedData) return; // already holding it
        Unequip();

        if (data == null || data.weaponPrefab == null)
        {
            Debug.LogWarning("[WeaponHolder] No data or no prefab — nothing to spawn (bare hands).");
            return;
        }

        var go = Instantiate(data.weaponPrefab, handSocket);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;

        _equipped = go.GetComponent<Weapon>();
        if (_equipped == null)
        {
            Debug.LogWarning($"Weapon prefab '{data.displayName}' has no Weapon component.");
            Destroy(go);
            return;
        }
        _equippedData = data;
        _equipped.Initialize(data, gameObject, playerCamera);
        Debug.Log($"[WeaponHolder] Spawned {data.displayName} into {handSocket.name}.");
    }

    public void Unequip()
    {
        if (_equipped != null)
        {
            _equipped.OnUnequip();
            Destroy(_equipped.gameObject);
        }
        _equipped = null;
        _equippedData = null;
    }

    // Input routing (called by the held-item system).
    public void PrimaryDown() => _equipped?.PrimaryDown();
    public void PrimaryHeld() => _equipped?.PrimaryHeld();
    public void PrimaryUp()   => _equipped?.PrimaryUp();
    public void SecondaryDown() => _equipped?.SecondaryDown();
    public void SecondaryHeld() => _equipped?.SecondaryHeld();
    public void SecondaryUp()   => _equipped?.SecondaryUp();
}

using UnityEngine;

/// <summary>
/// Weapon slots. Number keys select a weapon: only the active weapon's model is
/// visible and only its Weapon behaviour runs (so its input is the only input
/// read). Calls OnEquip/OnHolster so weapons can reset state on switch.
///
/// Default mapping: 1 = stick (melee), 2 = gun.
/// Put this on the Player.
/// </summary>
public class WeaponSwitcher : MonoBehaviour
{
    [System.Serializable]
    public class WeaponSlot
    {
        [Tooltip("Number key that selects this weapon (e.g. Alpha1).")]
        public KeyCode key = KeyCode.Alpha1;
        [Tooltip("The visible weapon object (model) to show when active.")]
        public GameObject model;
        [Tooltip("The Weapon behaviour (Gun, Melee, ...) to enable when active.")]
        public Weapon weapon;
    }

    [SerializeField] private WeaponSlot[] weapons;
    [SerializeField] private int startIndex = 0;

    private int _active = -1;

    private void Start() => Select(Mathf.Clamp(startIndex, 0, weapons.Length - 1));

    private void Update()
    {
        for (int i = 0; i < weapons.Length; i++)
        {
            if (Input.GetKeyDown(weapons[i].key)) { Select(i); break; }
        }
    }

    private void Select(int index)
    {
        if (index == _active) return;
        _active = index;

        for (int i = 0; i < weapons.Length; i++)
        {
            bool on = (i == index);
            if (weapons[i].model != null) weapons[i].model.SetActive(on);
            if (weapons[i].weapon != null)
            {
                weapons[i].weapon.enabled = on;
                if (on) weapons[i].weapon.OnEquip();
                else    weapons[i].weapon.OnHolster();
            }
        }
    }
}

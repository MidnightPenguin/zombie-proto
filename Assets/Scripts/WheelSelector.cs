using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Held-item selector. Mouse wheel changes the CURRENTLY HELD item (instant —
/// no auto-use, no delay); the bar fades in on scroll and fades out after. The
/// held item persists until you scroll to another. LEFT-CLICK uses the held item
/// (consumable -> consume; weapon -> attack, once weapons are folded in).
///
/// "Held" is a real tracked concept (HeldItem / HeldSlot) so hand models and the
/// weapon system can key off "what's in my hand."
///
/// Two modes:
///   Gameplay  -> transient bar, wheel selects, left-click uses.
///   Inventory -> pinned visible, slots are drop targets (assign), wheel disabled.
/// </summary>
public class WheelSelector
{
    public VisualElement Root { get; }
    private readonly Hotbar _hotbar;
    private readonly PlayerInventory _inventory;
    private readonly GameObject _user;
    private readonly WeaponHolder _weapons;

    private readonly VisualElement _bar;
    private readonly Label _nameLabel;
    private VisualElement[] _slotEls;
    private Label[] _slotLabels;

    private int _held = -1;           // currently held slot (-1 = empty hands)
    private float _hideAt = -1f;
    private bool _assignMode;

    public int HeldSlot => _held;
    public ItemInstance HeldItem => _held >= 0 ? _hotbar.Get(_held) : null;
    public bool HandsEmpty => _held < 0 || _hotbar.Get(_held) == null;

    /// <summary>
    /// On pickup of a holdable item with empty hands: assign it to the first free
    /// quickslot and equip it. Returns true if it was auto-equipped.
    /// </summary>
    public bool TryAutoEquipOnPickup(ItemInstance item)
    {
        if (item == null || !item.definition.IsHoldable) return false;
        if (!HandsEmpty) return false;

        // Find the first empty slot.
        int slot = -1;
        for (int i = 0; i < _hotbar.Count; i++)
            if (_hotbar.Get(i) == null) { slot = i; break; }
        if (slot < 0) return false; // no free slot

        _hotbar.Assign(slot, item);
        RefreshSlots();
        Hold(slot); // equip + show the bar briefly
        return true;
    }

    [System.Serializable] public class Config
    {
        [Tooltip("How long the bar stays visible after the last scroll.")]
        public float visibleTime = 1.5f;
        public float fadeSpeed = 6f;
    }
    private readonly Config _cfg;

    public WheelSelector(Hotbar hotbar, PlayerInventory inventory, GameObject user, Config cfg)
    {
        _hotbar = hotbar;
        _inventory = inventory;
        _user = user;
        _weapons = user.GetComponent<WeaponHolder>();
        _cfg = cfg ?? new Config();

        Root = new VisualElement();
        Root.style.position = Position.Absolute;
        Root.style.left = 0; Root.style.right = 0; Root.style.bottom = 24;
        Root.style.alignItems = Align.Center;
        Root.pickingMode = PickingMode.Ignore;
        Root.style.opacity = 0f;

        _nameLabel = new Label("");
        _nameLabel.style.color = new Color(0.92f, 0.94f, 0.96f);
        _nameLabel.style.fontSize = 16;
        _nameLabel.style.marginBottom = 6;
        _nameLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
        Root.Add(_nameLabel);

        _bar = new VisualElement();
        _bar.style.flexDirection = FlexDirection.Row;
        Root.Add(_bar);

        BuildSlots();
    }

    private void BuildSlots()
    {
        if (_hotbar == null) { _slotEls = new VisualElement[0]; _slotLabels = new Label[0]; return; }
        _slotEls = new VisualElement[_hotbar.Count];
        _slotLabels = new Label[_hotbar.Count];
        for (int i = 0; i < _hotbar.Count; i++)
        {
            var slot = new VisualElement();
            slot.pickingMode = PickingMode.Position; // drop target in assign mode
            slot.style.width = 48; slot.style.height = 48;
            slot.style.marginRight = 5;
            SetBorder(slot, 1, new Color(0.28f, 0.29f, 0.32f));
            slot.style.backgroundColor = new Color(0.13f, 0.14f, 0.16f, 0.9f);
            slot.style.alignItems = Align.Center;
            slot.style.justifyContent = Justify.Center;

            var lbl = new Label("");
            lbl.style.fontSize = 8;
            lbl.style.color = new Color(0.85f, 0.87f, 0.9f);
            lbl.style.whiteSpace = WhiteSpace.Normal;
            slot.Add(lbl);

            _slotEls[i] = slot;
            _slotLabels[i] = lbl;
            _bar.Add(slot);
        }
        RefreshSlots();
    }

    public void SetAssignMode(bool on, DragSession drag)
    {
        _assignMode = on;
        drag.ClearSlots();
        if (on)
        {
            for (int i = 0; i < _slotEls.Length; i++)
            {
                int index = i;
                drag.RegisterSlot(_slotEls[index], item => { _hotbar.Assign(index, item); RefreshSlots(); });
            }
            Root.style.opacity = 1f;
        }
        HighlightHeld();
    }

    // Gameplay tick (InventoryUI calls this only when no UI is open).
    public void Tick()
    {
        HandleWheel();
        HandleNumberKeys();
        HandleUse();
        HandleFade();
    }

    private void HandleWheel()
    {
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) < 0.01f) return;
        int dir = scroll > 0 ? -1 : 1;
        int next = NextNonEmpty(_held, dir);
        if (next < 0) return;
        Hold(next);
    }

    private void HandleNumberKeys()
    {
        for (int i = 0; i < _hotbar.Count && i < 10; i++)
        {
            KeyCode k = (i < 9) ? KeyCode.Alpha1 + i : KeyCode.Alpha0;
            if (Input.GetKeyDown(k) && _hotbar.Get(i) != null) Hold(i);
        }
    }

    // Left-click / right-click use the held item.
    private void HandleUse()
    {
        if (_held < 0) return;
        var item = _hotbar.Get(_held);
        var weaponData = WeaponOf(item);

        if (weaponData != null && _weapons != null)
        {
            // Held a weapon: route mouse to the equipped weapon behaviour.
            if (Input.GetMouseButtonDown(0)) _weapons.PrimaryDown();
            if (Input.GetMouseButton(0))     _weapons.PrimaryHeld();
            if (Input.GetMouseButtonUp(0))   _weapons.PrimaryUp();
            if (Input.GetMouseButtonDown(1)) _weapons.SecondaryDown();
            if (Input.GetMouseButton(1))     _weapons.SecondaryHeld();
            if (Input.GetMouseButtonUp(1))   _weapons.SecondaryUp();
            return;
        }

        // Held a consumable: left-click uses/consumes it.
        if (Input.GetMouseButtonDown(0))
        {
            bool used = _inventory.UseHotbar(_held, _user);
            if (used)
            {
                if (_hotbar.Get(_held) == null) { _held = NextNonEmpty(_held, 1); EquipHeld(_hotbar.Get(_held)); }
                RefreshSlots();
                ShowBriefly();
            }
        }
    }

    private void Hold(int index)
    {
        _held = index;
        var item = _hotbar.Get(index);
        _nameLabel.text = item != null ? item.definition.displayName : "";
        HighlightHeld();
        ShowBriefly();
        EquipHeld(item); // spawn the weapon into the hand (or bare hands)
    }

    private WeaponItem WeaponOf(ItemInstance item)
        => item != null ? item.definition as WeaponItem : null;

    private void EquipHeld(ItemInstance item)
    {
        if (_weapons == null)
        {
            Debug.LogWarning("[Wheel] No WeaponHolder on player — can't equip weapons.");
            return;
        }
        var wd = WeaponOf(item);
        Debug.Log($"[Wheel] Hold item={(item != null ? item.definition.displayName : "none")}, " +
                  $"weaponData={(wd ? wd.displayName : "none (not a weapon)")}");
        _weapons.Equip(wd); // null data -> bare hands
    }

    private void ShowBriefly() => _hideAt = Time.unscaledTime + _cfg.visibleTime;

    private void HandleFade()
    {
        if (_assignMode) { Root.style.opacity = 1f; return; }
        float target = (_hideAt > 0f && Time.unscaledTime < _hideAt) ? 1f : 0f;
        Root.style.opacity = Mathf.MoveTowards(Root.resolvedStyle.opacity, target,
                                               _cfg.fadeSpeed * Time.unscaledDeltaTime);
    }

    private int NextNonEmpty(int from, int dir)
    {
        int n = _hotbar.Count;
        for (int step = 1; step <= n; step++)
        {
            int i = ((from + dir * step) % n + n) % n;
            if (_hotbar.Get(i) != null) return i;
        }
        // If nothing else, keep current if it's non-empty, else -1.
        return (from >= 0 && _hotbar.Get(from) != null) ? from : -1;
    }

    private void HighlightHeld()
    {
        for (int i = 0; i < _slotEls.Length; i++)
        {
            bool h = (i == _held);
            SetBorder(_slotEls[i], h ? 2 : 1,
                h ? new Color(0.4f, 0.7f, 1f) : new Color(0.28f, 0.29f, 0.32f));
            _slotEls[i].style.scale = new Scale(h ? new Vector3(1.12f, 1.12f, 1f) : Vector3.one);
        }
    }

    public void RefreshSlots()
    {
        for (int i = 0; i < _hotbar.Count; i++)
        {
            var item = _hotbar.Get(i);
            _slotLabels[i].text = item != null ? item.definition.displayName : "";
        }
        HighlightHeld();
    }

    private static void SetBorder(VisualElement e, float w, Color c)
    {
        e.style.borderTopWidth = w; e.style.borderBottomWidth = w;
        e.style.borderLeftWidth = w; e.style.borderRightWidth = w;
        e.style.borderTopColor = e.style.borderBottomColor =
            e.style.borderLeftColor = e.style.borderRightColor = c;
    }
}

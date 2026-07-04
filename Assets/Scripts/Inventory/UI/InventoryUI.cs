using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// The inventory SCREEN. Composes grid views + one shared drag session + the
/// input gate. Tab opens just the backpack; a container (locker/chest) opens the
/// backpack alongside the container's grid, and drag works between them.
///
/// The backpack and any container are the SAME thing (an InventoryGrid shown via
/// a GridView) — this screen just decides which grids to show.
///
/// Put on a GameObject with a UIDocument (Source = InventoryPanel.uxml).
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class InventoryUI : MonoBehaviour
{
    public static InventoryUI Instance { get; private set; }

    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private float cellSize = 48f;
    [SerializeField] private KeyCode toggleKey = KeyCode.Tab;

    private VisualElement _root;
    private VisualElement _gridsHost;   // where grid views mount
    private VisualElement _overlay;     // drag ghost/highlight layer (on top)
    private DragSession _drag;
    private GridView _backpackView;
    private GridView _containerView;    // present only when looting
    private WheelSelector _wheel;

    [Header("Wheel selector")]
    [SerializeField] private WheelSelector.Config wheelConfig = new WheelSelector.Config();

    private bool _open;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    private void OnEnable()
    {
        var tree = GetComponent<UIDocument>().rootVisualElement;
        _root = tree.Q<VisualElement>("root");

        if (inventory == null) inventory = FindFirstObjectByType<PlayerInventory>();

        // Repurpose the panel's gridArea host: we mount grid views into a host row.
        var panel = tree.Q<VisualElement>("panel");
        _gridsHost = new VisualElement();
        _gridsHost.style.flexDirection = FlexDirection.Row;
        // Insert host before the hint label.
        var oldGridArea = tree.Q<VisualElement>("gridArea");
        oldGridArea.style.display = DisplayStyle.None; // hide the static one from UXML
        panel.Insert(panel.IndexOf(oldGridArea), _gridsHost);

        // Overlay for drag visuals, covering the whole screen root.
        _overlay = new VisualElement();
        _overlay.style.position = Position.Absolute;
        _overlay.style.left = 0; _overlay.style.top = 0;
        _overlay.style.right = 0; _overlay.style.bottom = 0;
        _overlay.pickingMode = PickingMode.Ignore;
        _root.Add(_overlay);

        _drag = new DragSession(_overlay, cellSize);

        SetOpen(false);
    }

    private void EnsureWheel()
    {
        if (_wheel != null) return;
        if (inventory == null || inventory.Hotbar == null) return; // wait for Awake
        _wheel = new WheelSelector(inventory.Hotbar, inventory, inventory.gameObject, wheelConfig);
        _root.parent.Add(_wheel.Root); // always-rendered sibling of the panel
    }

    private void Update()
    {
        EnsureWheel();

        // Tab toggles the plain backpack (only when not already looting).
        if (Input.GetKeyDown(toggleKey))
        {
            if (_open) Close();
            else OpenBackpack();
        }
        _drag?.Update(); // R-to-rotate while dragging

        // Wheel-selector runs during gameplay only.
        if (UIState.Instance == null || !UIState.Instance.AnyOpen)
            _wheel?.Tick();
    }

    /// <summary>Open just the backpack.</summary>
    /// <summary>Called on item pickup; lets the wheel auto-equip weapons/tools
    /// when hands are empty.</summary>
    public void NotifyPickup(ItemInstance item)
    {
        EnsureWheel();
        _wheel?.TryAutoEquipOnPickup(item);
    }

    public void OpenBackpack() => OpenScreen(null);

    /// <summary>Open the backpack alongside a container's grid (looting).</summary>
    public void OpenContainer(InventoryGrid containerGrid) => OpenScreen(containerGrid);

    private void OpenScreen(InventoryGrid containerGrid)
    {
        _gridsHost.Clear();

        _backpackView = new GridView(inventory.Grid, cellSize, _drag);
        var bagCol = LabeledColumn("BACKPACK", _backpackView.Root);
        _gridsHost.Add(bagCol);

        if (containerGrid != null)
        {
            _containerView = new GridView(containerGrid, cellSize, _drag);
            var contCol = LabeledColumn("CONTAINER", _containerView.Root);
            contCol.style.marginLeft = 24;
            _gridsHost.Add(contCol);
        }
        else _containerView = null;

        // The wheel-selector bar becomes the assign surface while the inventory
        // is open: pinned visible + its slots are drop targets.
        _wheel?.RefreshSlots();
        _wheel?.SetAssignMode(true, _drag);

        SetOpen(true);
    }

    private VisualElement LabeledColumn(string title, VisualElement gridRoot)
    {
        var col = new VisualElement();
        col.style.alignItems = Align.Center;
        var lbl = new Label(title); lbl.AddToClassList("inv-title");
        col.Add(lbl);
        col.Add(gridRoot);
        return col;
    }

    public void Close()
    {
        _gridsHost.Clear();
        _drag.ClearSlots();
        _wheel?.SetAssignMode(false, _drag);
        _wheel?.RefreshSlots();
        _backpackView = null;
        _containerView = null;
        SetOpen(false);
    }

    private void SetOpen(bool open)
    {
        _open = open;
        if (_root != null)
            _root.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;

        // Gate gameplay input via the central UIState.
        if (UIState.Instance != null)
        {
            if (open) UIState.Instance.PushBlocker(this);
            else UIState.Instance.PopBlocker(this);
        }
    }
}

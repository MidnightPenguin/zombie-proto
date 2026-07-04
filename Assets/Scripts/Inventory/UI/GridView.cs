using System;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Renders ONE InventoryGrid (backpack, chest, locker — all the same thing) into
/// a VisualElement, and handles drag-and-drop. Dragging works BETWEEN grid views:
/// a drag started here can be dropped on any GridView, moving the item across
/// grids. This is why loot containers cost almost nothing — a container is just
/// another GridView.
///
/// Not a MonoBehaviour — it's a plain controller a screen creates and attaches to
/// a container element. The owning screen wires multiple GridViews to share one
/// DragSession so items can cross between them.
/// </summary>
public class GridView
{
    public InventoryGrid Grid { get; }
    public VisualElement Root { get; }          // the grid-area element
    private readonly VisualElement _cells;
    private readonly VisualElement _items;
    private readonly float _cell;
    private readonly DragSession _drag;

    public GridView(InventoryGrid grid, float cellSize, DragSession dragSession)
    {
        Grid = grid;
        _cell = cellSize;
        _drag = dragSession;

        Root = new VisualElement();
        Root.AddToClassList("grid-area");
        Root.style.width = grid.Width * cellSize;
        Root.style.height = grid.Height * cellSize;

        _cells = new VisualElement(); _cells.AddToClassList("grid-cells");
        _items = new VisualElement(); _items.AddToClassList("grid-items");
        Root.Add(_cells);
        Root.Add(_items);

        BuildCells();
        Refresh();

        // Register this grid as a drop target (the DragSession finds which grid
        // the pointer is over on release via pointer capture).
        _drag.RegisterTarget(this);
    }

    public void BuildCells()
    {
        _cells.Clear();
        for (int y = 0; y < Grid.Height; y++)
            for (int x = 0; x < Grid.Width; x++)
            {
                var c = new VisualElement();
                c.AddToClassList("cell");
                c.style.left = x * _cell; c.style.top = y * _cell;
                c.style.width = _cell; c.style.height = _cell;
                _cells.Add(c);
            }
    }

    public void Refresh()
    {
        _items.Clear();
        foreach (var item in Grid.Items)
            _items.Add(BuildItemElement(item));
    }

    private VisualElement BuildItemElement(ItemInstance item)
    {
        var block = new VisualElement();
        block.AddToClassList("item");
        block.style.left = item.gridX * _cell;
        block.style.top = item.gridY * _cell;
        block.style.width = item.Width * _cell;
        block.style.height = item.Height * _cell;
        block.userData = item;

        string label = item.definition.displayName;
        if (item.definition.IsStackable && item.stackCount > 1) label += $" x{item.stackCount}";
        var text = new Label(label); text.AddToClassList("item-label");
        block.Add(text);

        // Start a drag from this item.
        block.RegisterCallback<PointerDownEvent>(evt =>
        {
            if (evt.button != 0) return;
            _drag.Begin(this, item, block, evt);
            evt.StopPropagation();
        });

        return block;
    }

    // --- helpers used by DragSession ---

    public bool ScreenToCell(Vector2 screenPos, out int x, out int y)
    {
        Vector2 local = Root.WorldToLocal(screenPos);
        x = Mathf.FloorToInt(local.x / _cell);
        y = Mathf.FloorToInt(local.y / _cell);
        return Grid.InBounds(x, y);
    }

    public float CellSize => _cell;
    public VisualElement ItemsLayer => _items;
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Shared drag "brain" for one screen. Owns the dragged item and coordinates
/// drops across any number of GridViews (drag within a grid OR between grids).
///
/// Uses POINTER CAPTURE: on pointer-down we capture the pointer to a single
/// handling element, so every move/up routes to us regardless of what's under
/// the cursor (the ghost, another grid, empty space). This is the reliable UI
/// Toolkit drag pattern and avoids the overlay swallowing events.
/// </summary>
public class DragSession
{
    private readonly VisualElement _overlay;   // holds ghost + highlight, on top
    private readonly float _cell;
    private readonly List<GridView> _targets = new();
    // Hotbar slots that can receive a dropped item as a REFERENCE (no grid move).
    private readonly List<(VisualElement el, System.Action<ItemInstance> onDrop)> _slots = new();

    private GridView _fromGrid;
    private ItemInstance _item;
    private VisualElement _sourceEl;
    private VisualElement _ghost;
    private VisualElement _highlight;
    private bool _dragging;
    private int _pointerId;
    private Vector2 _pointerScreen;

    public DragSession(VisualElement overlay, float cellSize)
    {
        _overlay = overlay;
        _cell = cellSize;
    }

    public void Update()
    {
        if (_dragging && Input.GetKeyDown(KeyCode.R) && _item != null)
        {
            _item.rotated = !_item.rotated;
            SizeGhost();
            UpdateHighlight();
        }
    }

    public void RegisterTarget(GridView g) { if (!_targets.Contains(g)) _targets.Add(g); }

    /// <summary>Register a hotbar slot element as a reference-drop target.</summary>
    public void RegisterSlot(VisualElement el, System.Action<ItemInstance> onDrop)
        => _slots.Add((el, onDrop));

    public void ClearSlots() => _slots.Clear();

    // Called by GridView on an item's PointerDown. We capture the pointer to the
    // source element so ALL subsequent move/up come to us.
    public void Begin(GridView from, ItemInstance item, VisualElement sourceEl, PointerDownEvent evt)
    {
        if (_dragging) return;

        _fromGrid = from;
        _item = item;
        _sourceEl = sourceEl;
        _dragging = true;
        _pointerId = evt.pointerId;
        _pointerScreen = evt.position;

        sourceEl.CapturePointer(_pointerId);
        sourceEl.RegisterCallback<PointerMoveEvent>(OnMove);
        sourceEl.RegisterCallback<PointerUpEvent>(OnUp);

        // Ghost follows cursor.
        _ghost = new VisualElement();
        _ghost.AddToClassList("item");
        _ghost.AddToClassList("ghost");
        _ghost.pickingMode = PickingMode.Ignore;
        var lbl = new Label(item.definition.displayName);
        lbl.AddToClassList("item-label");
        lbl.pickingMode = PickingMode.Ignore;
        _ghost.Add(lbl);
        _overlay.Add(_ghost);
        SizeGhost();

        _highlight = new VisualElement();
        _highlight.AddToClassList("drop-highlight");
        _highlight.pickingMode = PickingMode.Ignore;
        _highlight.style.display = DisplayStyle.None;
        _overlay.Add(_highlight);

        sourceEl.style.visibility = Visibility.Hidden;
        MoveGhost(_pointerScreen);
        UpdateHighlight();
    }

    private void OnMove(PointerMoveEvent evt)
    {
        if (!_dragging) return;
        _pointerScreen = evt.position;
        MoveGhost(_pointerScreen);
        UpdateHighlight();
    }

    private void OnUp(PointerUpEvent evt)
    {
        if (!_dragging) return;
        _pointerScreen = evt.position;

        var item = _item;
        var fromGrid = _fromGrid;
        bool committed = false;

        // First: did we drop onto a hotbar slot? Assign a reference; the item
        // stays put in its grid (reference model).
        foreach (var slot in _slots)
        {
            if (slot.el == null || slot.el.panel == null) continue;  // detached
            var wb = slot.el.worldBound;
            if (wb.width <= 0f || wb.height <= 0f) continue;         // not laid out
            if (wb.Contains(_pointerScreen))
            {
                slot.onDrop(item);
                Finish();
                fromGrid.Refresh();
                return;
            }
        }

        // Otherwise: normal grid drop.
        GridView target = GridUnderPointer(_pointerScreen);

        if (target != null && target.ScreenToCell(_pointerScreen, out int cx, out int cy))
        {
            int ox = cx - (item.Width - 1) / 2;
            int oy = cy - (item.Height - 1) / 2;
            bool sameGrid = target == fromGrid;

            if (target.Grid.Fits(item, ox, oy, ignore: sameGrid ? item : null))
            {
                if (sameGrid) target.Grid.MoveTo(item, ox, oy);
                else { fromGrid.Grid.Remove(item); target.Grid.PlaceAt(item, ox, oy); }
                committed = true;
                Finish();
                fromGrid.Refresh();
                target.Refresh();
            }
        }

        if (!committed)
        {
            Finish();
            fromGrid.Refresh(); // restore the hidden source item
        }
    }

    private GridView GridUnderPointer(Vector2 screenPos)
    {
        foreach (var g in _targets)
            if (g.ScreenToCell(screenPos, out _, out _))
                return g;
        return null;
    }

    private void UpdateHighlight()
    {
        if (!_dragging) return;
        GridView g = GridUnderPointer(_pointerScreen);
        if (g == null || !g.ScreenToCell(_pointerScreen, out int cx, out int cy)) { HideHighlight(); return; }

        int ox = cx - (_item.Width - 1) / 2;
        int oy = cy - (_item.Height - 1) / 2;
        bool fits = g.Grid.Fits(_item, ox, oy, ignore: g == _fromGrid ? _item : null);
        ShowHighlight(g, ox, oy, fits);
    }

    private void MoveGhost(Vector2 screenPos)
    {
        if (_ghost == null) return;
        Vector2 local = _overlay.WorldToLocal(screenPos);
        _ghost.style.left = local.x - (_item.Width * _cell) / 2f;
        _ghost.style.top = local.y - (_item.Height * _cell) / 2f;
    }

    private void SizeGhost()
    {
        if (_ghost == null) return;
        _ghost.style.width = _item.Width * _cell;
        _ghost.style.height = _item.Height * _cell;
    }

    private void ShowHighlight(GridView grid, int ox, int oy, bool fits)
    {
        if (_highlight == null) return;
        _highlight.style.display = DisplayStyle.Flex;
        Vector2 gridWorld = grid.Root.LocalToWorld(new Vector2(ox * _cell, oy * _cell));
        Vector2 local = _overlay.WorldToLocal(gridWorld);
        _highlight.style.left = local.x;
        _highlight.style.top = local.y;
        _highlight.style.width = _item.Width * _cell;
        _highlight.style.height = _item.Height * _cell;
        _highlight.EnableInClassList("ok", fits);
        _highlight.EnableInClassList("bad", !fits);
    }

    private void HideHighlight()
    {
        if (_highlight != null) _highlight.style.display = DisplayStyle.None;
    }

    private void Finish()
    {
        if (_sourceEl != null)
        {
            _sourceEl.style.visibility = Visibility.Visible;
            if (_sourceEl.HasPointerCapture(_pointerId)) _sourceEl.ReleasePointer(_pointerId);
            _sourceEl.UnregisterCallback<PointerMoveEvent>(OnMove);
            _sourceEl.UnregisterCallback<PointerUpEvent>(OnUp);
        }
        _ghost?.RemoveFromHierarchy(); _ghost = null;
        _highlight?.RemoveFromHierarchy(); _highlight = null;
        _sourceEl = null;
        _item = null;
        _fromGrid = null;
        _dragging = false;
    }
}

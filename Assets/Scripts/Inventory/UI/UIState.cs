using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central gate for "is a blocking UI open?" Any screen (inventory, container,
/// later a pause menu or dialogue) registers itself while open. Gameplay control
/// scripts are disabled whenever ONE OR MORE blockers are active, and only
/// re-enabled when ALL are closed — so two menus can't stomp each other's state.
///
/// Put this on the Player and assign the gameplay scripts to gate.
/// </summary>
public class UIState : MonoBehaviour
{
    public static UIState Instance { get; private set; }

    [Tooltip("Gameplay scripts disabled while any blocking UI is open " +
             "(motor, look, weapons, switcher, interactor).")]
    [SerializeField] private MonoBehaviour[] gameplayControls;

    private readonly HashSet<object> _blockers = new();

    public bool AnyOpen => _blockers.Count > 0;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    /// <summary>A UI declares it's open. Pass 'this' as the key.</summary>
    public void PushBlocker(object key)
    {
        _blockers.Add(key);
        Apply();
    }

    /// <summary>A UI declares it's closed.</summary>
    public void PopBlocker(object key)
    {
        _blockers.Remove(key);
        Apply();
    }

    private void Apply()
    {
        bool open = AnyOpen;

        // Disable gameplay control while any UI is open.
        foreach (var mb in gameplayControls)
            if (mb != null) mb.enabled = !open;

        // Cursor: free while a UI is open, locked during gameplay.
        UnityEngine.Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        UnityEngine.Cursor.visible = open;
    }
}

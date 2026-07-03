using UnityEngine;

/// <summary>
/// Bare-bones on-screen HUD using IMGUI (OnGUI) — no Canvas setup needed, which
/// keeps the gray box fast. Shows a health readout and a death overlay.
///
/// IMGUI is fine for prototyping; swap to a proper UI Canvas when you build the
/// real HUD. Put this on the Player (needs the PlayerHealth on the same object).
/// </summary>
[RequireComponent(typeof(PlayerHealth))]
public class PlayerHUD : MonoBehaviour
{
    private PlayerHealth _health;

    private void Awake() => _health = GetComponent<PlayerHealth>();

    private void OnGUI()
    {
        // --- health readout (top-left) ---
        var boxStyle = new GUIStyle(GUI.skin.box) { fontSize = 18 };
        GUI.Box(new Rect(20, 20, 200, 34),
                $"Health: {Mathf.CeilToInt(_health.Current)}", boxStyle);

        // --- death overlay ---
        if (_health.IsDead)
        {
            // Dim the screen.
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            var center = new GUIStyle
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 64,
                fontStyle = FontStyle.Bold
            };
            center.normal.textColor = new Color(0.8f, 0.1f, 0.1f);
            GUI.Label(new Rect(0, Screen.height * 0.5f - 80, Screen.width, 80), "YOU DIED", center);

            var sub = new GUIStyle
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 24
            };
            sub.normal.textColor = Color.white;
            GUI.Label(new Rect(0, Screen.height * 0.5f + 10, Screen.width, 40), "Press R to restart", sub);
        }
    }
}

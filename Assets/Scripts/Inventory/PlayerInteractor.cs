using UnityEngine;

/// <summary>
/// Raycasts from the camera each frame to find what the player is looking at.
/// If it's an IInteractable in range, shows its prompt and lets E trigger it.
/// Also draws a simple crosshair (which we never added before) so you can aim
/// pickups and shots.
///
/// Put this on the Player.
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] private Camera cam;
    [SerializeField] private float reach = 3f;
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [Tooltip("What the interaction ray can hit. Default = everything.")]
    [SerializeField] private LayerMask mask = ~0;

    private IInteractable _current;
    private string _prompt;

    private void Awake()
    {
        if (cam == null) cam = Camera.main;
    }

    private void Update()
    {
        _current = null;
        _prompt = null;

        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, reach, mask))
        {
            // Interactable could be on the hit object or a parent.
            var interactable = hit.collider.GetComponentInParent<IInteractable>();
            if (interactable != null)
            {
                _current = interactable;
                _prompt = interactable.GetPrompt();
            }
        }

        if (_current != null && Input.GetKeyDown(interactKey))
            _current.Interact(gameObject);
    }

    private void OnGUI()
    {
        // Crosshair dot at screen centre.
        float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f;
        GUI.color = new Color(1f, 1f, 1f, 0.7f);
        GUI.DrawTexture(new Rect(cx - 2, cy - 2, 4, 4), Texture2D.whiteTexture);
        GUI.color = Color.white;

        // Interaction prompt just below centre.
        if (!string.IsNullOrEmpty(_prompt))
        {
            var style = new GUIStyle
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 18,
                fontStyle = FontStyle.Bold
            };
            style.normal.textColor = Color.white;
            GUI.Label(new Rect(0, cy + 24, Screen.width, 28), $"[{interactKey}] {_prompt}", style);
        }
    }
}

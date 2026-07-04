using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Player health + death. Zombie attacks call TakeDamage. At zero health the
/// player dies: control is disabled and a death flag flips (a UI screen reads
/// it). Pressing the restart key reloads the scene.
///
/// Deliberately simple for the gray box — no regen, no fancy death cam. This is
/// where the infection clock / adrenaline hook in later.
/// Put this on the Player.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private float maxHealth = 100f;

    [Header("Death")]
    [Tooltip("Scripts to disable on death (motor, look, weapons, switcher).")]
    [SerializeField] private MonoBehaviour[] disableOnDeath;
    [SerializeField] private KeyCode restartKey = KeyCode.R;

    public float Current { get; private set; }
    public float Max => maxHealth;
    public float Normalized => maxHealth > 0f ? Current / maxHealth : 0f;
    public bool IsDead { get; private set; }

    private void Awake() => Current = maxHealth;

    private void Update()
    {
        // Allow restart once dead.
        if (IsDead && Input.GetKeyDown(restartKey))
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void Heal(float amount)
    {
        if (IsDead) return;
        Current = Mathf.Min(maxHealth, Current + amount);
        Debug.Log($"Healed {amount}. Health: {Current}");
    }

    public void TakeDamage(float amount)
    {
        if (IsDead) return;
        Current = Mathf.Max(0f, Current - amount);
        if (Current <= 0f) Die();
    }

    private void Die()
    {
        IsDead = true;

        // Free the cursor so the player can see/click the death screen.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Turn off player control.
        foreach (var mb in disableOnDeath)
            if (mb != null) mb.enabled = false;

        Debug.Log("PLAYER DEAD — press R to restart");
    }
}

using UnityEngine;

/// <summary>
/// Minimal player health so zombie attacks have a consequence. Deliberately
/// simple for the gray box — no regen, no UI yet. Other systems call TakeDamage.
///
/// (Later this is where the infection clock, adrenaline, etc. hook in.)
/// Put this on the Player.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private float maxHealth = 100f;

    public float Current { get; private set; }
    public bool IsDead => Current <= 0f;

    private void Awake() => Current = maxHealth;

    public void TakeDamage(float amount)
    {
        if (IsDead) return;
        Current = Mathf.Max(0f, Current - amount);
        Debug.Log($"Player took {amount} damage. Health: {Current}");
        if (IsDead)
            Debug.Log("PLAYER DEAD"); // hook death handling here later
    }
}

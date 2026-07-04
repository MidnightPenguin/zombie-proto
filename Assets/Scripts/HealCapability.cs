using UnityEngine;

/// <summary>
/// A concrete ItemCapability: heals the user's PlayerHealth. Authored as an
/// asset (Create > Inventory > Capabilities > Heal), then dropped onto an item
/// definition's Capabilities list. A "Medkit" = a definition with this + Max
/// Uses 1 + Consumed On Use.
///
/// Composition payoff: no Consumable subclass — a medkit is just an item that
/// HAS a Heal capability.
/// </summary>
[CreateAssetMenu(fileName = "Heal", menuName = "Item/Capabilities/Heal")]
public class HealCapability : ItemCapability
{
    [SerializeField] private float amount = 40f;

    public override bool Execute(ItemUseContext ctx)
    {
        if (ctx.user == null) return false;
        var health = ctx.user.GetComponent<PlayerHealth>();
        if (health == null || health.IsDead) return false;
        if (health.Current >= health.Max) return false; // don't waste at full
        health.Heal(amount);
        return true;
    }
}

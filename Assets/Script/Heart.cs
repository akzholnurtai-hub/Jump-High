
// Жүрек: ойыншыға тисе HP қосады.
public class Heart : Hazard
{
    protected override float LifeTime => Items.pickupLifetime;

    protected override void OnHitPlayer(Health player)
    {
        player.Heal(Items.heartHeal);
        Juice.Play(FxEvent.Heal, player.transform.position + UnityEngine.Vector3.up);
    }
}

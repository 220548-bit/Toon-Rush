using UnityEngine;

public class FlyAbility : CharacterAbility
{
    [SerializeField] private float flyDuration = 6f;
    [SerializeField] private float flyHeight = 3f;
    
    public override void UseAbility(PlayerController player, CharacterStats stats)
    {
        base.UseAbility(player, stats);
        
        stats.isFlying = true;
        // Implement flying mechanics in PlayerController
        Invoke(nameof(StopFlying), flyDuration);
    }
    
    private void StopFlying()
    {
        PlayerController player = GetComponent<PlayerController>();
        if (player != null)
            player.GetStats().isFlying = false;
    }
}
using UnityEngine;

public class InvisibilityAbility : CharacterAbility
{
    [SerializeField] private float invisibilityDuration = 4f;
    
    public override void UseAbility(PlayerController player, CharacterStats stats)
    {
        base.UseAbility(player, stats);
        player.ApplyInvisibility(invisibilityDuration);
    }
}
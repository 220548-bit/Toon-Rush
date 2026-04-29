using UnityEngine;

public class DoubleJumpAbility : CharacterAbility
{
    [SerializeField] private float jumpBoost = 1.5f;
    [SerializeField] private float doubleJumpDuration = 5f;
    
    private float doubleJumpTimer;
    
    public override void UseAbility(PlayerController player, CharacterStats stats)
    {
        base.UseAbility(player, stats);
        
        stats.currentJumpHeight *= jumpBoost;
        doubleJumpTimer = doubleJumpDuration;
    }
    
    protected override void Update()
    {
        base.Update();
        
        if (doubleJumpTimer > 0)
            doubleJumpTimer -= Time.deltaTime;
    }
}
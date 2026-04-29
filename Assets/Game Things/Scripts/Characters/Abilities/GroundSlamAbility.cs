using UnityEngine;

public class GroundSlamAbility : CharacterAbility
{
    [SerializeField] private float freezeRadius = 10f;
    [SerializeField] private float freezeDuration = 3f;
    
    public override void UseAbility(PlayerController player, CharacterStats stats)
    {
        base.UseAbility(player, stats);
        
        Collider[] collidersInRadius = Physics.OverlapSphere(transform.position, freezeRadius);
        
        foreach (Collider col in collidersInRadius)
        {
            if (col.CompareTag("Player") && col.GetComponent<PlayerController>() != player)
            {
                PlayerController otherPlayer = col.GetComponent<PlayerController>();
                if (otherPlayer != null)
                    otherPlayer.ApplyFreeze(freezeDuration);
            }
        }
    }
}
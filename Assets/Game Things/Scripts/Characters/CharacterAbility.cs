using UnityEngine;

public abstract class CharacterAbility : MonoBehaviour
{
    [SerializeField] protected CharacterType abilityCharacterType;
    [SerializeField] protected float abilityCooldown = 10f;
    [SerializeField] protected ParticleSystem abilityVFX;
    [SerializeField] protected AudioClip abilitySFX;
    
    protected float cooldownTimer;

    public virtual void UseAbility(NetworkedPlayerController player, CharacterStats stats)
    {
        if(cooldownTimer >0) return;

        PlayVFXAndSFX();
        cooldownTimer = abilityCooldown;
    }
    
    public virtual void UseAbility(PlayerController player, CharacterStats stats)
    {
        if (cooldownTimer > 0) return;
        
        PlayVFXAndSFX();
        cooldownTimer = abilityCooldown;
    }
    
    protected virtual void Update()
    {
        cooldownTimer -= Time.deltaTime;
    }
    
    protected void PlayVFXAndSFX()
    {
        if (abilityVFX != null)
            Instantiate(abilityVFX, transform.position, Quaternion.identity);
        
        if (abilitySFX != null)
            AudioSource.PlayClipAtPoint(abilitySFX, transform.position);
    }
    
    public float GetCooldownRemaining() => Mathf.Max(0, cooldownTimer);
}
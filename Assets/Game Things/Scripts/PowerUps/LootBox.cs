using UnityEngine;

public class LootBox : MonoBehaviour
{
    [SerializeField] private float spinSpeed = 360f;
    [SerializeField] private float collectRadius = 2f;
    private PowerUpType containedPowerUp;
    private bool isCollected;
    private ParticleSystem collectVFX;
    
    private void Start()
    {
        containedPowerUp = GetRandomPowerUp();
    }
    
    private void Update()
    {
        // Rotate loot box
        transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime);
    }
    
    private void OnTriggerEnter(Collider collision)
    {
        if (isCollected) return;
        
        PlayerController player = collision.GetComponent<PlayerController>();
        if (player != null)
        {
            ApplyPowerUp(player);
            CollectLootBox();
        }
    }
    
    private void ApplyPowerUp(PlayerController player)
    {
        CharacterStats stats = player.GetStats();
        PowerUpManager powerUpManager = FindObjectOfType<PowerUpManager>();
        PowerUpData powerUpData = powerUpManager.GetPowerUpData(containedPowerUp);
        
        switch (containedPowerUp)
        {
            case PowerUpType.SpeedBoost5x:
                player.ApplySpeedBoost(powerUpData.value, powerUpData.duration);
                break;
            
            case PowerUpType.FreezeEnemies:
                FreezeNearbyEnemies(player, powerUpData.value, powerUpData.duration);
                break;
            
            case PowerUpType.SlowOthers:
                SlowNearbyEnemies(player, powerUpData.value, powerUpData.duration);
                break;
            
            case PowerUpType.DoubleJump:
                stats.currentJumpHeight *= powerUpData.value;
                Invoke(nameof(ResetJumpHeight), powerUpData.duration);
                break;
            
            case PowerUpType.Invisibility:
                player.ApplyInvisibility(powerUpData.duration);
                break;
        }
    }
    
    private void FreezeNearbyEnemies(PlayerController player, float radius, float duration)
    {
        Collider[] collidersInRadius = Physics.OverlapSphere(transform.position, radius);
        
        foreach (Collider col in collidersInRadius)
        {
            if (col.CompareTag("Player"))
            {
                PlayerController otherPlayer = col.GetComponent<PlayerController>();
                if (otherPlayer != null && otherPlayer != player)
                    otherPlayer.ApplyFreeze(duration);
            }
        }
    }
    
    private void SlowNearbyEnemies(PlayerController player, float slowFactor, float duration)
    {
        Collider[] collidersInRadius = Physics.OverlapSphere(transform.position, 8f);
        
        foreach (Collider col in collidersInRadius)
        {
            if (col.CompareTag("Player"))
            {
                PlayerController otherPlayer = col.GetComponent<PlayerController>();
                if (otherPlayer != null && otherPlayer != player)
                    otherPlayer.ApplySlowness(slowFactor, duration);
            }
        }
    }
    
    private void ResetJumpHeight()
    {
        // Find player and reset
    }
    
    private void CollectLootBox()
    {
        isCollected = true;
        
        if (collectVFX != null)
            Instantiate(collectVFX, transform.position, Quaternion.identity);
        
        Destroy(gameObject);
    }
    
    private PowerUpType GetRandomPowerUp()
    {
        PowerUpType[] types = (PowerUpType[])System.Enum.GetValues(typeof(PowerUpType));
        return types[Random.Range(0, types.Length)];
    }
}
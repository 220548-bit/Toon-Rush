using UnityEngine;

public class Obstacle : MonoBehaviour
{
    [SerializeField] private float knockbackForce = 5f;
    [SerializeField] private float damageCooldown = 0.5f;
    [SerializeField] private ParticleSystem hitVFX;
    
    private float lastHitTime;
    
    private void OnTriggerEnter(Collider collision)
    {
        if (Time.time - lastHitTime < damageCooldown) return;
        
        PlayerController player = collision.GetComponent<PlayerController>();
        if (player != null && !player.GetStats().isInvisible)
        {
            player.OnHitObstacle(knockbackForce);
            lastHitTime = Time.time;
            
            if (hitVFX != null)
                Instantiate(hitVFX, transform.position, Quaternion.identity);
        }
    }
}
using UnityEngine;
using System.Collections.Generic;

public class PowerUpManager : MonoBehaviour
{
    private static PowerUpManager instance;
    
    [SerializeField] private Dictionary<PowerUpType, PowerUpData> powerUpDatabase = new();
    
    private void Awake()
    {
        if (instance == null)
            instance = this;
        else
            Destroy(gameObject);
        
        InitializePowerUps();
    }
    
    private void InitializePowerUps()
    {
        powerUpDatabase[PowerUpType.SpeedBoost5x] = new PowerUpData
        {
            type = PowerUpType.SpeedBoost5x,
            displayName = "5x Speed",
            duration = 5f,
            value = 5f,
            color = Color.yellow
        };
        
        powerUpDatabase[PowerUpType.FreezeEnemies] = new PowerUpData
        {
            type = PowerUpType.FreezeEnemies,
            displayName = "Freeze",
            duration = 3f,
            value = 10f,
            color = Color.cyan
        };
        
        powerUpDatabase[PowerUpType.SlowOthers] = new PowerUpData
        {
            type = PowerUpType.SlowOthers,
            displayName = "Slow",
            duration = 4f,
            value = 0.6f,
            color = new Color(0.5f, 0.5f, 1f)
        };
        
        powerUpDatabase[PowerUpType.DoubleJump] = new PowerUpData
        {
            type = PowerUpType.DoubleJump,
            displayName = "Double Jump",
            duration = 6f,
            value = 1.5f,
            color = Color.green
        };
        
        powerUpDatabase[PowerUpType.Invisibility] = new PowerUpData
        {
            type = PowerUpType.Invisibility,
            displayName = "Invisibility",
            duration = 4f,
            value = 1f,
            color = new Color(0.5f, 0f, 0.5f)
        };
    }
    
    public PowerUpData GetPowerUpData(PowerUpType type)
    {
        return powerUpDatabase.ContainsKey(type) ? powerUpDatabase[type] : null;
    }
    
    public PowerUpType GetRandomPowerUp()
    {
        PowerUpType[] types = (PowerUpType[])System.Enum.GetValues(typeof(PowerUpType));
        return types[Random.Range(0, types.Length)];
    }
}
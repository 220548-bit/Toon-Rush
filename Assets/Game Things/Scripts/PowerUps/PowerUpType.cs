public enum PowerUpType
{
    SpeedBoost5x,
    FreezeEnemies,
    SlowOthers,
    DoubleJump,
    TemporaryFlight,
    Invisibility,
    GroundSlam,
    Bomb,
    Shield,
    Magnet
}

[System.Serializable]
public class PowerUpData
{
    public PowerUpType type;
    public string displayName;
    public float duration;
    public float value; // multiplier or radius
    public UnityEngine.Color color;
}
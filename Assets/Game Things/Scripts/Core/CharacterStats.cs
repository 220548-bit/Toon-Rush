using UnityEngine;

public class CharacterStats : MonoBehaviour
{
    [SerializeField] public string characterName;
    [SerializeField] public float baseSpeed = 8f;
    [SerializeField] public float jumpHeight = 4f;
    [SerializeField] public float agility = 1f;
    [SerializeField] public float powerCooldown = 10f;
    [SerializeField] public float hitRecoveryTime = 0.5f;
    
    [SerializeField] public CharacterType characterType;
    [SerializeField] public Color characterColor;
    
    // Runtime modifiers
    [HideInInspector] public float currentSpeed;
    [HideInInspector] public float currentJumpHeight;
    [HideInInspector] public bool isSpeedBoosted;
    [HideInInspector] public bool isSlowed;
    [HideInInspector] public bool isFrozen;
    [HideInInspector] public bool isInvisible;
    [HideInInspector] public bool isFlying;
    
    public CharacterStats()
    {
        ResetStats();
    }
    
    public void ResetStats()
    {
        currentSpeed = baseSpeed;
        currentJumpHeight = jumpHeight;
        isSpeedBoosted = false;
        isSlowed = false;
        isFrozen = false;
        isInvisible = false;
        isFlying = false;
    }
}

public enum CharacterType
{
    Frostina,
    Bounceo,
    Shadowbit,
    Grumpa,
    Whirly,
    Blastie,
    CristianoRonaldo,
    Sonic
}

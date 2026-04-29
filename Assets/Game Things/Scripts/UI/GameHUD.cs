
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameHUD : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI positionText;
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private TextMeshProUGUI lapText;
    [SerializeField] private Image minimap;
    [SerializeField] private Button powerUpIcon;
    [SerializeField] private Button jumpButton;
    [SerializeField] private Button powerButton;
    [SerializeField] private Slider cooldownSlider;
    
    private PlayerController playerController;
    private RaceManager raceManager;
    
    private void Start()
    {
        playerController = FindObjectOfType<PlayerController>();
        raceManager = FindObjectOfType<RaceManager>();
    }
    
    private void Update()
    {
        UpdatePositionDisplay();
        UpdateTimerDisplay();
        UpdatePowerUpCooldown();
        UpdateButtonStates();
    }
    
    private void UpdatePositionDisplay()
    {
        // Position based on distance to finish line
        positionText.text = "Pos: 2/4";
    }
    
    private void UpdateTimerDisplay()
    {
        float raceTime = raceManager.GetRaceTime();
        int minutes = (int)(raceTime / 60);
        int seconds = (int)(raceTime % 60);
        timerText.text = $"{minutes:00}:{seconds:00}";
    }
    
    private void UpdatePowerUpCooldown()
    {
        float cooldownRemaining = playerController.GetPowerCooldownRemaining();
        float cooldownMax = playerController.GetStats().powerCooldown;
        cooldownSlider.value = 1f - (cooldownRemaining / cooldownMax);
        
        powerButton.interactable = cooldownRemaining <= 0;
    }
    
    private void UpdateButtonStates()
    {
        CharacterStats stats = playerController.GetStats();
        jumpButton.interactable = !stats.isFrozen && playerController.IsGrounded();
        powerButton.interactable = playerController.GetPowerCooldownRemaining() <= 0;
    }
}
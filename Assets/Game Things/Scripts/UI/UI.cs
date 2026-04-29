using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class GameOverUI : MonoBehaviour
{
    public static GameOverUI Instance;

    [Header("UI Elements")]
    public GameObject gameOverPanel;      // The panel that contains all Game Over UI
    public TextMeshProUGUI resultText;    // Text to show WIN/LOSE
    public Button mainMenuButton;         // Button to go back to main menu

    private void Awake()
    {
        Instance = this;

        gameOverPanel.SetActive(false);
        mainMenuButton.onClick.AddListener(ReturnToMainMenu);
    }
    private void Start()
    {
        // Make sure Game Over panel is hidden at start
        gameOverPanel.SetActive(false);

        // Add button listener
        mainMenuButton.onClick.AddListener(ReturnToMainMenu);
    }

    /// <summary>
    /// Call this to show the Game Over screen
    /// </summary>
    /// <param name="won">True = Win, False = Lose</param>
    public void ShowGameOver(string won)
    {
        gameOverPanel.SetActive(true);

        // Set the result text
        resultText.text = won;
    }

    /// <summary>
    /// Returns to main menu scene
    /// </summary>
    private void ReturnToMainMenu()
    {
        // Load your main menu scene by name
        SceneManager.LoadScene("MainMenu");
    }
}

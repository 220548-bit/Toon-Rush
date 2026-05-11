using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Loads scenes when <see cref="GameManager"/> state changes. Lives on the same persistent object as <see cref="GameManager"/>.
/// Skips loads when the target scene is not in Build Settings or is already active (avoids reload on Race Again in one scene).
/// </summary>
[DisallowMultipleComponent]
public class GameFlowCoordinator : MonoBehaviour
{
    private GameManager _owner;

    public void Bind(GameManager owner)
    {
        if (_owner != null)
        {
            return;
        }

        _owner = owner;
        _owner.StateChanged += HandleStateChanged;
    }

    private void OnDestroy()
    {
        if (_owner != null)
        {
            _owner.StateChanged -= HandleStateChanged;
            _owner = null;
        }
    }

    private void HandleStateChanged(GameManager.GameState previous, GameManager.GameState next)
    {
        GameSceneCatalog catalog = _owner != null ? _owner.SceneCatalog : null;
        if (catalog == null)
        {
            return;
        }

        string target = null;
        switch (next)
        {
            case GameManager.GameState.MainMenu:
                target = catalog.MainMenuSceneName;
                break;
            case GameManager.GameState.Lobby:
                target = catalog.LobbySceneName;
                break;
            case GameManager.GameState.Race:
                target = OfflineLocalMatchConfig.GetRaceSceneNameOrFallback(catalog.RaceSceneName);
                break;
            case GameManager.GameState.Boot:
                if (!string.IsNullOrWhiteSpace(catalog.BootstrapSceneName))
                {
                    target = catalog.BootstrapSceneName;
                }

                break;
        }

        if (string.IsNullOrWhiteSpace(target))
        {
            return;
        }

        if (!SceneLoader.IsSceneInBuild(target))
        {
            Debug.LogWarning($"[GameFlowCoordinator] Scene \"{target}\" for state {next} is not in Build Settings. Skipping load.");
            return;
        }

        if (SceneManager.GetActiveScene().name == target)
        {
            return;
        }

        SceneLoader.Load(target, LoadSceneMode.Single);
    }
}

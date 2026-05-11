using UnityEngine;

/// <summary>
/// Build-time scene names for menu → lobby → race flow. Assign on <see cref="GameManager"/>.
/// Leave unused entries empty until those scenes exist in Build Settings.
/// </summary>
[CreateAssetMenu(fileName = "GameSceneCatalog", menuName = "Toon Rush/Game Scene Catalog", order = 0)]
public class GameSceneCatalog : ScriptableObject
{
    [Tooltip("Optional first scene (index 0 in build). Often empty until you add a real bootstrap scene.")]
    public string BootstrapSceneName;

    public string MainMenuSceneName = "01_MainMenu";
    public string LobbySceneName = "02_Lobby";

    [Tooltip("Photon online lobby (after room join, before race load).")]
    public string OnlineLobbyScene = "02_OnlineLobby";

    [Tooltip("Optional: map list for lobby UIs and runtime lookups. May match GameManager Scene Catalog assignment.")]
    public MapRegistry MapRegistry;

    [Tooltip("Playable characters for online lobby names + Photon/offline spawn paths. If null, falls back to Resources/ToonRush/CharacterRegistry.")]
    public CharacterRegistry CharacterRegistry;

    [Tooltip("Scene containing RaceManager, track, player spawn (match Build Settings, e.g. 03_Race).")]
    public string RaceSceneName = "03_Race";
}

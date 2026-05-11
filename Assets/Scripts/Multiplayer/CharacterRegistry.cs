using UnityEngine;

[System.Serializable]
public sealed class CharacterEntry
{
    [Tooltip("Shown in the online lobby character selector.")]
    public string displayName = "Racer";

    [Tooltip(
        "Resources path without extension. Prefab root must have PlayerController. For online races, add PhotonView (+ observed sync) and register this prefab in Photon PUN (PhotonNetworkPrefab ).")]
    public string networkPrefabResourcePath = "ToonRush/NetworkPlayer";

    [Tooltip("Optional square/portrait for online lobby player row Image.")]
    public Sprite lobbyIcon;
}

/// <summary>
/// Ordered list of playable characters. Add rows to expose more fighters; lobby cycles by index (Photon custom property <see cref="OnlineLobbyController.PlayerPropCharIndex"/>).
/// </summary>
[CreateAssetMenu(fileName = "CharacterRegistry", menuName = "Toon Rush/Character Registry", order = 3)]
public sealed class CharacterRegistry : ScriptableObject
{
    public CharacterEntry[] characters;

    public const string DefaultResourcesLoadPath = "ToonRush/CharacterRegistry";

    public int CharacterCount => characters != null ? characters.Length : 0;

    public bool IsValid => CharacterCount > 0;

    public int NormalizeIndex(int index)
    {
        if (!IsValid)
        {
            return 0;
        }

        int n = CharacterCount;
        int r = index % n;
        if (r < 0)
        {
            r += n;
        }

        return r;
    }

    public string GetDisplayName(int index)
    {
        if (!IsValid)
        {
            return null;
        }

        int i = NormalizeIndex(index);
        string s = characters[i].displayName;
        return string.IsNullOrWhiteSpace(s) ? $"Character {i}" : s.Trim();
    }

    /// <summary>Resources path for <see cref="Photon.Pun.PhotonNetwork.Instantiate"/> and offline <see cref="Resources.Load"/>.</summary>
    public string GetNetworkPrefabResourcePath(int index)
    {
        if (!IsValid)
        {
            return null;
        }

        int i = NormalizeIndex(index);
        string p = characters[i].networkPrefabResourcePath;
        return string.IsNullOrWhiteSpace(p) ? null : p.Trim();
    }

    /// <summary>Null when entry has no <see cref="CharacterEntry.lobbyIcon"/>.</summary>
    public Sprite GetLobbyIcon(int index)
    {
        if (!IsValid)
        {
            return null;
        }

        int i = NormalizeIndex(index);
        return characters[i].lobbyIcon;
    }

    /// <summary>Optional direct reference, then <see cref="GameSceneCatalog.CharacterRegistry"/>, then Resources.</summary>
    public static CharacterRegistry Resolve(CharacterRegistry directRef, GameSceneCatalog catalog)
    {
        if (directRef != null)
        {
            return directRef;
        }

        if (catalog != null && catalog.CharacterRegistry != null)
        {
            return catalog.CharacterRegistry;
        }

        return Resources.Load<CharacterRegistry>(DefaultResourcesLoadPath);
    }
}

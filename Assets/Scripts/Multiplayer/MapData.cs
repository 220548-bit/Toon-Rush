using UnityEngine;

[CreateAssetMenu(fileName = "MapData", menuName = "Toon Rush/Map Data", order = 1)]
public class MapData : ScriptableObject
{
    public string mapName;

    [Tooltip("Must match a scene name in File → Build Settings.")]
    public string sceneName;

    public Sprite previewImage;
}

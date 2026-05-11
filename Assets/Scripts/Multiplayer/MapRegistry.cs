using UnityEngine;

[CreateAssetMenu(fileName = "MapRegistry", menuName = "Toon Rush/Map Registry", order = 2)]
public class MapRegistry : ScriptableObject
{
    public MapData[] maps;
}

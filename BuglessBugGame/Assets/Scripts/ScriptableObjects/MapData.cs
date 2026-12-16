using System.Collections.Generic;
using GamePlayCore;
using UnityEngine;


[CreateAssetMenu(fileName = "Map", menuName = "Data/Map Data")]
public class MapData : ScriptableObject
{
    public int insectsNeededForUnlock = 10;
    public bool isMapUnlocked = false;
    public Sprite mapImage;
    public Sprite mapTitleImage;
    public string mapName;
    [TextArea(3, 4)]public string mapDescription;
    public List<InsectData> insectsAvailable;
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace MamieCuisine.UI
{
    [Serializable]
    public class MapLevelNode
    {
        public int levelNumber;
        public string dishName;
        public string cityName;
        public Vector2 mapPosition; // position on the map canvas
    }

    [Serializable]
    public class MapZoneData
    {
        public string zoneName;
        public int zoneIndex; // 1-based
        public int startLevel;
        public int endLevel;
        public bool isLocked;
        public List<MapLevelNode> levelNodes = new List<MapLevelNode>();
    }
}

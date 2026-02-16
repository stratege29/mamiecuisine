using UnityEngine;

namespace MamieCuisine.Data
{
    /// <summary>
    /// ScriptableObject holding configuration for a single power-up.
    /// Created via Assets > Create > Mamie Cuisine > Data > Power-Up Data.
    /// </summary>
    [CreateAssetMenu(fileName = "PowerUp_New", menuName = "Mamie Cuisine/Data/Power-Up Data")]
    public class SO_PowerUpData : ScriptableObject
    {
        [Header("Identity")]
        public PowerUpType powerUpType;
        public string displayName;
        [TextArea(2, 4)]
        public string description;

        [Header("Economy")]
        public int costCauris;

        [Header("Gameplay")]
        [Tooltip("Market, Kitchen, or Both")]
        public string targetStage = "Kitchen";
        public int usesPerStage = 1;

        [Header("Visuals")]
        public Sprite icon;
    }
}

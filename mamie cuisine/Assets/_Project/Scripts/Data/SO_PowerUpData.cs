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

        [Header("Rarity & Stage")]
        public PowerUpRarity rarity;
        public PowerUpStage stage;

        [Header("Economy")]
        public int costCauris;

        [Header("Gameplay")]
        public int usesPerStage = 1;
        public bool requiresTargeting;
        public int targetCount;
        [Tooltip("Duration in seconds for timed effects (0 = instant)")]
        public float duration;

        [Header("Visuals")]
        public Sprite icon;
    }
}

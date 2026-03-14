using UnityEngine;

namespace MamieCuisine.Data
{
    [CreateAssetMenu(fileName = "NewBeverage", menuName = "MamieCuisine/Beverage Data")]
    public class SO_BeverageData : ScriptableObject
    {
        [Header("Identity")]
        public string beverageName;
        public bool isHot;
        public Color liquidColor;

        [Header("Container")]
        public SO_ContainerGridData container;

        [Header("Recipe")]
        public BeverageIngredient[] ingredients;

        [Header("Power-up")]
        public float powerUpSpawnWeight = 0.15f;

        [Header("Fillers")]
        [Tooltip("TileType int values for beverage fillers (130-133: BevPepin, BevPeauDeFruit, etc.)")]
        public int[] fillerTypes;
        public float fillerSpawnWeight = 0f;

        [Header("Faucet")]
        public float faucetBaseSpeed = 1f;
        public float faucetAcceleration = 0.02f;
        public float faucetMaxSpeed = 3f;

        [Header("Time")]
        public float maxDuration = 60f;

        [Header("Mamie Dialogues")]
        public string mamieIntroDialogue;
        public string mamieVictoryDialogue;
        public string mamieDefeatDialogue;

        [System.Serializable]
        public struct BeverageIngredient
        {
            [Tooltip("TileType int value (e.g. 102=BevSucre, 105=BevHibiscus)")]
            public int tileType;
            public int targetCount;
            public float spawnWeight;
        }
    }
}

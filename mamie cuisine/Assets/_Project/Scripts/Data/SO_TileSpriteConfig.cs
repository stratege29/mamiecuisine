using UnityEngine;
using UnityEngine.Serialization;
using System;
using System.Collections.Generic;

namespace MamieCuisine.Data
{
    /// <summary>
    /// ScriptableObject configuration for tile sprites.
    /// Maps tile types to their visual representations.
    /// </summary>
    [CreateAssetMenu(fileName = "TileSpriteConfig", menuName = "Mamie Cuisine/Data/Tile Sprite Config")]
    public class SO_TileSpriteConfig : ScriptableObject
    {
        [Header("Raw Ingredients (Marché)")]
        [SerializeField] private TileSpriteData tomateRaw;
        [SerializeField] private TileSpriteData oignonRaw;
        [SerializeField] private TileSpriteData ailRaw;
        [SerializeField] private TileSpriteData poissonRaw;
        [SerializeField] private TileSpriteData viandeRaw;
        [SerializeField] private TileSpriteData bananePlantainRaw;
        [SerializeField] private TileSpriteData attiekeRaw;

        [Header("Cooked Ingredients (Cuisine)")]
        [SerializeField] private TileSpriteData tomateCooked;
        [SerializeField] private TileSpriteData oignonCooked;
        [SerializeField] private TileSpriteData ailCooked;
        [SerializeField] private TileSpriteData poissonCooked;
        [SerializeField] private TileSpriteData viandeCooked;
        [SerializeField] private TileSpriteData bananePlantainCooked;

        [Header("Piment (promoted from filler to ingredient)")]
        [FormerlySerializedAs("piment")]
        [SerializeField] private TileSpriteData pimentRaw;
        [SerializeField] private TileSpriteData pimentCooked;

        [Header("New Ingredients - Raw")]
        [SerializeField] private TileSpriteData maniocRaw;
        [SerializeField] private TileSpriteData feuilleDahRaw;
        [SerializeField] private TileSpriteData djoumbleRaw;
        [SerializeField] private TileSpriteData akpiRaw;
        [SerializeField] private TileSpriteData escargotsRaw;
        [SerializeField] private TileSpriteData laitRaw;
        [SerializeField] private TileSpriteData feuillePatateRaw;
        [SerializeField] private TileSpriteData pommeDeTermeRaw;
        [SerializeField] private TileSpriteData feuilleKplalaRaw;
        [SerializeField] private TileSpriteData chouRaw;
        [SerializeField] private TileSpriteData carotteRaw;

        [Header("New Ingredients - Cooked")]
        [SerializeField] private TileSpriteData maniocCooked;
        [SerializeField] private TileSpriteData feuilleDahCooked;
        [SerializeField] private TileSpriteData djoumbleCooked;
        [SerializeField] private TileSpriteData akpiCooked;
        [SerializeField] private TileSpriteData escargotsCooked;
        [SerializeField] private TileSpriteData laitCooked;
        [SerializeField] private TileSpriteData feuillePatateCooked;
        [SerializeField] private TileSpriteData pommeDeTermeCooked;
        [SerializeField] private TileSpriteData feuilleKplalaCooked;
        [SerializeField] private TileSpriteData chouCooked;
        [SerializeField] private TileSpriteData carotteCooked;

        [Header("Fillers (Cuisine Only)")]
        [SerializeField] private TileSpriteData charbon;
        [SerializeField] private TileSpriteData maggi;
        [SerializeField] private TileSpriteData eau;
        [SerializeField] private TileSpriteData ustensile;

        [Header("Specials")]
        [SerializeField] private TileSpriteData elan;
        [SerializeField] private TileSpriteData tornade;
        [SerializeField] private TileSpriteData explosion;

        // Dictionary for fast lookup
        private Dictionary<string, TileSpriteData> _spriteLookup;

        private void OnEnable()
        {
            BuildLookupDictionary();
        }

        private void BuildLookupDictionary()
        {
            _spriteLookup = new Dictionary<string, TileSpriteData>
            {
                // Raw ingredients
                { "Tomate_Raw", tomateRaw },
                { "Oignon_Raw", oignonRaw },
                { "Ail_Raw", ailRaw },
                { "Poisson_Raw", poissonRaw },
                { "Viande_Raw", viandeRaw },
                { "BananePlantain_Raw", bananePlantainRaw },
                { "Attieke_Raw", attiekeRaw },
                { "Piment_Raw", pimentRaw },
                { "Manioc_Raw", maniocRaw },
                { "FeuilleDah_Raw", feuilleDahRaw },
                { "Djoumble_Raw", djoumbleRaw },
                { "Akpi_Raw", akpiRaw },
                { "Escargots_Raw", escargotsRaw },
                { "Lait_Raw", laitRaw },
                { "FeuillePatate_Raw", feuillePatateRaw },
                { "PommeDeTerre_Raw", pommeDeTermeRaw },
                { "FeuilleKplala_Raw", feuilleKplalaRaw },
                { "Chou_Raw", chouRaw },
                { "Carotte_Raw", carotteRaw },

                // Cooked ingredients
                { "Tomate_Cooked", tomateCooked },
                { "Oignon_Cooked", oignonCooked },
                { "Ail_Cooked", ailCooked },
                { "Poisson_Cooked", poissonCooked },
                { "Viande_Cooked", viandeCooked },
                { "BananePlantain_Cooked", bananePlantainCooked },
                { "Piment_Cooked", pimentCooked },
                { "Manioc_Cooked", maniocCooked },
                { "FeuilleDah_Cooked", feuilleDahCooked },
                { "Djoumble_Cooked", djoumbleCooked },
                { "Akpi_Cooked", akpiCooked },
                { "Escargots_Cooked", escargotsCooked },
                { "Lait_Cooked", laitCooked },
                { "FeuillePatate_Cooked", feuillePatateCooked },
                { "PommeDeTerre_Cooked", pommeDeTermeCooked },
                { "FeuilleKplala_Cooked", feuilleKplalaCooked },
                { "Chou_Cooked", chouCooked },
                { "Carotte_Cooked", carotteCooked },

                // Fillers
                { "Charbon", charbon },
                { "Maggi", maggi },
                { "Eau", eau },
                { "Ustensile", ustensile },

                // Specials
                { "Elan", elan },
                { "Tornade", tornade },
                { "Explosion", explosion }
            };
        }

        /// <summary>
        /// Get sprite data for a specific tile name.
        /// </summary>
        public TileSpriteData GetSpriteData(string tileName)
        {
            if (_spriteLookup == null)
                BuildLookupDictionary();

            if (_spriteLookup.TryGetValue(tileName, out TileSpriteData data))
                return data;

            Debug.LogWarning($"Sprite data not found for tile: {tileName}");
            return null;
        }

        /// <summary>
        /// Get sprite for a specific tile name.
        /// </summary>
        public Sprite GetSprite(string tileName)
        {
            TileSpriteData data = GetSpriteData(tileName);
            return data?.sprite;
        }
    }

    /// <summary>
    /// Data container for a single tile sprite configuration.
    /// </summary>
    [Serializable]
    public class TileSpriteData
    {
        [Tooltip("The visual sprite for this tile")]
        public Sprite sprite;

        [Tooltip("Display name for UI")]
        public string displayName;

        [Tooltip("Fallback color if sprite is missing")]
        public Color fallbackColor = Color.white;

        [Tooltip("Pixels per unit for this sprite (should be 32)")]
        public float pixelsPerUnit = 32f;
    }
}

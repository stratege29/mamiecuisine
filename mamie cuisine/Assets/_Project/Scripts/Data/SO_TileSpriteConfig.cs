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
        [Header("Ingredients - Original 7")]
        [SerializeField] private TileSpriteData tomateRaw;
        [SerializeField] private TileSpriteData oignonRaw;
        [SerializeField] private TileSpriteData ailRaw;
        [SerializeField] private TileSpriteData poissonRaw;
        [SerializeField] private TileSpriteData viandeRaw;
        [SerializeField] private TileSpriteData bananePlantainRaw;
        [SerializeField] private TileSpriteData attiekeRaw;

        [Header("Ingredients - Sprint 13 batch 1")]
        [SerializeField] private TileSpriteData pouletRaw;
        [SerializeField] private TileSpriteData aubergineRaw;

        [Header("Piment (promoted from filler to ingredient)")]
        [FormerlySerializedAs("piment")]
        [SerializeField] private TileSpriteData pimentRaw;

        [Header("Ingredients - Sprint 13 batch 2")]
        [SerializeField] private TileSpriteData ignameRaw;
        [SerializeField] private TileSpriteData rizRaw;
        [SerializeField] private TileSpriteData grainePalmeRaw;
        [SerializeField] private TileSpriteData gomboRaw;
        [SerializeField] private TileSpriteData epicesRaw;

        [Header("Ingredients - Sprint 13 batch 3")]
        [SerializeField] private TileSpriteData huileRaw;
        [SerializeField] private TileSpriteData thonRaw;
        [SerializeField] private TileSpriteData placaliRaw;
        [SerializeField] private TileSpriteData farineMaisRaw;
        [SerializeField] private TileSpriteData sucreRaw;
        [SerializeField] private TileSpriteData farineMilRaw;
        [SerializeField] private TileSpriteData poissonFumeRaw;

        [Header("Ingredients - Sprint 13 batch 4")]
        [SerializeField] private TileSpriteData crabeRaw;
        [SerializeField] private TileSpriteData arachideRaw;
        [SerializeField] private TileSpriteData sauceRaw;

        [Header("Ingredients - New batch")]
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

        [Header("Legendary")]
        [SerializeField] private TileSpriteData adjovanRaw;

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
                // Ingredients - Original 7
                { "Tomate", tomateRaw },
                { "Oignon", oignonRaw },
                { "Ail", ailRaw },
                { "Poisson", poissonRaw },
                { "Viande", viandeRaw },
                { "BananePlantain", bananePlantainRaw },
                { "Attieke", attiekeRaw },
                // Sprint 13 batch 1
                { "Poulet", pouletRaw },
                { "Aubergine", aubergineRaw },
                { "Piment", pimentRaw },
                // Sprint 13 batch 2
                { "Igname", ignameRaw },
                { "Riz", rizRaw },
                { "GrainePalme", grainePalmeRaw },
                { "Gombo", gomboRaw },
                { "Epices", epicesRaw },
                // Sprint 13 batch 3
                { "Huile", huileRaw },
                { "Thon", thonRaw },
                { "Placali", placaliRaw },
                { "FarineMais", farineMaisRaw },
                { "Sucre", sucreRaw },
                { "FarineMil", farineMilRaw },
                { "PoissonFume", poissonFumeRaw },
                // Sprint 13 batch 4
                { "Crabe", crabeRaw },
                { "Arachide", arachideRaw },
                { "Sauce", sauceRaw },
                // New batch
                { "Manioc", maniocRaw },
                { "FeuilleDah", feuilleDahRaw },
                { "Djoumble", djoumbleRaw },
                { "Akpi", akpiRaw },
                { "Escargots", escargotsRaw },
                { "Lait", laitRaw },
                { "FeuillePatate", feuillePatateRaw },
                { "PommeDeTerre", pommeDeTermeRaw },
                { "FeuilleKplala", feuilleKplalaRaw },
                { "Chou", chouRaw },
                { "Carotte", carotteRaw },
                // Legendary
                { "Adjovan", adjovanRaw },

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

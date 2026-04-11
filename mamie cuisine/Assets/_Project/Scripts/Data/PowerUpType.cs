using UnityEngine;

namespace MamieCuisine.Data
{
    /// <summary>
    /// All power-up types. Values are stable IDs for serialization.
    /// IDs start at 101 to avoid collision with old serialized data.
    /// </summary>
    public enum PowerUpType
    {
        None = 0,
        EventailDeMamie = 101,      // Kitchen: fire gauge locked at max for 5s
        OeilDeMamie = 102,          // Both: highlight 3 best moves for 5 turns
        CharbonArdent = 103,        // Kitchen: destroy all Charbon fillers + 15% fire boost
        LoucheDeMamie = 104,        // Both: shuffle tiles + guarantee 3 matches
        PilonDestructeur = 105,     // Market: destroy 3x3 zone (targeting)
        PimentAtomique = 106,       // Both: Market=cross destroy, Kitchen=5 fillers->ingredients
        CoupDePouceDeMamie = 107,   // Market: spawn 2 random special tiles
        MaggiSecret = 108,          // Kitchen: all Maggi fillers -> recipe ingredients
        CanariDeGrandMere = 109,    // Kitchen: next 3 matches count double
        MamieAdjoua = 110           // Both: AI auto-play for 10s
    }

    /// <summary>
    /// Power-up rarity tiers. Determines drop rates, UI color borders, and pricing.
    /// </summary>
    public enum PowerUpRarity
    {
        Common = 0,
        Uncommon = 1,
        Rare = 2,
        Epic = 3,
        Legendary = 4
    }

    /// <summary>
    /// Which game stage(s) a power-up can be used in.
    /// </summary>
    public enum PowerUpStage
    {
        Market,
        Kitchen,
        Both
    }

    /// <summary>
    /// Helpers for PowerUpType metadata (cost, name, stage, rarity, icons).
    /// </summary>
    public static class PowerUpTypeHelper
    {
        public static int GetCost(PowerUpType type)
        {
            return type switch
            {
                PowerUpType.EventailDeMamie => Utils.GameConstants.COST_EVENTAIL_DE_MAMIE,
                PowerUpType.OeilDeMamie => Utils.GameConstants.COST_OEIL_DE_MAMIE,
                PowerUpType.CharbonArdent => Utils.GameConstants.COST_CHARBON_ARDENT,
                PowerUpType.LoucheDeMamie => Utils.GameConstants.COST_LOUCHE_DE_MAMIE,
                PowerUpType.PilonDestructeur => Utils.GameConstants.COST_PILON_DESTRUCTEUR,
                PowerUpType.PimentAtomique => Utils.GameConstants.COST_PIMENT_ATOMIQUE,
                PowerUpType.CoupDePouceDeMamie => Utils.GameConstants.COST_COUP_DE_POUCE_DE_MAMIE,
                PowerUpType.MaggiSecret => Utils.GameConstants.COST_MAGGI_SECRET,
                PowerUpType.CanariDeGrandMere => Utils.GameConstants.COST_CANARI_DE_GRAND_MERE,
                PowerUpType.MamieAdjoua => Utils.GameConstants.COST_MAMIE_ADJOUA,
                _ => 0
            };
        }

        public static string GetDisplayName(PowerUpType type)
        {
            return type switch
            {
                PowerUpType.EventailDeMamie => "Eventail de Mamie",
                PowerUpType.OeilDeMamie => "Oeil de Mamie",
                PowerUpType.CharbonArdent => "Charbon Ardent",
                PowerUpType.LoucheDeMamie => "Louche de Mamie",
                PowerUpType.PilonDestructeur => "Pilon Destructeur",
                PowerUpType.PimentAtomique => "Piment Atomique",
                PowerUpType.CoupDePouceDeMamie => "Coup de Pouce de Mamie",
                PowerUpType.MaggiSecret => "Maggi Secret",
                PowerUpType.CanariDeGrandMere => "Canari de Grand-Mere",
                PowerUpType.MamieAdjoua => "Mamie Adjoua en Personne",
                _ => "Aucun"
            };
        }

        public static string GetDescription(PowerUpType type)
        {
            return type switch
            {
                PowerUpType.EventailDeMamie => "Maintient la jauge de feu au max pendant 5s",
                PowerUpType.OeilDeMamie => "Surligne les 3 meilleurs coups pendant 5 tours",
                PowerUpType.CharbonArdent => "Detruit tous les Charbon + 15% boost feu",
                PowerUpType.LoucheDeMamie => "Melange le plateau, garantit 3 matchs",
                PowerUpType.PilonDestructeur => "Detruit une zone 3x3",
                PowerUpType.PimentAtomique => "Marche: croix / Cuisine: transforme 5 fillers",
                PowerUpType.CoupDePouceDeMamie => "Genere 2 tuiles speciales",
                PowerUpType.MaggiSecret => "Transforme tous les Maggi en ingredients",
                PowerUpType.CanariDeGrandMere => "Les 3 prochains matchs comptent double",
                PowerUpType.MamieAdjoua => "Mamie joue a ta place pendant 10s!",
                _ => ""
            };
        }

        public static PowerUpStage GetTargetStage(PowerUpType type)
        {
            return type switch
            {
                PowerUpType.EventailDeMamie => PowerUpStage.Kitchen,
                PowerUpType.OeilDeMamie => PowerUpStage.Both,
                PowerUpType.CharbonArdent => PowerUpStage.Kitchen,
                PowerUpType.LoucheDeMamie => PowerUpStage.Both,
                PowerUpType.PilonDestructeur => PowerUpStage.Market,
                PowerUpType.PimentAtomique => PowerUpStage.Both,
                PowerUpType.CoupDePouceDeMamie => PowerUpStage.Market,
                PowerUpType.MaggiSecret => PowerUpStage.Kitchen,
                PowerUpType.CanariDeGrandMere => PowerUpStage.Kitchen,
                PowerUpType.MamieAdjoua => PowerUpStage.Both,
                _ => PowerUpStage.Both
            };
        }

        public static PowerUpRarity GetRarity(PowerUpType type)
        {
            return type switch
            {
                PowerUpType.EventailDeMamie => PowerUpRarity.Common,
                PowerUpType.OeilDeMamie => PowerUpRarity.Common,
                PowerUpType.CharbonArdent => PowerUpRarity.Uncommon,
                PowerUpType.LoucheDeMamie => PowerUpRarity.Uncommon,
                PowerUpType.PilonDestructeur => PowerUpRarity.Rare,
                PowerUpType.PimentAtomique => PowerUpRarity.Rare,
                PowerUpType.CoupDePouceDeMamie => PowerUpRarity.Rare,
                PowerUpType.MaggiSecret => PowerUpRarity.Epic,
                PowerUpType.CanariDeGrandMere => PowerUpRarity.Epic,
                PowerUpType.MamieAdjoua => PowerUpRarity.Legendary,
                _ => PowerUpRarity.Common
            };
        }

        /// <summary>Returns a UI color for the rarity border.</summary>
        public static Color GetRarityColor(PowerUpRarity rarity)
        {
            return rarity switch
            {
                PowerUpRarity.Common => new Color(0.7f, 0.7f, 0.7f),       // gray
                PowerUpRarity.Uncommon => new Color(0.2f, 0.8f, 0.2f),     // green
                PowerUpRarity.Rare => new Color(0.3f, 0.5f, 1f),           // blue
                PowerUpRarity.Epic => new Color(0.7f, 0.2f, 0.9f),         // purple
                PowerUpRarity.Legendary => new Color(1f, 0.84f, 0f),       // gold
                _ => Color.white
            };
        }

        /// <summary>
        /// Returns whether the power-up is compatible with a given stage.
        /// </summary>
        public static bool IsCompatibleWithStage(PowerUpType type, string stageType)
        {
            var stage = GetTargetStage(type);
            if (stage == PowerUpStage.Both) return true;
            if (stage == PowerUpStage.Market && stageType == "Market") return true;
            if (stage == PowerUpStage.Kitchen && stageType == "Kitchen") return true;
            return false;
        }

        public static Sprite GetIcon(PowerUpType type)
        {
            if (type == PowerUpType.None) return null;
            string path = $"PowerUpIcons/{type}";
            var sprite = Resources.Load<Sprite>(path);
            if (sprite == null)
            {
                // Fallback: try loading as Texture2D and creating sprite manually
                var tex = Resources.Load<Texture2D>(path);
                if (tex != null)
                {
                    sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                        new Vector2(0.5f, 0.5f), 100f);
                    Debug.Log($"[PowerUpTypeHelper] Loaded {type} icon as Texture2D fallback ({tex.width}x{tex.height})");
                }
                else
                {
                    Debug.LogWarning($"[PowerUpTypeHelper] Icon not found at Resources/{path} — using placeholder");
                }
            }
            return sprite != null ? sprite : CreatePlaceholder(GetPlaceholderColor(type));
        }

        public static int GetMidGameCost(PowerUpType type)
        {
            int baseCost = GetCost(type);
            return Mathf.CeilToInt(baseCost * Utils.GameConstants.MIDGAME_POWERUP_PRICE_MULTIPLIER);
        }

        /// <summary>
        /// Returns active power-ups available for mid-game purchase in a given stage.
        /// Excludes Mamie Adjoua (too powerful for mid-game).
        /// </summary>
        public static PowerUpType[] GetMidGamePowerUps(string stageType)
        {
            var result = new System.Collections.Generic.List<PowerUpType>();
            foreach (PowerUpType type in System.Enum.GetValues(typeof(PowerUpType)))
            {
                if (type == PowerUpType.None) continue;
                // Mamie Adjoua is legendary, not available mid-game
                if (type == PowerUpType.MamieAdjoua) continue;

                if (IsCompatibleWithStage(type, stageType))
                    result.Add(type);
            }
            return result.ToArray();
        }

        /// <summary>Returns a distinct background color for each power-up slot.</summary>
        public static Color GetSlotBackgroundColor(PowerUpType type)
        {
            return type switch
            {
                PowerUpType.EventailDeMamie => new Color(0.18f, 0.35f, 0.45f, 0.9f),     // deep teal
                PowerUpType.OeilDeMamie => new Color(0.40f, 0.28f, 0.55f, 0.9f),          // mystic purple
                PowerUpType.CharbonArdent => new Color(0.50f, 0.18f, 0.05f, 0.9f),        // ember brown
                PowerUpType.LoucheDeMamie => new Color(0.25f, 0.35f, 0.15f, 0.9f),        // forest green
                PowerUpType.PilonDestructeur => new Color(0.15f, 0.25f, 0.50f, 0.9f),     // impact blue
                PowerUpType.PimentAtomique => new Color(0.55f, 0.10f, 0.10f, 0.9f),       // hot red
                PowerUpType.CoupDePouceDeMamie => new Color(0.45f, 0.20f, 0.40f, 0.9f),   // warm pink
                PowerUpType.MaggiSecret => new Color(0.50f, 0.40f, 0.10f, 0.9f),          // golden brown
                PowerUpType.CanariDeGrandMere => new Color(0.40f, 0.22f, 0.10f, 0.9f),    // terracotta
                PowerUpType.MamieAdjoua => new Color(0.45f, 0.35f, 0.05f, 0.9f),          // legendary gold
                _ => new Color(0.2f, 0.15f, 0.1f, 0.7f)
            };
        }

        private static Color GetPlaceholderColor(PowerUpType type)
        {
            return type switch
            {
                PowerUpType.EventailDeMamie => new Color(0.5f, 0.8f, 0.9f),    // cyan (fan/wind)
                PowerUpType.OeilDeMamie => new Color(1f, 0.85f, 0f),           // yellow (eye)
                PowerUpType.CharbonArdent => new Color(1f, 0.4f, 0.1f),        // orange (fire)
                PowerUpType.LoucheDeMamie => new Color(0.6f, 0.3f, 0.1f),      // brown (wood)
                PowerUpType.PilonDestructeur => new Color(0.5f, 0.5f, 0.5f),    // gray (stone)
                PowerUpType.PimentAtomique => new Color(0.9f, 0.1f, 0.1f),     // red (pepper)
                PowerUpType.CoupDePouceDeMamie => new Color(0.9f, 0.5f, 0.8f), // pink (help)
                PowerUpType.MaggiSecret => new Color(1f, 0.9f, 0f),            // maggi yellow
                PowerUpType.CanariDeGrandMere => new Color(0.7f, 0.4f, 0.2f),  // terracotta
                PowerUpType.MamieAdjoua => new Color(1f, 0.84f, 0f),           // gold (legendary)
                _ => Color.gray
            };
        }

        private static Sprite CreatePlaceholder(Color color)
        {
            var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            var pixels = new Color[32 * 32];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = color;
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 100);
        }
    }
}

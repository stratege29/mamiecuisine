using System.Collections.Generic;
using UnityEngine;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// All possible tile types: Ingredients (1-9, 12, 15-18, 24-29, 31-39, 41-45),
    /// Fillers (10-11, 13-14), Specials (20-22), Obstacles (30, 50), Legendary (40).
    /// Piment (12) promoted from filler to ingredient for dish recipes.
    /// </summary>
    public enum TileType
    {
        None = 0,

        // === Ingredients (original 7) ===
        Tomate = 1,
        Oignon = 2,
        Ail = 3,
        Poisson = 4,
        Viande = 5,
        BananePlantain = 6,
        Attieke = 7,

        // === Ingredients (Sprint 13 - batch 1, values 8-9) ===
        Poulet = 8,
        Aubergine = 9,

        // === Fillers (kitchen only, 10-11, 13-14) ===
        Charbon = 10,
        Maggi = 11,
        // Piment was here (12) — promoted to ingredient below
        Eau = 13,
        Ustensile = 14,

        // === Ingredient (promoted from filler) ===
        Piment = 12,

        // === Ingredients (Sprint 13 - batch 2, values 15-18) ===
        Igname = 15,
        Riz = 16,
        GrainePalme = 17,
        Gombo = 18,
        Epices = 19, // unused by current dishes, kept for backwards compatibility

        // === Special tiles (20-22) ===
        Elan = 20,
        Tornade = 21,
        Explosion = 22,

        // === Ingredients (Sprint 13 - batch 3, values 23-29) ===
        Huile = 23, // unused by current dishes, kept for backwards compatibility
        Thon = 24,
        Placali = 25,
        FarineMais = 26,
        Sucre = 27,
        FarineMil = 28,
        PoissonFume = 29,

        // === Obstacle (Mamie challenge "Sans Maggi") ===
        Obstacle = 30,

        // === Ingredients (Sprint 13 - batch 4, values 31-33) ===
        Crabe = 31,
        Arachide = 32,
        Sauce = 33, // unused by current dishes, kept for backwards compatibility

        // === Ingredients (new batch, values 34-39) ===
        Manioc = 34,
        FeuilleDah = 35,
        Djoumble = 36,
        Akpi = 37,
        Escargots = 38,
        Lait = 39,

        // === Legendary ingredient (Adjovan joker) ===
        Adjovan = 40,

        // === Ingredients (new batch, values 41-45) ===
        FeuillePatate = 41,
        PommeDeTerre = 42,
        FeuilleKplala = 43,
        Chou = 44,
        Carotte = 45,

        // === Caisse (Market obstacle - Sprint 19) ===
        Caisse = 50,

        // === Beverage power-ups (100-101) ===
        Glacon = 100,
        Souffle = 101,

        // === Beverage ingredients (102-119) ===
        BevSucre = 102,
        BevCitron = 103,
        BevMiel = 104,
        BevHibiscus = 105,
        BevGingembre = 106,
        BevMangue = 107,
        BevTamarin = 108,
        BevMenthe = 109,
        BevCorossol = 110,
        BevBaobab = 111,
        BevAnanas = 112,
        BevLait = 113,
        BevCouscousMil = 114,
        BevFeuilleDThe = 115,
        BevCafe = 116,
        BevPiment = 117,
        BevGrainDeMil = 118,
        BevNoixDeCoco = 119,

        // === Beverage fillers (130-133) ===
        BevPepin = 130,
        BevPeauDeFruit = 131,
        BevGrumeau = 132,
        BevMousse = 133
    }

    /// <summary>
    /// Static helpers for TileType classification, conversion, and random selection.
    /// </summary>
    public static class TileTypeHelper
    {
        private static readonly Dictionary<TileType, string> _displayNames = new()
        {
            { TileType.None, "None" },
            // Original ingredients
            { TileType.Tomate, "Tomate" },
            { TileType.Oignon, "Oignon" },
            { TileType.Ail, "Ail" },
            { TileType.Poisson, "Poisson" },
            { TileType.Viande, "Viande" },
            { TileType.BananePlantain, "BananePlantain" },
            { TileType.Attieke, "Attieke" },
            // Sprint 13 ingredients
            { TileType.Poulet, "Poulet" },
            { TileType.Aubergine, "Aubergine" },
            { TileType.Piment, "Piment" },
            { TileType.Igname, "Igname" },
            { TileType.Riz, "Riz" },
            { TileType.GrainePalme, "GrainePalme" },
            { TileType.Gombo, "Gombo" },
            { TileType.Epices, "Epices" },
            { TileType.Huile, "Huile" },
            { TileType.Thon, "Thon" },
            { TileType.Placali, "Placali" },
            { TileType.FarineMais, "FarineMais" },
            { TileType.Sucre, "Sucre" },
            { TileType.FarineMil, "FarineMil" },
            { TileType.PoissonFume, "PoissonFume" },
            { TileType.Crabe, "Crabe" },
            { TileType.Arachide, "Arachide" },
            { TileType.Sauce, "Sauce" },
            // New ingredients
            { TileType.Manioc, "Manioc" },
            { TileType.FeuilleDah, "FeuilleDah" },
            { TileType.Djoumble, "Djoumble" },
            { TileType.Akpi, "Akpi" },
            { TileType.Escargots, "Escargots" },
            { TileType.Lait, "Lait" },
            { TileType.FeuillePatate, "FeuillePatate" },
            { TileType.PommeDeTerre, "PommeDeTerre" },
            { TileType.FeuilleKplala, "FeuilleKplala" },
            { TileType.Chou, "Chou" },
            { TileType.Carotte, "Carotte" },
            // Fillers
            { TileType.Charbon, "Charbon" },
            { TileType.Maggi, "Maggi" },
            { TileType.Eau, "Eau" },
            { TileType.Ustensile, "Ustensile" },
            // Specials
            { TileType.Elan, "Elan" },
            { TileType.Tornade, "Tornade" },
            { TileType.Explosion, "Explosion" },
            // Others
            { TileType.Obstacle, "Obstacle" },
            { TileType.Adjovan, "Adjovan" },
            { TileType.Caisse, "Caisse" },
            // Beverage power-ups
            { TileType.Glacon, "Glaçon" },
            { TileType.Souffle, "Bev.Souffle" },
            // Beverage ingredients
            { TileType.BevSucre, "Bev.Sucre" },
            { TileType.BevCitron, "Bev.Citron" },
            { TileType.BevMiel, "Bev.Miel" },
            { TileType.BevHibiscus, "Bev.Hibiscus" },
            { TileType.BevGingembre, "Bev.Gingembre" },
            { TileType.BevMangue, "Bev.Mangue" },
            { TileType.BevTamarin, "Bev.Tamarin" },
            { TileType.BevMenthe, "Bev.Menthe" },
            { TileType.BevCorossol, "Bev.Corossol" },
            { TileType.BevBaobab, "Bev.Baobab" },
            { TileType.BevAnanas, "Bev.Ananas" },
            { TileType.BevLait, "Bev.Lait" },
            { TileType.BevCouscousMil, "Bev.CouscousMil" },
            { TileType.BevFeuilleDThe, "Bev.FeuilleDThe" },
            { TileType.BevCafe, "Bev.Café" },
            { TileType.BevPiment, "Bev.Piment" },
            { TileType.BevGrainDeMil, "Bev.GrainDeMil" },
            { TileType.BevNoixDeCoco, "Bev.NoixDeCoco" },
            // Beverage fillers
            { TileType.BevPepin, "Bev.Pépin" },
            { TileType.BevPeauDeFruit, "Bev.PeauDeFruit" },
            { TileType.BevGrumeau, "Bev.Grumeau" },
            { TileType.BevMousse, "Bev.Mousse" }
        };

        private static readonly Dictionary<string, TileType> _nameToType = new()
        {
            { "Tomate", TileType.Tomate },
            { "Oignon", TileType.Oignon },
            { "Ail", TileType.Ail },
            { "Poisson", TileType.Poisson },
            { "Viande", TileType.Viande },
            { "BananePlantain", TileType.BananePlantain },
            { "Attieke", TileType.Attieke },
            // Sprint 13
            { "Poulet", TileType.Poulet },
            { "Aubergine", TileType.Aubergine },
            { "Piment", TileType.Piment },
            { "Igname", TileType.Igname },
            { "Riz", TileType.Riz },
            { "GrainePalme", TileType.GrainePalme },
            { "Gombo", TileType.Gombo },
            { "Epices", TileType.Epices },
            { "Huile", TileType.Huile },
            { "Thon", TileType.Thon },
            { "Placali", TileType.Placali },
            { "FarineMais", TileType.FarineMais },
            { "Sucre", TileType.Sucre },
            { "FarineMil", TileType.FarineMil },
            { "PoissonFume", TileType.PoissonFume },
            { "Crabe", TileType.Crabe },
            { "Arachide", TileType.Arachide },
            { "Sauce", TileType.Sauce },
            // New ingredients
            { "Manioc", TileType.Manioc },
            { "FeuilleDah", TileType.FeuilleDah },
            { "Djoumble", TileType.Djoumble },
            { "Akpi", TileType.Akpi },
            { "Escargots", TileType.Escargots },
            { "Lait", TileType.Lait },
            { "FeuillePatate", TileType.FeuillePatate },
            { "PommeDeTerre", TileType.PommeDeTerre },
            { "FeuilleKplala", TileType.FeuilleKplala },
            { "Chou", TileType.Chou },
            { "Carotte", TileType.Carotte },
            // Non-ingredients
            { "Charbon", TileType.Charbon },
            { "Maggi", TileType.Maggi },
            { "Eau", TileType.Eau },
            { "Ustensile", TileType.Ustensile },
            { "Elan", TileType.Elan },
            { "Tornade", TileType.Tornade },
            { "Explosion", TileType.Explosion },
            { "Obstacle", TileType.Obstacle },
            { "Adjovan", TileType.Adjovan },
            { "Caisse", TileType.Caisse },
            // Beverage power-ups
            { "Glaçon", TileType.Glacon },
            { "Bev.Souffle", TileType.Souffle },
            // Beverage ingredients
            { "Bev.Sucre", TileType.BevSucre },
            { "Bev.Citron", TileType.BevCitron },
            { "Bev.Miel", TileType.BevMiel },
            { "Bev.Hibiscus", TileType.BevHibiscus },
            { "Bev.Gingembre", TileType.BevGingembre },
            { "Bev.Mangue", TileType.BevMangue },
            { "Bev.Tamarin", TileType.BevTamarin },
            { "Bev.Menthe", TileType.BevMenthe },
            { "Bev.Corossol", TileType.BevCorossol },
            { "Bev.Baobab", TileType.BevBaobab },
            { "Bev.Ananas", TileType.BevAnanas },
            { "Bev.Lait", TileType.BevLait },
            { "Bev.CouscousMil", TileType.BevCouscousMil },
            { "Bev.FeuilleDThe", TileType.BevFeuilleDThe },
            { "Bev.Café", TileType.BevCafe },
            { "Bev.Piment", TileType.BevPiment },
            { "Bev.GrainDeMil", TileType.BevGrainDeMil },
            { "Bev.NoixDeCoco", TileType.BevNoixDeCoco },
            // Beverage fillers
            { "Bev.Pépin", TileType.BevPepin },
            { "Bev.PeauDeFruit", TileType.BevPeauDeFruit },
            { "Bev.Grumeau", TileType.BevGrumeau },
            { "Bev.Mousse", TileType.BevMousse }
        };

        /// <summary>All valid ingredient TileTypes used for grid population and recipe matching.</summary>
        private static readonly TileType[] _ingredientTypes =
        {
            // Original 7 (minus Ail, now unused)
            TileType.Tomate, TileType.Oignon, TileType.Poisson,
            TileType.Viande, TileType.BananePlantain, TileType.Attieke,
            // Sprint 13 (minus Epices, Huile, Sauce — now unused)
            TileType.Poulet, TileType.Aubergine, TileType.Piment,
            TileType.Igname, TileType.Riz, TileType.GrainePalme, TileType.Gombo,
            TileType.Thon, TileType.Placali,
            TileType.FarineMais, TileType.Sucre, TileType.FarineMil, TileType.PoissonFume,
            TileType.Crabe, TileType.Arachide,
            // New ingredients
            TileType.Manioc, TileType.FeuilleDah, TileType.Djoumble,
            TileType.Akpi, TileType.Escargots, TileType.Lait,
            TileType.FeuillePatate, TileType.PommeDeTerre, TileType.FeuilleKplala,
            TileType.Chou, TileType.Carotte
        };

        /// <summary>Set of all ingredient values for O(1) classification lookup.</summary>
        private static readonly HashSet<int> _ingredientValueSet;

        static TileTypeHelper()
        {
            _ingredientValueSet = new HashSet<int>();
            foreach (var t in _ingredientTypes)
            {
                _ingredientValueSet.Add((int)t);
            }
        }

        public static string ToDisplayName(TileType type)
        {
            return _displayNames.TryGetValue(type, out string name) ? name : "Unknown";
        }

        public static bool IsIngredient(TileType type)
        {
            return _ingredientValueSet.Contains((int)type);
        }

        public static bool IsFiller(TileType type)
        {
            return type == TileType.Charbon
                || type == TileType.Maggi
                || type == TileType.Eau
                || type == TileType.Ustensile;
        }

        public static bool IsSpecial(TileType type)
        {
            int v = (int)type;
            return v >= 20 && v <= 22;
        }

        /// <summary>Returns true if the tile is an obstacle (cannot be swiped or matched).</summary>
        public static bool IsObstacle(TileType type)
        {
            return type == TileType.Obstacle;
        }

        /// <summary>Returns true if the tile is a caisse (market obstacle, destructible by adjacent matches).</summary>
        public static bool IsCaisse(TileType type)
        {
            return type == TileType.Caisse;
        }

        /// <summary>Returns true if the tile blocks movement (obstacle or caisse).</summary>
        public static bool IsBlocker(TileType type)
        {
            return type == TileType.Obstacle || type == TileType.Caisse;
        }

        /// <summary>Returns true if the tile is a legendary ingredient (Adjovan joker).</summary>
        public static bool IsLegendary(TileType type)
        {
            return type == TileType.Adjovan;
        }

        /// <summary>Returns true if the tile is a beverage-specific tile (value >= 100).</summary>
        public static bool IsBeverageTile(TileType type)
        {
            int v = (int)type;
            return v >= 100;
        }

        /// <summary>Returns true if the tile is a beverage ingredient (102-119).</summary>
        public static bool IsBeverageIngredient(TileType type)
        {
            int v = (int)type;
            return v >= 102 && v <= 119;
        }

        /// <summary>Returns true if the tile is Glaçon (cold) or Souffle (hot) power-up.</summary>
        public static bool IsIceCube(TileType type)
        {
            return type == TileType.Glacon || type == TileType.Souffle;
        }

        /// <summary>Returns true if the tile is a beverage filler (130-133).</summary>
        public static bool IsBeverageFiller(TileType type)
        {
            int v = (int)type;
            return v >= 130 && v <= 133;
        }

        public static TileType FromName(string name)
        {
            if (name != null && _nameToType.TryGetValue(name, out TileType type))
                return type;
            return TileType.None;
        }

        /// <summary>
        /// Returns a random ingredient limited to the first maxTypes types.
        /// maxTypes=3 gives Tomate, Oignon, Poisson.
        /// </summary>
        public static TileType GetRandomIngredient(int maxTypes)
        {
            int max = Mathf.Clamp(maxTypes, 1, _ingredientTypes.Length);
            return _ingredientTypes[Random.Range(0, max)];
        }

        /// <summary>
        /// Returns the ingredient type at the given index (0-based).
        /// Clamped to valid range.
        /// </summary>
        public static TileType GetIngredientByIndex(int index)
        {
            int i = Mathf.Clamp(index, 0, _ingredientTypes.Length - 1);
            return _ingredientTypes[i];
        }

        /// <summary>
        /// Returns the number of available ingredient types.
        /// </summary>
        public static int IngredientCount => _ingredientTypes.Length;

        /// <summary>
        /// Returns the prototype display color for a given tile type.
        /// Used for development visualization before final sprites are available.
        /// </summary>
        public static Color GetColorForType(TileType type)
        {
            return type switch
            {
                TileType.Tomate => new Color(0.906f, 0.298f, 0.235f),
                TileType.Oignon => new Color(0.608f, 0.349f, 0.714f),
                TileType.Ail => new Color(0.961f, 0.961f, 0.863f),
                TileType.Poisson => new Color(0.204f, 0.596f, 0.859f),
                TileType.Viande => new Color(0.545f, 0.271f, 0.075f),
                TileType.BananePlantain => new Color(0.945f, 0.769f, 0.059f),
                TileType.Attieke => new Color(0.902f, 0.494f, 0.133f),
                // Sprint 13 ingredients
                TileType.Poulet => new Color(0.961f, 0.871f, 0.702f),
                TileType.Aubergine => new Color(0.467f, 0.188f, 0.561f),
                TileType.Piment => new Color(1f, 0.271f, 0f),
                TileType.Igname => new Color(0.871f, 0.722f, 0.529f),
                TileType.Riz => new Color(0.980f, 0.980f, 0.941f),
                TileType.GrainePalme => new Color(0.863f, 0.439f, 0.094f),
                TileType.Gombo => new Color(0.361f, 0.643f, 0.243f),
                TileType.Epices => new Color(0.804f, 0.361f, 0.204f),
                TileType.Huile => new Color(0.980f, 0.843f, 0.306f),
                TileType.Thon => new Color(0.431f, 0.553f, 0.671f),
                TileType.Placali => new Color(0.949f, 0.929f, 0.851f),
                TileType.FarineMais => new Color(0.976f, 0.906f, 0.620f),
                TileType.Sucre => new Color(0.996f, 0.996f, 0.996f),
                TileType.FarineMil => new Color(0.871f, 0.784f, 0.620f),
                TileType.PoissonFume => new Color(0.451f, 0.349f, 0.247f),
                TileType.Crabe => new Color(0.902f, 0.369f, 0.282f),
                TileType.Arachide => new Color(0.757f, 0.604f, 0.420f),
                TileType.Sauce => new Color(0.647f, 0.322f, 0.176f),
                // New ingredients
                TileType.Manioc => new Color(0.824f, 0.706f, 0.549f),
                TileType.FeuilleDah => new Color(0.243f, 0.471f, 0.196f),
                TileType.Djoumble => new Color(0.467f, 0.557f, 0.322f),
                TileType.Akpi => new Color(0.796f, 0.690f, 0.502f),
                TileType.Escargots => new Color(0.514f, 0.443f, 0.365f),
                TileType.Lait => new Color(0.969f, 0.969f, 0.949f),
                TileType.FeuillePatate => new Color(0.306f, 0.616f, 0.286f),
                TileType.PommeDeTerre => new Color(0.847f, 0.745f, 0.455f),
                TileType.FeuilleKplala => new Color(0.220f, 0.502f, 0.220f),
                TileType.Chou => new Color(0.596f, 0.784f, 0.478f),
                TileType.Carotte => new Color(0.933f, 0.565f, 0.169f),
                // Fillers
                TileType.Charbon => new Color(0.396f, 0.263f, 0.129f),
                TileType.Maggi => new Color(1f, 0.843f, 0f),
                TileType.Eau => new Color(0.529f, 0.808f, 0.922f),
                TileType.Ustensile => new Color(0.753f, 0.753f, 0.753f),
                // Specials
                TileType.Elan => new Color(0f, 0.808f, 0.820f),
                TileType.Tornade => new Color(0.541f, 0.169f, 0.886f),
                TileType.Explosion => new Color(1f, 0.388f, 0.278f),
                // Others
                TileType.Obstacle => new Color(0.3f, 0.3f, 0.3f),
                TileType.Caisse => new Color(0.6f, 0.4f, 0.2f),
                TileType.Adjovan => new Color(1f, 0.843f, 0f),
                // Beverage power-ups
                TileType.Glacon => new Color(0.529f, 0.808f, 0.980f),
                TileType.Souffle => new Color(0.9f, 0.9f, 0.95f),
                // Beverage ingredients
                TileType.BevSucre => new Color(0.996f, 0.996f, 0.996f),
                TileType.BevCitron => new Color(0.980f, 0.929f, 0.110f),
                TileType.BevMiel => new Color(0.933f, 0.710f, 0.133f),
                TileType.BevHibiscus => new Color(0.804f, 0.122f, 0.220f),
                TileType.BevGingembre => new Color(0.871f, 0.722f, 0.400f),
                TileType.BevMangue => new Color(1.000f, 0.800f, 0.200f),
                TileType.BevTamarin => new Color(0.545f, 0.271f, 0.075f),
                TileType.BevMenthe => new Color(0.314f, 0.784f, 0.471f),
                TileType.BevCorossol => new Color(0.498f, 0.733f, 0.298f),
                TileType.BevBaobab => new Color(0.871f, 0.784f, 0.620f),
                TileType.BevAnanas => new Color(0.976f, 0.855f, 0.184f),
                TileType.BevLait => new Color(0.961f, 0.961f, 0.941f),
                TileType.BevCouscousMil => new Color(0.871f, 0.784f, 0.620f),
                TileType.BevFeuilleDThe => new Color(0.361f, 0.525f, 0.243f),
                TileType.BevCafe => new Color(0.396f, 0.263f, 0.129f),
                TileType.BevPiment => new Color(1.000f, 0.271f, 0.000f),
                TileType.BevGrainDeMil => new Color(0.757f, 0.604f, 0.420f),
                TileType.BevNoixDeCoco => new Color(0.961f, 0.961f, 0.863f),
                // Beverage fillers
                TileType.BevPepin => new Color(0.2f, 0.2f, 0.2f),
                TileType.BevPeauDeFruit => new Color(0.7f, 0.6f, 0.5f),
                TileType.BevGrumeau => new Color(0.6f, 0.5f, 0.4f),
                TileType.BevMousse => new Color(0.9f, 0.85f, 0.8f),
                _ => Color.gray
            };
        }

        /// <summary>
        /// Returns the sprite key for a given TileType, depending on game phase.
        /// Market phase uses Raw sprites, Kitchen phase uses Cooked sprites.
        /// Fillers and Specials use the same key in both phases.
        /// Returns null for types without sprites (Obstacle, Adjovan, None).
        /// </summary>
        public static string GetSpriteKey(TileType type, bool isKitchen)
        {
            if (IsIngredient(type))
                return isKitchen ? $"{ToDisplayName(type)}_Cooked" : $"{ToDisplayName(type)}_Raw";
            if (IsFiller(type))
                return ToDisplayName(type);
            if (IsSpecial(type))
                return ToDisplayName(type);
            return null;
        }

        /// <summary>
        /// Returns the raw sprite key for a given TileType.
        /// Used to look up sprites in SO_TileSpriteConfig for the Market phase.
        /// </summary>
        public static string GetRawSpriteKey(TileType type)
        {
            if (IsIngredient(type))
                return $"{ToDisplayName(type)}_Raw";
            return null;
        }
    }
}

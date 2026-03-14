using System.Collections.Generic;
using MamieCuisine.Data;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Detects power-up combos when multiple power-ups are equipped together.
    /// Combos grant bonus effects beyond individual power-up capabilities.
    ///
    /// Known combos:
    /// - "Combo Feu" (Allume-Feu + Sablier): fire starts at max (100) instead of 66+15
    /// - "Combo Destruction" (Kankankan + Pilon): Pilon destroys a 3x3 area instead of 1 tile
    /// </summary>
    public static class PowerUpComboDetector
    {
        public struct ComboResult
        {
            public string ComboName;
            public string Description;
            public PowerUpType[] RequiredPowerUps;
        }

        private static readonly List<ComboResult> _combos = new List<ComboResult>
        {
            new ComboResult
            {
                ComboName = "Combo Feu",
                Description = "Le feu demarre au maximum !",
                RequiredPowerUps = new[] { PowerUpType.AllumeFeu, PowerUpType.Sablier }
            },
            new ComboResult
            {
                ComboName = "Combo Destruction",
                Description = "Le Pilon detruit une zone 3x3 !",
                RequiredPowerUps = new[] { PowerUpType.Pilon }
                // Requires Kankankan legendary to be active — checked at runtime
            }
        };

        /// <summary>
        /// Checks which combos are active given the equipped power-ups.
        /// </summary>
        /// <param name="equippedPowerUps">List of equipped power-up types.</param>
        /// <param name="hasActiveLegendary">Optional: active legendary type for cross-system combos.</param>
        /// <returns>List of active combos.</returns>
        public static List<ComboResult> DetectCombos(
            IReadOnlyList<PowerUpType> equippedPowerUps,
            LegendaryIngredientType hasActiveLegendary = LegendaryIngredientType.None)
        {
            var activeCombos = new List<ComboResult>();

            // Combo Feu: Allume-Feu + Sablier
            if (Contains(equippedPowerUps, PowerUpType.AllumeFeu) &&
                Contains(equippedPowerUps, PowerUpType.Sablier))
            {
                activeCombos.Add(_combos[0]);
            }

            // Combo Destruction: Pilon + Kankankan legendary
            if (Contains(equippedPowerUps, PowerUpType.Pilon) &&
                hasActiveLegendary == LegendaryIngredientType.Kankankan)
            {
                activeCombos.Add(_combos[1]);
            }

            return activeCombos;
        }

        /// <summary>
        /// Checks if the "Combo Feu" is active (Allume-Feu + Sablier).
        /// When active, fire should start at FIRE_MAX (100) instead of individual values.
        /// </summary>
        public static bool IsComboFeuActive(IReadOnlyList<PowerUpType> equippedPowerUps)
        {
            return Contains(equippedPowerUps, PowerUpType.AllumeFeu) &&
                   Contains(equippedPowerUps, PowerUpType.Sablier);
        }

        /// <summary>
        /// Checks if the "Combo Destruction" is active (Pilon + Kankankan).
        /// When active, Pilon should destroy a 3x3 area instead of a single tile.
        /// </summary>
        public static bool IsComboDestructionActive(
            IReadOnlyList<PowerUpType> equippedPowerUps,
            LegendaryIngredientType activeLegendary)
        {
            return Contains(equippedPowerUps, PowerUpType.Pilon) &&
                   activeLegendary == LegendaryIngredientType.Kankankan;
        }

        private static bool Contains(IReadOnlyList<PowerUpType> list, PowerUpType type)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == type) return true;
            }
            return false;
        }
    }
}

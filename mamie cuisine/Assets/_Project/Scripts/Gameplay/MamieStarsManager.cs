using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Data holder for Mamie challenge rewards.
    /// Contains the breakdown of what the player earns after a Mamie challenge.
    /// </summary>
    public class MamieChallengeReward
    {
        /// <summary>Cauris earned from the challenge.</summary>
        public int CaurisEarned;

        /// <summary>Mamie Stars earned (0 or 1).</summary>
        public int MamieStarsEarned;

        /// <summary>Legendary ingredient awarded. Null if none was earned (requires 3-star perfect victory).</summary>
        public string LegendaryIngredient;
    }

    /// <summary>
    /// Static service for managing Mamie Stars and Legendary Ingredients.
    /// Handles awarding stars for Mamie challenge victories, legendary ingredient inventory,
    /// and reward calculation. Same pattern as <see cref="GameSessionService"/> and
    /// <see cref="LivesManager"/> -- no MonoBehaviour, no Singleton.
    ///
    /// Persistence: PlayerPrefs-based (will migrate to server when backend is integrated).
    ///
    /// Legendary ingredients:
    /// - Adjovan: joker ingredient (can substitute any ingredient in a recipe)
    /// - Kankankan: eternal fire (fire gauge doesn't decay for 30s)
    /// - SelDuVillage: double portion (each dish counts as 2)
    /// </summary>
    public static class MamieStarsManager
    {
        #region Constants

        private const string MAMIE_STARS_KEY = "MamieStars";
        private const string LEGENDARY_INGREDIENTS_KEY = "LegendaryIngredients";

        /// <summary>All legendary ingredient names. Used for random selection on 3-star victories.</summary>
        private static readonly string[] _legendaryNames = new string[]
        {
            "Adjovan",
            "Kankankan",
            "SelDuVillage"
        };

        #endregion

        #region Public API

        /// <summary>
        /// Current total Mamie Stars earned across all challenges.
        /// </summary>
        public static int TotalMamieStars
        {
            get => PlayerPrefs.GetInt(MAMIE_STARS_KEY, 0);
        }

        /// <summary>
        /// Awards 1 Mamie Star for winning a challenge.
        /// Increments the persistent star count and publishes a <see cref="GameEvents.MamieStarsChangedEvent"/>.
        /// </summary>
        public static void AwardMamieStar()
        {
            int current = PlayerPrefs.GetInt(MAMIE_STARS_KEY, 0);
            current++;
            SaveStars(current);

            Debug.Log($"[MamieStarsManager] Awarded 1 Mamie Star. Total: {current}");

            GameEvents.Publish(new GameEvents.MamieStarsChangedEvent
            {
                TotalStars = current,
                Delta = 1
            });
        }

        /// <summary>
        /// Awards a random legendary ingredient for a 3-star perfect victory.
        /// Picks one of: Adjovan, Kankankan, SelDuVillage.
        /// The ingredient is appended to the player's persistent inventory.
        /// </summary>
        /// <returns>The name of the legendary ingredient awarded.</returns>
        public static string AwardRandomLegendaryIngredient()
        {
            int index = Random.Range(0, _legendaryNames.Length);
            string ingredient = _legendaryNames[index];

            string stored = PlayerPrefs.GetString(LEGENDARY_INGREDIENTS_KEY, "");

            if (string.IsNullOrEmpty(stored))
            {
                stored = ingredient;
            }
            else
            {
                stored = stored + "," + ingredient;
            }

            PlayerPrefs.SetString(LEGENDARY_INGREDIENTS_KEY, stored);
            PlayerPrefs.Save();

            Debug.Log($"[MamieStarsManager] Awarded legendary ingredient: {ingredient}. Inventory: {stored}");

            return ingredient;
        }

        /// <summary>
        /// Returns all legendary ingredients the player currently owns.
        /// Stored as a comma-separated string in PlayerPrefs; parsed into a list.
        /// May contain duplicates if the player earned the same ingredient multiple times.
        /// </summary>
        /// <returns>List of legendary ingredient names. Empty list if the player has none.</returns>
        public static List<string> GetLegendaryIngredients()
        {
            string stored = PlayerPrefs.GetString(LEGENDARY_INGREDIENTS_KEY, "");

            if (string.IsNullOrEmpty(stored))
            {
                return new List<string>();
            }

            string[] parts = stored.Split(',');
            List<string> result = new List<string>(parts.Length);

            for (int i = 0; i < parts.Length; i++)
            {
                string trimmed = parts[i].Trim();
                if (!string.IsNullOrEmpty(trimmed))
                {
                    result.Add(trimmed);
                }
            }

            return result;
        }

        /// <summary>
        /// Checks if the player owns at least one of a specific legendary ingredient.
        /// </summary>
        /// <param name="name">The legendary ingredient name (e.g., "Adjovan").</param>
        /// <returns>True if the player has at least one of the specified ingredient.</returns>
        public static bool HasLegendaryIngredient(string name)
        {
            string stored = PlayerPrefs.GetString(LEGENDARY_INGREDIENTS_KEY, "");

            if (string.IsNullOrEmpty(stored))
            {
                return false;
            }

            // Manual search to avoid LINQ allocation
            string[] parts = stored.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Trim() == name)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Consumes one instance of a legendary ingredient from the player's inventory.
        /// Removes the first occurrence of the ingredient from the comma-separated list.
        /// </summary>
        /// <param name="name">The legendary ingredient name to consume (e.g., "Kankankan").</param>
        /// <returns>True if the ingredient was found and consumed, false if the player doesn't own it.</returns>
        public static bool ConsumeLegendaryIngredient(string name)
        {
            string stored = PlayerPrefs.GetString(LEGENDARY_INGREDIENTS_KEY, "");

            if (string.IsNullOrEmpty(stored))
            {
                Debug.LogWarning($"[MamieStarsManager] Cannot consume '{name}': inventory is empty.");
                return false;
            }

            string[] parts = stored.Split(',');
            bool found = false;
            List<string> remaining = new List<string>(parts.Length);

            for (int i = 0; i < parts.Length; i++)
            {
                string trimmed = parts[i].Trim();

                // Remove only the first occurrence
                if (!found && trimmed == name)
                {
                    found = true;
                    continue;
                }

                if (!string.IsNullOrEmpty(trimmed))
                {
                    remaining.Add(trimmed);
                }
            }

            if (!found)
            {
                Debug.LogWarning($"[MamieStarsManager] Cannot consume '{name}': not found in inventory.");
                return false;
            }

            // Rebuild the comma-separated string without the consumed ingredient
            string updated = string.Join(",", remaining);
            PlayerPrefs.SetString(LEGENDARY_INGREDIENTS_KEY, updated);
            PlayerPrefs.Save();

            Debug.Log($"[MamieStarsManager] Consumed legendary ingredient: {name}. Remaining: {updated}");

            return true;
        }

        /// <summary>
        /// Calculates the full reward breakdown for a Mamie challenge based on stars earned.
        /// - 0 stars (defeat): no reward.
        /// - 1-2 stars (victory): cauris + 1 Mamie Star.
        /// - 3 stars (perfect victory): cauris + 1 Mamie Star + 1 random legendary ingredient.
        ///
        /// Cauris formula: MAMIE_VICTORY_CAURIS * MAMIE_SCORE_MULTIPLIER * stars / 3
        /// This scales the reward proportionally (1 star = 1/3, 2 stars = 2/3, 3 stars = full).
        /// </summary>
        /// <param name="stars">Stars earned in the challenge (0-3).</param>
        /// <returns>A <see cref="MamieChallengeReward"/> with the full reward breakdown.</returns>
        public static MamieChallengeReward CalculateReward(int stars)
        {
            MamieChallengeReward reward = new MamieChallengeReward
            {
                CaurisEarned = 0,
                MamieStarsEarned = 0,
                LegendaryIngredient = null
            };

            if (stars <= 0)
            {
                Debug.Log("[MamieStarsManager] Challenge lost (0 stars). No reward.");
                return reward;
            }

            // Cauris: base * multiplier * (stars / 3) for proportional scaling
            float rawCauris = GameConstants.MAMIE_VICTORY_CAURIS * GameConstants.MAMIE_SCORE_MULTIPLIER * stars / 3f;
            reward.CaurisEarned = Mathf.RoundToInt(rawCauris);

            // 1 Mamie Star for any victory
            reward.MamieStarsEarned = 1;

            // 3-star perfect victory: award a random legendary ingredient
            if (stars >= 3)
            {
                reward.LegendaryIngredient = _legendaryNames[Random.Range(0, _legendaryNames.Length)];
            }

            Debug.Log($"[MamieStarsManager] Reward calculated for {stars} star(s): " +
                      $"{reward.CaurisEarned} cauris, {reward.MamieStarsEarned} Mamie Star(s), " +
                      $"legendary: {reward.LegendaryIngredient ?? "none"}");

            return reward;
        }

        /// <summary>
        /// Resets all Mamie Stars data: total stars and legendary ingredient inventory.
        /// Intended for testing and debug purposes only.
        /// </summary>
        public static void ResetAll()
        {
            PlayerPrefs.DeleteKey(MAMIE_STARS_KEY);
            PlayerPrefs.DeleteKey(LEGENDARY_INGREDIENTS_KEY);
            PlayerPrefs.Save();

            Debug.Log("[MamieStarsManager] All Mamie Stars data reset.");
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Persists the Mamie Stars count to PlayerPrefs.
        /// </summary>
        /// <param name="count">Total Mamie Stars to save.</param>
        private static void SaveStars(int count)
        {
            PlayerPrefs.SetInt(MAMIE_STARS_KEY, count);
            PlayerPrefs.Save();
        }

        #endregion

        #region Editor Support

#if UNITY_EDITOR
        /// <summary>
        /// Clears static state when entering play mode to prevent stale data between sessions.
        /// </summary>
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticFields()
        {
            // MamieStarsManager is purely PlayerPrefs-backed with no static caches,
            // so no runtime state needs resetting. This method exists for consistency
            // with the project pattern and as a hook if cached fields are added later.
        }
#endif

        #endregion
    }
}

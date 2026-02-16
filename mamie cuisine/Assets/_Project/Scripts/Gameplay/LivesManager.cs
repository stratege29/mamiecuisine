using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Static service for managing lives/energy in Mamie Cuisine.
    /// Handles consumption, regeneration over time, and persistence via PlayerPrefs.
    /// Same pattern as <see cref="GameSessionService"/> — no MonoBehaviour, no Singleton.
    /// </summary>
    public static class LivesManager
    {
        #region Constants

        private const string LIVES_KEY = "Lives_Count";
        private const string LIVES_TIMESTAMP_KEY = "Lives_LastLossTimestamp";

        #endregion

        #region Internal Test Hook

        /// <summary>
        /// Time source delegate. Override in EditMode tests to control elapsed time.
        /// </summary>
        internal static System.Func<double> _getTimestamp = () => System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        #endregion

        #region Public API

        /// <summary>
        /// Current number of lives, accounting for any regeneration since last check.
        /// </summary>
        public static int CurrentLives
        {
            get
            {
                RecalculateRegen();
                return PlayerPrefs.GetInt(LIVES_KEY, GameConstants.MAX_LIVES);
            }
        }

        /// <summary>
        /// Returns true if the player has at least one life available.
        /// </summary>
        public static bool HasLives => CurrentLives > 0;

        /// <summary>
        /// Consumes one life. Records the loss timestamp for regeneration tracking.
        /// Returns false if the player already has 0 lives.
        /// </summary>
        public static bool ConsumeLife()
        {
            RecalculateRegen();
            int lives = PlayerPrefs.GetInt(LIVES_KEY, GameConstants.MAX_LIVES);

            if (lives <= 0)
            {
                Debug.Log("[LivesManager] Cannot consume life: already at 0.");
                return false;
            }

            lives--;
            SaveLives(lives);

            // Record timestamp only on the first loss (going from full)
            // or if no timestamp exists yet, so regen tracks from the earliest loss.
            if (!HasValidTimestamp())
            {
                SaveTimestamp(GetCurrentTimestamp());
                Debug.Log($"[LivesManager] Recorded loss timestamp for regeneration tracking.");
            }

            Debug.Log($"[LivesManager] Life consumed. Remaining: {lives}/{GameConstants.MAX_LIVES}");
            PublishLivesChanged();
            return true;
        }

        /// <summary>
        /// Adds lives to the player, capped at <see cref="GameConstants.MAX_LIVES"/>.
        /// </summary>
        /// <param name="count">Number of lives to add (default 1).</param>
        public static void AddLife(int count = 1)
        {
            RecalculateRegen();
            int lives = PlayerPrefs.GetInt(LIVES_KEY, GameConstants.MAX_LIVES);
            lives = Mathf.Min(lives + count, GameConstants.MAX_LIVES);
            SaveLives(lives);

            if (lives >= GameConstants.MAX_LIVES)
            {
                ClearTimestamp();
            }

            Debug.Log($"[LivesManager] Added {count} life(s). Current: {lives}/{GameConstants.MAX_LIVES}");
            PublishLivesChanged();
        }

        /// <summary>
        /// Returns the number of seconds until the next life regenerates.
        /// Returns -1 if lives are already at maximum.
        /// </summary>
        public static float GetSecondsUntilNextLife()
        {
            int lives = PlayerPrefs.GetInt(LIVES_KEY, GameConstants.MAX_LIVES);

            if (lives >= GameConstants.MAX_LIVES)
            {
                return -1f;
            }

            string tsString = PlayerPrefs.GetString(LIVES_TIMESTAMP_KEY, "0");
            if (!double.TryParse(tsString, out double lastTimestamp) || lastTimestamp <= 0.0)
            {
                return -1f;
            }

            double elapsed = GetCurrentTimestamp() - lastTimestamp;
            double remainder = elapsed % GameConstants.LIFE_REGEN_TIME;
            float secondsLeft = (float)(GameConstants.LIFE_REGEN_TIME - remainder);

            return secondsLeft;
        }

        /// <summary>
        /// Resets lives to maximum and clears the regeneration timestamp.
        /// Intended for testing purposes.
        /// </summary>
        public static void ResetToDefault()
        {
            SaveLives(GameConstants.MAX_LIVES);
            ClearTimestamp();
            Debug.Log($"[LivesManager] Reset to default. Lives: {GameConstants.MAX_LIVES}/{GameConstants.MAX_LIVES}");
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Recalculates how many lives have regenerated since the last loss timestamp
        /// and updates PlayerPrefs accordingly.
        /// </summary>
        private static void RecalculateRegen()
        {
            int lives = PlayerPrefs.GetInt(LIVES_KEY, GameConstants.MAX_LIVES);

            // Nothing to regenerate if already at max
            if (lives >= GameConstants.MAX_LIVES)
            {
                return;
            }

            // Read last loss timestamp
            string tsString = PlayerPrefs.GetString(LIVES_TIMESTAMP_KEY, "0");
            if (!double.TryParse(tsString, out double lastTimestamp) || lastTimestamp <= 0.0)
            {
                return;
            }

            // Compute elapsed time and how many lives to add
            double elapsed = GetCurrentTimestamp() - lastTimestamp;
            int livesToAdd = (int)(elapsed / GameConstants.LIFE_REGEN_TIME);

            if (livesToAdd > 0)
            {
                lives = Mathf.Min(lives + livesToAdd, GameConstants.MAX_LIVES);
                SaveLives(lives);

                // Advance timestamp by the consumed regen time (preserves partial progress)
                double consumedTime = livesToAdd * (double)GameConstants.LIFE_REGEN_TIME;
                SaveTimestamp(lastTimestamp + consumedTime);

                Debug.Log($"[LivesManager] Regenerated {livesToAdd} life(s). Current: {lives}/{GameConstants.MAX_LIVES}");
            }

            // If now at max, clear the timestamp entirely
            if (lives >= GameConstants.MAX_LIVES)
            {
                ClearTimestamp();
            }
        }

        private static void SaveLives(int count)
        {
            PlayerPrefs.SetInt(LIVES_KEY, count);
            PlayerPrefs.Save();
        }

        private static void SaveTimestamp(double timestamp)
        {
            PlayerPrefs.SetString(LIVES_TIMESTAMP_KEY, timestamp.ToString("F0"));
            PlayerPrefs.Save();
        }

        private static double GetCurrentTimestamp()
        {
            return _getTimestamp();
        }

        private static bool HasValidTimestamp()
        {
            string tsString = PlayerPrefs.GetString(LIVES_TIMESTAMP_KEY, "0");
            return double.TryParse(tsString, out double ts) && ts > 0.0;
        }

        private static void ClearTimestamp()
        {
            PlayerPrefs.DeleteKey(LIVES_TIMESTAMP_KEY);
            PlayerPrefs.Save();
        }

        private static void PublishLivesChanged()
        {
            GameEvents.Publish(new GameEvents.LivesChangedEvent
            {
                CurrentLives = PlayerPrefs.GetInt(LIVES_KEY, GameConstants.MAX_LIVES),
                MaxLives = GameConstants.MAX_LIVES,
                SecondsUntilNextLife = GetSecondsUntilNextLife()
            });
        }

        #endregion
    }
}

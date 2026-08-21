using System;
using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Data;

namespace MamieCuisine.Core
{
    /// <summary>
    /// Manages level progression, unlock state, and best scores/stars.
    /// Persists progress to PlayerPrefs as JSON via <see cref="LevelProgressData"/>.
    ///
    /// LevelManager does NOT publish events when recording results.
    /// Event publishing (LevelCompletedEvent, LevelFailedEvent) is the responsibility
    /// of LevelFlowManager, which calls <see cref="RecordLevelResult"/> directly.
    ///
    /// Initialization order: 2 (after GameManager, before LevelFlowManager).
    /// </summary>
    public class LevelManager : Singleton<LevelManager>
    {
        #region Fields

        [Header("Level Configuration")]
        [Tooltip("All level configs in the game. Assign via inspector or editor tool. Order does not matter; levels are looked up by levelNumber.")]
        [SerializeField] private SO_LevelConfig[] _allLevels;

        private LevelProgressData _progressData;
        private const string PROGRESS_KEY = "LevelProgress";

        /// <summary>
        /// O(1) lookup index mapping levelNumber -> SO_LevelConfig.
        /// Built once during initialization from the _allLevels array.
        /// </summary>
        private Dictionary<int, SO_LevelConfig> _levelConfigIndex;

        /// <summary>
        /// The level number selected by the player (set before starting gameplay).
        /// Defaults to -1 (not selected), which means "use highest unlocked level".
        /// Reset after being consumed by LevelFlowManager.
        /// </summary>
        private static int _selectedLevelNumber = -1;

        /// <summary>
        /// Sets the level number to play next. Called by MainMenuUI before transitioning.
        /// Use -1 to indicate "play the current frontier level".
        /// </summary>
        public static int SelectedLevelNumber
        {
            get => _selectedLevelNumber;
            set => _selectedLevelNumber = value;
        }

        /// <summary>
        /// Returns the level number to play, consuming the selection.
        /// If no explicit selection, returns the highest unlocked level.
        /// </summary>
        public int ConsumeSelectedLevel()
        {
            int level;
            if (_selectedLevelNumber > 0)
            {
                level = _selectedLevelNumber;
                _selectedLevelNumber = -1;
            }
            else
            {
                if (_progressData == null)
                {
                    Debug.LogWarning("[LevelManager] ConsumeSelectedLevel called before LoadProgress; defaulting to level 1.");
                    LoadProgress();
                }
                level = _progressData != null ? _progressData.highestUnlockedLevel : 1;
            }
            return level;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Total number of levels configured in the game.
        /// Returns 0 if the level array has not been assigned.
        /// </summary>
        public int TotalLevels => _allLevels?.Length ?? 0;

        /// <summary>
        /// The highest level number the player has unlocked.
        /// Players always start with level 1 unlocked.
        /// </summary>
        public int HighestUnlockedLevel => _progressData.highestUnlockedLevel;

        /// <summary>
        /// Whether the player has completed the tutorial sequence.
        /// </summary>
        public bool TutorialCompleted => _progressData.tutorialCompleted;

        #endregion

        #region Public API

        /// <summary>
        /// Returns the <see cref="SO_LevelConfig"/> for the given level number (1-based).
        /// Uses O(1) dictionary lookup via <see cref="_levelConfigIndex"/>.
        /// Returns null if no matching config is found or if levelNumber is out of range.
        /// </summary>
        /// <param name="levelNumber">The 1-based level number to look up.</param>
        /// <returns>The matching SO_LevelConfig, or null if not found.</returns>
        public SO_LevelConfig GetLevelConfig(int levelNumber)
        {
            if (_levelConfigIndex == null || levelNumber < 1)
            {
                return null;
            }

            if (_levelConfigIndex.TryGetValue(levelNumber, out var config))
            {
                return config;
            }

            Debug.LogWarning($"[LevelManager] No config found for level {levelNumber}.");
            return null;
        }

        /// <summary>
        /// Returns true if the given level number is unlocked (i.e., the player can play it).
        /// A level is unlocked if its number is less than or equal to <see cref="HighestUnlockedLevel"/>.
        /// </summary>
        /// <param name="levelNumber">The 1-based level number to check.</param>
        /// <returns>True if the level is unlocked, false otherwise.</returns>
        public bool IsLevelUnlocked(int levelNumber)
        {
            return levelNumber <= _progressData.highestUnlockedLevel;
        }

        /// <summary>
        /// Returns the best star rating the player has achieved on a given level.
        /// Returns 0 if the level has never been completed.
        /// </summary>
        /// <param name="levelNumber">The 1-based level number.</param>
        /// <returns>Best stars (0-3) for the level.</returns>
        public int GetBestStars(int levelNumber)
        {
            return _progressData.GetBestStars(levelNumber);
        }

        /// <summary>
        /// Returns the best score the player has achieved on a given level.
        /// Returns 0 if the level has never been completed.
        /// </summary>
        /// <param name="levelNumber">The 1-based level number.</param>
        /// <returns>Best score for the level, or 0 if never played.</returns>
        public int GetBestScore(int levelNumber)
        {
            return _progressData.GetBestScore(levelNumber);
        }

        /// <summary>
        /// Retrieves progress data for a contiguous range of levels in a single call.
        /// Avoids per-node allocation overhead when populating map UI with many nodes.
        /// Arrays are allocated by this method; caller receives ownership.
        /// </summary>
        /// <param name="startLevel">First level number in the range (1-based, inclusive).</param>
        /// <param name="endLevel">Last level number in the range (1-based, inclusive).</param>
        /// <param name="stars">Output array of best star ratings (0-3) per level.</param>
        /// <param name="scores">Output array of best scores per level.</param>
        /// <param name="unlocked">Output array of unlock states per level.</param>
        public void GetBatchProgress(int startLevel, int endLevel, out int[] stars, out int[] scores, out bool[] unlocked)
        {
            int count = Mathf.Max(0, endLevel - startLevel + 1);
            stars = new int[count];
            scores = new int[count];
            unlocked = new bool[count];

            for (int i = 0; i < count; i++)
            {
                int lvl = startLevel + i;
                stars[i] = _progressData.GetBestStars(lvl);
                scores[i] = _progressData.GetBestScore(lvl);
                unlocked[i] = lvl <= _progressData.highestUnlockedLevel;
            }
        }

        /// <summary>
        /// Returns the sum of the player's best star ratings across all completed levels.
        /// Useful for zone-gate checks and global progression display on the map.
        /// </summary>
        /// <returns>Total stars earned across all levels.</returns>
        public int GetTotalStars()
        {
            int total = 0;
            for (int i = 0; i < _progressData.bestStars.Count; i++)
            {
                total += _progressData.bestStars[i];
            }
            return total;
        }

        /// <summary>
        /// Records the result of a level attempt. Updates best score and stars if the new
        /// values are higher than previous records. Unlocks the next level if applicable.
        /// Automatically saves progress after recording.
        ///
        /// Note: This method does NOT publish LevelCompletedEvent. That responsibility
        /// belongs to LevelFlowManager, which orchestrates the full level flow.
        /// </summary>
        /// <param name="levelNumber">The 1-based level number that was completed.</param>
        /// <param name="score">The score achieved in this attempt.</param>
        /// <param name="stars">The stars earned in this attempt (0-3).</param>
        public void RecordLevelResult(int levelNumber, int score, int stars)
        {
            int previousHighest = _progressData.highestUnlockedLevel;
            _progressData.RecordResult(levelNumber, score, stars);
            SaveProgress();

            // Publish the unlock: LevelUnlockedPopupUI subscribes to this event
            // but it previously had zero publishers, so the celebration popup
            // could never appear.
            if (_progressData.highestUnlockedLevel > previousHighest)
            {
                int unlocked = _progressData.highestUnlockedLevel;
                var config = GetLevelConfig(unlocked);
                GameEvents.Publish(new GameEvents.LevelUnlockedEvent
                {
                    LevelNumber = unlocked,
                    DishName = (config != null && config.dish != null) ? config.dish.dishName : string.Empty,
                    CityName = string.Empty
                });
            }

            Debug.Log($"[LevelManager] Recorded result for level {levelNumber}: score={score}, stars={stars}. " +
                      $"Highest unlocked: {_progressData.highestUnlockedLevel}.");
        }

        /// <summary>
        /// Marks the tutorial as completed and saves progress.
        /// Called by the tutorial system once the player finishes all tutorial levels.
        /// </summary>
        public void MarkTutorialCompleted()
        {
            _progressData.tutorialCompleted = true;
            SaveProgress();

            Debug.Log("[LevelManager] Tutorial marked as completed.");
        }

        /// <summary>
        /// Resets all progress data to a fresh state. For testing and debug purposes only.
        /// Creates a new <see cref="LevelProgressData"/> and saves it immediately.
        /// </summary>
        public void ResetProgress()
        {
            _progressData = new LevelProgressData();
            SaveProgress();

            Debug.Log("[LevelManager] Progress reset to default.");
        }

        #endregion

        #region Save/Load

        /// <summary>
        /// Serializes the current progress data to JSON and stores it in PlayerPrefs.
        /// Called automatically after any progress change (RecordLevelResult, MarkTutorialCompleted, ResetProgress).
        /// </summary>
        public void SaveProgress()
        {
            string json = JsonUtility.ToJson(_progressData);
            PlayerPrefs.SetString(PROGRESS_KEY, json);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Loads progress data from PlayerPrefs. If no saved data exists,
        /// creates a fresh <see cref="LevelProgressData"/> with default values.
        /// Called automatically during singleton initialization.
        /// </summary>
        public void LoadProgress()
        {
            if (PlayerPrefs.HasKey(PROGRESS_KEY))
            {
                string json = PlayerPrefs.GetString(PROGRESS_KEY);

                // Wrap deserialization in try/catch — a corrupted PlayerPrefs payload
                // (e.g. app killed mid-save on Android) would otherwise crash on startup.
                try
                {
                    _progressData = JsonUtility.FromJson<LevelProgressData>(json);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[LevelManager] Exception deserializing progress data: {e.Message}. Resetting to defaults.");
                    _progressData = null;
                }

                if (_progressData == null)
                {
                    Debug.LogWarning("[LevelManager] Failed to deserialize progress data. Creating fresh data.");
                    _progressData = new LevelProgressData();
                    // Best-effort: clear the corrupted key so we don't keep trying to read it.
                    PlayerPrefs.DeleteKey(PROGRESS_KEY);
                }
                else
                {
                    Debug.Log($"[LevelManager] Progress loaded. Highest unlocked: {_progressData.highestUnlockedLevel}, " +
                              $"Tutorial completed: {_progressData.tutorialCompleted}.");
                }
            }
            else
            {
                _progressData = new LevelProgressData();
                Debug.Log("[LevelManager] No saved progress found. Created fresh data.");
            }
        }

        #endregion

        #region Unity Lifecycle

        /// <summary>
        /// Called once when the singleton is first initialized.
        /// Loads saved progress from PlayerPrefs and builds the level config index.
        /// </summary>
        protected override void OnSingletonInitialized()
        {
            LoadProgress();

            // Build O(1) lookup dictionary from the _allLevels array
            _levelConfigIndex = new Dictionary<int, SO_LevelConfig>();
            if (_allLevels != null)
                for (int i = 0; i < _allLevels.Length; i++)
                    if (_allLevels[i] != null)
                        _levelConfigIndex[_allLevels[i].levelNumber] = _allLevels[i];

            Debug.Log($"[LevelManager] Initialized: {_levelConfigIndex.Count} levels indexed, _allLevels={(_allLevels != null ? _allLevels.Length : 0)}");
        }

        #endregion
    }

    /// <summary>
    /// Serializable data container for level progression state.
    /// Stored as JSON in PlayerPrefs via <see cref="LevelManager"/>.
    ///
    /// Uses parallel arrays for per-level data (bestScores, bestStars) indexed by levelNumber - 1.
    /// Arrays grow dynamically when recording results for higher level numbers.
    /// </summary>
    [Serializable]
    public class LevelProgressData
    {
        /// <summary>
        /// The highest level number the player has unlocked.
        /// Defaults to 1 (first level is always unlocked).
        /// </summary>
        public int highestUnlockedLevel = 1;

        /// <summary>
        /// Whether the player has completed the tutorial.
        /// </summary>
        public bool tutorialCompleted;

        /// <summary>
        /// Best scores per level, indexed by (levelNumber - 1).
        /// </summary>
        public List<int> bestScores = new List<int>();

        /// <summary>
        /// Best star ratings per level, indexed by (levelNumber - 1).
        /// </summary>
        public List<int> bestStars = new List<int>();

        /// <summary>
        /// Returns the best star rating for a given level number (1-based).
        /// Returns 0 if the level has never been completed.
        /// </summary>
        public int GetBestStars(int levelNumber)
        {
            int index = levelNumber - 1;
            if (index < 0 || index >= bestStars.Count)
            {
                return 0;
            }
            return bestStars[index];
        }

        /// <summary>
        /// Returns the best score for a given level number (1-based).
        /// Returns 0 if the level has never been completed.
        /// </summary>
        public int GetBestScore(int levelNumber)
        {
            int index = levelNumber - 1;
            if (index < 0 || index >= bestScores.Count)
            {
                return 0;
            }
            return bestScores[index];
        }

        /// <summary>
        /// Records a level result. Updates best score and stars if the new values
        /// exceed previous records. Unlocks the next level if the current level
        /// matches the highest unlocked level and at least 1 star was earned.
        /// </summary>
        /// <param name="levelNumber">The 1-based level number.</param>
        /// <param name="score">The score achieved.</param>
        /// <param name="stars">The stars earned (0-3).</param>
        public void RecordResult(int levelNumber, int score, int stars)
        {
            int index = levelNumber - 1;
            if (index < 0)
            {
                return;
            }

            // Grow arrays if needed
            while (bestScores.Count <= index)
            {
                bestScores.Add(0);
            }
            while (bestStars.Count <= index)
            {
                bestStars.Add(0);
            }

            // Update best values (only if new result is better)
            if (score > bestScores[index])
            {
                bestScores[index] = score;
            }
            if (stars > bestStars[index])
            {
                bestStars[index] = stars;
            }

            // Unlock next level if player earned at least 1 star on the current frontier
            if (stars > 0 && levelNumber >= highestUnlockedLevel)
            {
                highestUnlockedLevel = levelNumber + 1;
            }
        }
    }
}

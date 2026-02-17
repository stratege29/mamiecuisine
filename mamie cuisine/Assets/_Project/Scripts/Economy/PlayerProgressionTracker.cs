using System;
using System.Collections.Generic;
using UnityEngine;

namespace MamieCuisine.Economy
{
    /// <summary>
    /// Tracks player progression milestones: which power-ups have been unlocked,
    /// which levels achieved first 3-star, and highest level cleared.
    /// Stored in PlayerPrefs as JSON.
    /// </summary>
    public static class PlayerProgressionTracker
    {
        private const string PROGRESSION_KEY = "PlayerProgression";

        [Serializable]
        private class ProgressionData
        {
            public List<int> unlockedMilestones = new List<int>();
            public List<int> first3Stars = new List<int>();
            public int highestLevelCleared;
        }

        private static ProgressionData _data;

        /// <summary>Highest level the player has ever cleared.</summary>
        public static int HighestLevelCleared
        {
            get { EnsureLoaded(); return _data.highestLevelCleared; }
        }

        /// <summary>
        /// Records a level clear. Returns true if this is the first time clearing this level.
        /// </summary>
        public static bool RecordLevelClear(int levelNumber)
        {
            EnsureLoaded();
            bool isFirstClear = !_data.unlockedMilestones.Contains(levelNumber);

            if (levelNumber > _data.highestLevelCleared)
                _data.highestLevelCleared = levelNumber;

            Save();
            return isFirstClear;
        }

        /// <summary>
        /// Records that a milestone reward was claimed for this level.
        /// Call after granting the reward to prevent re-granting.
        /// </summary>
        public static void RecordMilestoneClaimed(int levelNumber)
        {
            EnsureLoaded();
            if (!_data.unlockedMilestones.Contains(levelNumber))
            {
                _data.unlockedMilestones.Add(levelNumber);
                Save();
            }
        }

        /// <summary>
        /// Returns true if the milestone for this level was already claimed.
        /// </summary>
        public static bool IsMilestoneClaimed(int levelNumber)
        {
            EnsureLoaded();
            return _data.unlockedMilestones.Contains(levelNumber);
        }

        /// <summary>
        /// Records a first-time 3-star achievement. Returns true if this is the first time.
        /// </summary>
        public static bool RecordFirst3Stars(int levelNumber)
        {
            EnsureLoaded();
            if (_data.first3Stars.Contains(levelNumber))
                return false;

            _data.first3Stars.Add(levelNumber);
            Save();
            return true;
        }

        /// <summary>
        /// Returns true if the player already got 3 stars on this level before.
        /// </summary>
        public static bool HasFirst3Stars(int levelNumber)
        {
            EnsureLoaded();
            return _data.first3Stars.Contains(levelNumber);
        }

        /// <summary>
        /// Checks if a given power-up type has been unlocked via milestones.
        /// Uses the SO_PowerUpProgression to find which level unlocks which power-up,
        /// then checks if that milestone was claimed.
        /// </summary>
        public static bool IsPowerUpUnlocked(Data.PowerUpType type, Data.SO_PowerUpProgression progression)
        {
            if (progression == null) return true; // No progression data = all unlocked
            int unlockLevel = progression.GetUnlockLevel(type);
            if (unlockLevel < 0) return true; // Not in milestones = always available
            EnsureLoaded();
            return _data.highestLevelCleared >= unlockLevel || _data.unlockedMilestones.Contains(unlockLevel);
        }

        /// <summary>Resets all progression (for testing).</summary>
        public static void ResetToDefault()
        {
            PlayerPrefs.DeleteKey(PROGRESSION_KEY);
            PlayerPrefs.Save();
            _data = null;
            Debug.Log("[PlayerProgressionTracker] Reset to default");
        }

        private static void EnsureLoaded()
        {
            if (_data != null) return;

            string json = PlayerPrefs.GetString(PROGRESSION_KEY, "");
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    _data = JsonUtility.FromJson<ProgressionData>(json);
                }
                catch
                {
                    _data = new ProgressionData();
                }
            }
            else
            {
                _data = new ProgressionData();
            }
        }

        private static void Save()
        {
            if (_data == null) return;
            PlayerPrefs.SetString(PROGRESSION_KEY, JsonUtility.ToJson(_data));
            PlayerPrefs.Save();
        }
    }
}

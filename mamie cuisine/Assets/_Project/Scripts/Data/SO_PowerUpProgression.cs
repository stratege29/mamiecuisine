using System;
using UnityEngine;

namespace MamieCuisine.Data
{
    /// <summary>
    /// ScriptableObject defining the progressive unlock order for power-ups
    /// and the reward pools for 3-star victories.
    /// </summary>
    [CreateAssetMenu(fileName = "PowerUpProgression", menuName = "MamieCuisine/PowerUp Progression")]
    public class SO_PowerUpProgression : ScriptableObject
    {
        [Serializable]
        public class MilestoneReward
        {
            [Tooltip("Level number that triggers this unlock (on first clear)")]
            public int levelNumber;

            [Tooltip("Power-up type awarded")]
            public PowerUpType powerUpType;

            [Tooltip("Popup title (FR)")]
            public string tutorialTitleFR;

            [Tooltip("Popup description (FR)")]
            public string tutorialDescFR;
        }

        [Serializable]
        public class VictoryPool
        {
            [Tooltip("Minimum level number (inclusive)")]
            public int minLevel;

            [Tooltip("Maximum level number (inclusive)")]
            public int maxLevel;

            [Tooltip("Power-up types that can be awarded as 3-star bonus")]
            public PowerUpType[] pool;
        }

        [Header("Milestone Unlocks (one per power-up, in order)")]
        public MilestoneReward[] milestones;

        [Header("3-Star Victory Reward Pools (by level range)")]
        public VictoryPool[] victoryPools;

        /// <summary>
        /// Finds the milestone for a given level number, or null if none.
        /// </summary>
        public MilestoneReward FindMilestone(int levelNumber)
        {
            if (milestones == null) return null;
            for (int i = 0; i < milestones.Length; i++)
            {
                if (milestones[i].levelNumber == levelNumber)
                    return milestones[i];
            }
            return null;
        }

        /// <summary>
        /// Finds the victory pool for a given level number, or null if none.
        /// </summary>
        public VictoryPool FindVictoryPool(int levelNumber)
        {
            if (victoryPools == null) return null;
            for (int i = 0; i < victoryPools.Length; i++)
            {
                if (levelNumber >= victoryPools[i].minLevel && levelNumber <= victoryPools[i].maxLevel)
                    return victoryPools[i];
            }
            return null;
        }

        /// <summary>
        /// Returns the minimum level required to unlock a power-up type, or -1 if not found.
        /// </summary>
        public int GetUnlockLevel(PowerUpType type)
        {
            if (milestones == null) return -1;
            for (int i = 0; i < milestones.Length; i++)
            {
                if (milestones[i].powerUpType == type)
                    return milestones[i].levelNumber;
            }
            return -1;
        }
    }
}

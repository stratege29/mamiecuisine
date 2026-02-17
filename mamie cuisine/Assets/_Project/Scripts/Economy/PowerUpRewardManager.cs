using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;

namespace MamieCuisine.Economy
{
    /// <summary>
    /// Result of processing victory rewards.
    /// Contains milestone unlock info and bonus power-up (if any).
    /// </summary>
    public class RewardResult
    {
        /// <summary>Milestone unlocked (null if none).</summary>
        public SO_PowerUpProgression.MilestoneReward MilestoneUnlock;

        /// <summary>Bonus power-up from 3-star reward (None if not awarded).</summary>
        public PowerUpType BonusPowerUp = PowerUpType.None;

        /// <summary>True if any reward was given.</summary>
        public bool HasRewards => MilestoneUnlock != null || BonusPowerUp != PowerUpType.None;
    }

    /// <summary>
    /// Processes victory rewards: milestone power-up unlocks and 3-star bonus rewards.
    /// Called by LevelFlowManager after a level victory.
    /// </summary>
    public class PowerUpRewardManager : MonoBehaviour
    {
        [SerializeField] private SO_PowerUpProgression _progression;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        /// <summary>The loaded progression data (for use by PowerUpSelectionUI).</summary>
        public SO_PowerUpProgression Progression => _progression;

        private static PowerUpRewardManager _instance;
        public static PowerUpRewardManager Instance => _instance;

        private void Awake()
        {
            _instance = this;
        }

        private void OnDestroy()
        {
            if (_instance == this)
                _instance = null;
        }

        /// <summary>
        /// Processes all power-up rewards after a level victory.
        /// </summary>
        /// <param name="levelNumber">Completed level number.</param>
        /// <param name="stars">Stars earned (1-3).</param>
        /// <returns>Reward result with milestone and bonus info.</returns>
        public RewardResult ProcessVictoryRewards(int levelNumber, int stars)
        {
            var result = new RewardResult();

            if (_progression == null)
            {
                Debug.LogWarning("[PowerUpRewardManager] No SO_PowerUpProgression assigned.");
                return result;
            }

            // 1. Record level clear and check if first time
            bool isFirstClear = PlayerProgressionTracker.RecordLevelClear(levelNumber);

            // 2. Milestone unlock (first clear of a milestone level)
            if (isFirstClear)
            {
                var milestone = _progression.FindMilestone(levelNumber);
                if (milestone != null && !PlayerProgressionTracker.IsMilestoneClaimed(levelNumber))
                {
                    InventoryManager.GrantPowerUp(milestone.powerUpType);
                    PlayerProgressionTracker.RecordMilestoneClaimed(levelNumber);
                    result.MilestoneUnlock = milestone;

                    GameEvents.Publish(new GameEvents.PowerUpUnlockedEvent
                    {
                        PowerUpType = milestone.powerUpType.ToString(),
                        LevelNumber = levelNumber,
                        TitleFR = milestone.tutorialTitleFR,
                        DescriptionFR = milestone.tutorialDescFR
                    });

                    if (_enableDebugLogs)
                        Debug.Log($"[PowerUpRewardManager] Milestone unlock: {milestone.powerUpType} at level {levelNumber}");
                }
            }

            // 3. First-time 3-star bonus
            if (stars >= 3)
            {
                bool isFirst3Stars = PlayerProgressionTracker.RecordFirst3Stars(levelNumber);
                if (isFirst3Stars)
                {
                    var pool = _progression.FindVictoryPool(levelNumber);
                    if (pool != null && pool.pool.Length > 0)
                    {
                        var randomType = pool.pool[Random.Range(0, pool.pool.Length)];
                        InventoryManager.GrantPowerUp(randomType);
                        result.BonusPowerUp = randomType;

                        if (_enableDebugLogs)
                            Debug.Log($"[PowerUpRewardManager] 3-star bonus: {randomType} at level {levelNumber}");
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// Grants the starter kit (called once on first launch).
        /// </summary>
        public static void GrantStarterKit()
        {
            InventoryManager.GrantStarterKit();
        }
    }
}

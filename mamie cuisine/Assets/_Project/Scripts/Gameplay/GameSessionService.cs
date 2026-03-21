using System;
using UnityEngine;
using MamieCuisine.Economy;
using MamieCuisine.Network;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Game session service bridging client gameplay with backend API.
    /// Delegates cauris operations to CaurisManager.
    /// Sprint 15: Integrates with NetworkManager for server session tracking.
    /// If online and authenticated, POSTs to /game/start and /game/end.
    /// If offline, generates local UUID for session ID and queues via CloudSaveManager.
    /// </summary>
    public static class GameSessionService
    {
        /// <summary>
        /// Current server session ID. Null if no active session.
        /// Set by StartSession (from server or local UUID).
        /// </summary>
        private static string _currentSessionId;

        /// <summary>
        /// Public accessor for the current session ID.
        /// </summary>
        public static string CurrentSessionId => _currentSessionId;

        /// <summary>
        /// Current cauris balance (delegated to CaurisManager).
        /// Setter is deprecated - use CaurisManager.Earn/Spend instead.
        /// </summary>
        public static int CaurisBalance
        {
            get => CaurisManager.Balance;
            set
            {
                Debug.LogWarning("[GameSessionService] CaurisBalance setter is deprecated. Use CaurisManager.Earn/Spend instead.");
                // For backward compatibility, set via PlayerPrefs directly
                // This maintains old behavior but logs a warning
                int current = CaurisManager.Balance;
                if (value > current)
                {
                    CaurisManager.Earn(value - current, "LegacySet");
                }
                else if (value < current)
                {
                    CaurisManager.Spend(current - value, "LegacySet");
                }
            }
        }

        /// <summary>
        /// Starts a game session: validates and debits cauris for market budget.
        /// If online, POSTs to /game/start to get a server session_id.
        /// If offline, generates a local UUID as session_id.
        /// Returns true if the player has sufficient cauris.
        /// </summary>
        public static bool StartSession(int levelNumber, int marketBudget)
        {
            // Validate affordability only — actual spending is per-move in MarketGameManager
            if (!CaurisManager.CanAfford(marketBudget))
            {
                Debug.LogWarning($"[GameSessionService] Insufficient cauris: {CaurisManager.Balance} < {marketBudget}");
                return false;
            }

            // Generate a local session ID first (used as fallback if server is unreachable)
            _currentSessionId = Guid.NewGuid().ToString("N");

            // Attempt server session start if CloudSaveManager is online
            if (CloudSaveManager.Instance != null && CloudSaveManager.Instance.IsOnline)
            {
                var payload = new StartGamePayload
                {
                    level_number = levelNumber,
                    market_budget = marketBudget
                };

                NetworkManager.Instance.Post("/game/start", payload, (success, response) =>
                {
                    if (success)
                    {
                        try
                        {
                            var startResponse = JsonUtility.FromJson<StartGameResponse>(response);
                            if (!string.IsNullOrEmpty(startResponse.session_id))
                            {
                                _currentSessionId = startResponse.session_id;
                                Debug.Log($"[GameSessionService] Server session started: {_currentSessionId}");
                            }
                        }
                        catch (Exception e)
                        {
                            Debug.LogWarning($"[GameSessionService] Failed to parse StartGameResponse: {e.Message}");
                        }
                    }
                    else
                    {
                        Debug.LogWarning($"[GameSessionService] Server session start failed. Using local ID: {_currentSessionId}");
                    }
                }, useAuth: true);
            }
            else
            {
                Debug.Log($"[GameSessionService] Offline mode. Using local session ID: {_currentSessionId}");
            }

            Debug.Log($"[GameSessionService] Level {levelNumber} started. Budget reserved: {marketBudget} cauris (per-move spending). Balance: {CaurisManager.Balance}");
            return true;
        }

        /// <summary>
        /// Ends a game session: credits cauris reward on success.
        /// Reward scales with market budget so economy stays sustainable.
        /// Returns the number of cauris earned.
        /// </summary>
        public static int EndSession(int levelNumber, int score, int stars, bool success, int marketBudget = 150)
        {
            int caurisReward = 0;

            if (success && stars > 0)
            {
                caurisReward = CalculateCaurisReward(stars, marketBudget);
                CaurisManager.Earn(caurisReward, $"LevelReward:Level{levelNumber}:Stars{stars}");
                Debug.Log($"[GameSessionService] Level {levelNumber} completed. +{caurisReward} cauris ({stars} stars, cost {marketBudget}). Balance: {CaurisManager.Balance}");
            }
            else
            {
                Debug.Log($"[GameSessionService] Level {levelNumber} failed. No reward. Balance: {CaurisManager.Balance}");
            }

            // Server sync is handled by CloudSaveManager.SyncLevelResult() called from LevelFlowManager
            // Clear session ID after ending
            string endedSessionId = _currentSessionId;
            _currentSessionId = null;

            Debug.Log($"[GameSessionService] Session ended: {endedSessionId}");
            return caurisReward;
        }

        /// <summary>
        /// Calculates cauris reward based on stars and level cost.
        /// 1★ = 50% of cost (loss → pressure to improve)
        /// 2★ = 80% of cost (small loss → daily login helps)
        /// 3★ = 110% of cost (slight profit → rewards mastery)
        /// Mamie bonus (+150) is added separately by LevelFlowManager.
        /// </summary>
        public static int CalculateCaurisReward(int stars, int marketBudget = 150)
        {
            float ratio = stars switch
            {
                1 => Utils.GameConstants.CAURIS_REWARD_RATIO_1_STAR,
                2 => Utils.GameConstants.CAURIS_REWARD_RATIO_2_STAR,
                3 => Utils.GameConstants.CAURIS_REWARD_RATIO_3_STAR,
                _ => 0f
            };
            return Mathf.RoundToInt(marketBudget * ratio);
        }

        /// <summary>
        /// Checks if the player can afford to play a level with the given market budget.
        /// </summary>
        public static bool CanAffordLevel(int marketBudget)
        {
            return CaurisManager.CanAfford(marketBudget);
        }

        /// <summary>
        /// Resets cauris to default (for testing).
        /// </summary>
        public static void ResetToDefault()
        {
            _currentSessionId = null;
            CaurisManager.ResetToDefault();
            Debug.Log($"[GameSessionService] Reset to default. Balance: {CaurisManager.Balance}");
        }
    }
}

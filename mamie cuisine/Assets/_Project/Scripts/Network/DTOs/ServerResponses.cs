using System;

namespace MamieCuisine.Network
{
    /// <summary>
    /// Server response DTOs for JSON deserialization via JsonUtility.
    /// All classes use [Serializable] and public fields (JsonUtility requirement).
    /// Field names match the backend API snake_case convention.
    /// </summary>

    #region Auth Responses

    [Serializable]
    public class LoginResponse
    {
        public PlayerData player;
        public string token;
    }

    [Serializable]
    public class PlayerData
    {
        public string id;
        public string display_name;
        public int cauris_balance;
        public int current_level;
        public int total_stars;
        public int total_score;
        public int games_played;
        public int games_won;
        public string auth_provider;
    }

    #endregion

    #region Game Session Responses

    [Serializable]
    public class StartGameResponse
    {
        public string session_id;
        public int level_number;
    }

    [Serializable]
    public class EndGameResponse
    {
        public string session_id;
        public string status;
        public int stars_earned;
        public int kitchen_score;
        public int cauris_earned;
        public int new_balance;
        public bool next_level_unlocked;
    }

    #endregion

    #region Economy Responses

    [Serializable]
    public class BalanceResponse
    {
        public string player_id;
        public int cauris_balance;
    }

    [Serializable]
    public class PurchaseResponse
    {
        public bool success;
        public int new_balance;
        public string item_name;
        public int quantity;
    }

    [Serializable]
    public class DailyRewardResponse
    {
        public bool success;
        public int day;
        public int cauris_earned;
        public int new_balance;
        public bool streak_complete;
    }

    [Serializable]
    public class DailyRewardStatusResponse
    {
        public int current_day;
        public bool has_claimed_today;
        public int next_reward;
    }

    [Serializable]
    public class CreditMamieResponse
    {
        public bool success;
        public int cauris_earned;
        public int new_balance;
    }

    #endregion

    #region Ad Responses

    [Serializable]
    public class AdTokenResponse
    {
        public string token;
        public string expires_at;
    }

    #endregion

    #region Remote Config Responses

    [Serializable]
    public class RemoteConfigResponse
    {
        public GameBalanceConfig game_balance;
        public FeatureFlagsConfig feature_flags;
    }

    [Serializable]
    public class GameBalanceConfig
    {
        public int[] cauris_per_star;
        public int credit_mamie_amount;
        public int credit_mamie_threshold;
        public int ad_reward_amount;
        public int[] daily_rewards;
    }

    [Serializable]
    public class FeatureFlagsConfig
    {
        public bool events_enabled;
        public bool mamie_challenge_enabled;
        public bool ads_enabled;
    }

    #endregion

    #region Request Payloads

    /// <summary>
    /// Payload for POST /game/end - level completion data.
    /// </summary>
    [Serializable]
    public class LevelEndPayload
    {
        public string session_id;
        public string status;
        public int kitchen_score;
        public int stars_earned;
        public int dishes_produced;
        public int market_budget_spent;
        public int duration_seconds;
    }

    /// <summary>
    /// Payload for POST /game/mamie/end - Mamie challenge completion data.
    /// </summary>
    [Serializable]
    public class MamieEndPayload
    {
        public string session_id;
        public string status;
        public int mamie_score;
        public int mamie_stars;
        public string constraint_type;
        public int duration_seconds;
    }

    /// <summary>
    /// Payload for POST /game/start - start a game session.
    /// </summary>
    [Serializable]
    public class StartGamePayload
    {
        public int level_number;
        public int market_budget;
    }

    /// <summary>
    /// Payload for POST /economy/purchase - buy an item.
    /// </summary>
    [Serializable]
    public class PurchasePayload
    {
        public string item_type;
        public string item_name;
        public int quantity;
    }

    #endregion
}

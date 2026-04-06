using System;

namespace MamieCuisine.Network
{
    [Serializable]
    public class FriendData
    {
        public string friendship_id;
        public string player_id;
        public string display_name;
        public string avatar_id;
        public int current_level;
        public int total_score;
        public string last_login_at;
        public string friend_since;
    }

    [Serializable]
    public class PendingRequestData
    {
        public string friendship_id;
        public string requester_id;
        public string display_name;
        public string avatar_id;
        public int current_level;
        public string created_at;
    }

    [Serializable]
    public class AddFriendResponse
    {
        public string status;
        public string message;
        public string target_name;
    }

    [Serializable]
    public class FriendCodeResponse
    {
        public string friend_code;
    }

    [Serializable]
    public class LifeGiftData
    {
        public string gift_id;
        public string sender_id;
        public string sender_name;
        public string sender_avatar;
        public string sent_at;
    }

    [Serializable]
    public class SendLifeResponse
    {
        public string message;
        public string gift_id;
    }

    [Serializable]
    public class SendLifeAllResponse
    {
        public int sent_count;
        public int total_friends;
    }

    [Serializable]
    public class ClaimLifeResponse
    {
        public int lives;
        public string message;
    }

    [Serializable]
    public class LeaderboardEntry
    {
        public int rank;
        public string player_id;
        public string display_name;
        public string avatar_id;
        public int score;
        public int current_level;
        public bool is_self;
    }

    [Serializable]
    public class LeaderboardResponse
    {
        public string type;
        public LeaderboardEntry[] entries;
        public int player_rank;
        public int player_score;
        public int total_players;
    }

    [Serializable]
    public class ChallengeData
    {
        public string challenger_id;
        public string challenger_name;
        public string friend_id;
        public int level_number;
        public string created_at;
    }

    [Serializable]
    public class ChallengeResponse
    {
        public string message;
        public int level_number;
        public string friend_id;
    }

    [Serializable]
    public class ChallengeResultResponse
    {
        public bool won;
        public int player_score;
        public int challenger_score;
        public string challenger_name;
        public int level_number;
        public int reward_cauris;
    }

    [Serializable]
    public class DeviceTokenRequest
    {
        public string device_token;
        public string platform;
    }

    [Serializable]
    public class DeepLinkInviteResponse
    {
        public string invite_url;
        public string friend_code;
    }

    [Serializable]
    public class FacebookFriendData
    {
        public string facebook_id;
        public string display_name;
        public string player_id;
        public bool is_registered;
    }

    [Serializable]
    public class FacebookFriendsResponse
    {
        public FacebookFriendData[] friends;
        public int auto_added_count;
    }
}

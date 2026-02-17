using System;

namespace MamieCuisine.Network
{
    [Serializable]
    public class IAPValidationResponse
    {
        public bool success;
        public bool is_valid;
        public int cauris_granted;
        public int new_balance;
        public string product_id;
        public bool is_vip_activated;
    }

    [Serializable]
    public class CinetPayInitiateResponse
    {
        public string transaction_id;
        public string payment_url;
        public string status;
    }

    [Serializable]
    public class CinetPayStatusResponse
    {
        public string transaction_id;
        public string status;
        public int cauris_granted;
        public int new_balance;
    }

    [Serializable]
    public class VIPStatusResponse
    {
        public bool is_vip;
        public string expires_at;
        public string vip_platform;
        public bool can_claim_daily;
        public bool can_claim_weekly;
        public string[] benefits;
    }

    [Serializable]
    public class VIPClaimResponse
    {
        public bool success;
        public int cauris_earned;
        public int new_balance;
        public string legendary_granted;
    }

    [Serializable]
    public class IAPReceiptPayload
    {
        public string store;
        public string product_id;
        public string receipt_data;
        public string transaction_id;
    }

    [Serializable]
    public class CinetPayInitiatePayload
    {
        public string product_id;
        public string payment_method;
        public string phone_number;
    }
}

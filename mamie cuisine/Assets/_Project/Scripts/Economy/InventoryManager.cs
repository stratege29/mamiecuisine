using System;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;

namespace MamieCuisine.Economy
{
    /// <summary>
    /// Static inventory manager for power-ups (v2 — 10 new unified types, no legendaries).
    /// Stores item counts in PlayerPrefs as JSON.
    /// Uses "PowerUpInventory_v2" key to avoid collision with old data.
    /// </summary>
    public static class InventoryManager
    {
        private const string INVENTORY_KEY = "PowerUpInventory_v2";

        [Serializable]
        private class InventoryData
        {
            public int eventailDeMamie;
            public int oeilDeMamie;
            public int charbonArdent;
            public int loucheDeMamie;
            public int pilonDestructeur;
            public int pimentAtomique;
            public int coupDePouceDeMamie;
            public int maggiSecret;
            public int canariDeGrandMere;
            public int mamieAdjoua;
        }

        private static InventoryData _data;

        public static int GetPowerUpCount(PowerUpType type)
        {
            EnsureLoaded();
            return type switch
            {
                PowerUpType.EventailDeMamie => _data.eventailDeMamie,
                PowerUpType.OeilDeMamie => _data.oeilDeMamie,
                PowerUpType.CharbonArdent => _data.charbonArdent,
                PowerUpType.LoucheDeMamie => _data.loucheDeMamie,
                PowerUpType.PilonDestructeur => _data.pilonDestructeur,
                PowerUpType.PimentAtomique => _data.pimentAtomique,
                PowerUpType.CoupDePouceDeMamie => _data.coupDePouceDeMamie,
                PowerUpType.MaggiSecret => _data.maggiSecret,
                PowerUpType.CanariDeGrandMere => _data.canariDeGrandMere,
                PowerUpType.MamieAdjoua => _data.mamieAdjoua,
                _ => 0
            };
        }

        public static bool PurchasePowerUp(PowerUpType type)
        {
            if (type == PowerUpType.None)
            {
                Debug.LogWarning("[InventoryManager] Cannot purchase PowerUpType.None");
                return false;
            }

            int cost = PowerUpTypeHelper.GetCost(type);
            if (!CaurisManager.Spend(cost, $"PowerUpPurchase:{type}"))
                return false;

            EnsureLoaded();
            IncrementPowerUp(type);
            PublishInventoryEvent(type.ToString(), GetPowerUpCount(type), "Purchased");
            Save();

            string payload = $"{{\"item_type\":\"power_up\",\"item_name\":\"{type}\",\"quantity\":1}}";
            GameEvents.Publish(new GameEvents.EconomySyncRequestEvent
            {
                ActionType = 1,
                Payload = payload
            });

            Debug.Log($"[InventoryManager] Purchased {type} for {cost} cauris. New count: {GetPowerUpCount(type)}");
            return true;
        }

        public static void GrantPowerUp(PowerUpType type, int count = 1)
        {
            if (type == PowerUpType.None || count <= 0) return;

            EnsureLoaded();
            for (int i = 0; i < count; i++)
                IncrementPowerUp(type);

            PublishInventoryEvent(type.ToString(), GetPowerUpCount(type), "Granted");
            Save();

            Debug.Log($"[InventoryManager] Granted {count}x {type}. New count: {GetPowerUpCount(type)}");
        }

        public static bool ConsumePowerUp(PowerUpType type)
        {
            if (type == PowerUpType.None) return false;

            EnsureLoaded();
            if (GetPowerUpCount(type) <= 0)
            {
                Debug.LogWarning($"[InventoryManager] No {type} available to consume");
                return false;
            }

            DecrementPowerUp(type);
            PublishInventoryEvent(type.ToString(), GetPowerUpCount(type), "Consumed");
            Save();

            Debug.Log($"[InventoryManager] Consumed {type}. Remaining: {GetPowerUpCount(type)}");
            return true;
        }

        /// <summary>
        /// Overwrites local inventory with server data.
        /// </summary>
        public static void SyncFromServer(
            int eventailDeMamie, int oeilDeMamie, int charbonArdent,
            int loucheDeMamie, int pilonDestructeur, int pimentAtomique,
            int coupDePouceDeMamie, int maggiSecret, int canariDeGrandMere,
            int mamieAdjoua)
        {
            EnsureLoaded();
            _data.eventailDeMamie = eventailDeMamie;
            _data.oeilDeMamie = oeilDeMamie;
            _data.charbonArdent = charbonArdent;
            _data.loucheDeMamie = loucheDeMamie;
            _data.pilonDestructeur = pilonDestructeur;
            _data.pimentAtomique = pimentAtomique;
            _data.coupDePouceDeMamie = coupDePouceDeMamie;
            _data.maggiSecret = maggiSecret;
            _data.canariDeGrandMere = canariDeGrandMere;
            _data.mamieAdjoua = mamieAdjoua;
            Save();
            Debug.Log("[InventoryManager] Inventory synced from server");
        }

        /// <summary>
        /// Returns true if the player has at least one power-up of any type.
        /// </summary>
        public static bool HasAnyPowerUp()
        {
            EnsureLoaded();
            foreach (PowerUpType type in System.Enum.GetValues(typeof(PowerUpType)))
            {
                if (type == PowerUpType.None) continue;
                if (GetPowerUpCount(type) > 0) return true;
            }
            return false;
        }

        public static void GrantStarterKit()
        {
            const string STARTER_KIT_KEY = "StarterKitGranted_v3";
            if (PlayerPrefs.GetInt(STARTER_KIT_KEY, 0) == 1) return;

            // Common (Market + Kitchen discovery)
            GrantPowerUp(PowerUpType.EventailDeMamie, 2);  // Kitchen: fire gauge lock
            GrantPowerUp(PowerUpType.OeilDeMamie, 2);      // Both: highlight best moves

            // Uncommon (one of each)
            GrantPowerUp(PowerUpType.CharbonArdent, 1);    // Kitchen: destroy charbons
            GrantPowerUp(PowerUpType.LoucheDeMamie, 1);    // Both: shuffle + guarantee matches

            // Rare (one market-only so player sees it there)
            GrantPowerUp(PowerUpType.PilonDestructeur, 1); // Market: 3x3 destroy

            PlayerPrefs.SetInt(STARTER_KIT_KEY, 1);
            PlayerPrefs.Save();
            Debug.Log("[InventoryManager] Starter kit v3 granted: 2x Eventail, 2x Oeil, 1x Charbon, 1x Louche, 1x Pilon");
        }

        public static void ResetToDefault()
        {
            PlayerPrefs.DeleteKey(INVENTORY_KEY);
            PlayerPrefs.Save();
            _data = null;
            Debug.Log("[InventoryManager] Reset to default (empty inventory)");
        }

        #region Internal Helpers

        private static void IncrementPowerUp(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.EventailDeMamie: _data.eventailDeMamie++; break;
                case PowerUpType.OeilDeMamie: _data.oeilDeMamie++; break;
                case PowerUpType.CharbonArdent: _data.charbonArdent++; break;
                case PowerUpType.LoucheDeMamie: _data.loucheDeMamie++; break;
                case PowerUpType.PilonDestructeur: _data.pilonDestructeur++; break;
                case PowerUpType.PimentAtomique: _data.pimentAtomique++; break;
                case PowerUpType.CoupDePouceDeMamie: _data.coupDePouceDeMamie++; break;
                case PowerUpType.MaggiSecret: _data.maggiSecret++; break;
                case PowerUpType.CanariDeGrandMere: _data.canariDeGrandMere++; break;
                case PowerUpType.MamieAdjoua: _data.mamieAdjoua++; break;
            }
        }

        private static void DecrementPowerUp(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.EventailDeMamie: _data.eventailDeMamie = Mathf.Max(0, _data.eventailDeMamie - 1); break;
                case PowerUpType.OeilDeMamie: _data.oeilDeMamie = Mathf.Max(0, _data.oeilDeMamie - 1); break;
                case PowerUpType.CharbonArdent: _data.charbonArdent = Mathf.Max(0, _data.charbonArdent - 1); break;
                case PowerUpType.LoucheDeMamie: _data.loucheDeMamie = Mathf.Max(0, _data.loucheDeMamie - 1); break;
                case PowerUpType.PilonDestructeur: _data.pilonDestructeur = Mathf.Max(0, _data.pilonDestructeur - 1); break;
                case PowerUpType.PimentAtomique: _data.pimentAtomique = Mathf.Max(0, _data.pimentAtomique - 1); break;
                case PowerUpType.CoupDePouceDeMamie: _data.coupDePouceDeMamie = Mathf.Max(0, _data.coupDePouceDeMamie - 1); break;
                case PowerUpType.MaggiSecret: _data.maggiSecret = Mathf.Max(0, _data.maggiSecret - 1); break;
                case PowerUpType.CanariDeGrandMere: _data.canariDeGrandMere = Mathf.Max(0, _data.canariDeGrandMere - 1); break;
                case PowerUpType.MamieAdjoua: _data.mamieAdjoua = Mathf.Max(0, _data.mamieAdjoua - 1); break;
            }
        }

        private static void PublishInventoryEvent(string powerUpType, int newCount, string action)
        {
            GameEvents.Publish(new GameEvents.PowerUpInventoryChangedEvent
            {
                PowerUpType = powerUpType,
                NewCount = newCount,
                Action = action
            });
        }

        private static void EnsureLoaded()
        {
            if (_data != null) return;

            string json = PlayerPrefs.GetString(INVENTORY_KEY, "");
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    _data = JsonUtility.FromJson<InventoryData>(json);
                }
                catch
                {
                    Debug.LogWarning("[InventoryManager] Failed to parse inventory data, resetting.");
                    _data = new InventoryData();
                }
            }
            else
            {
                _data = new InventoryData();
            }
        }

        private static void Save()
        {
            if (_data == null) return;
            string json = JsonUtility.ToJson(_data);
            PlayerPrefs.SetString(INVENTORY_KEY, json);
            PlayerPrefs.Save();
        }

        #endregion
    }
}

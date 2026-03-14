using System;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;

namespace MamieCuisine.Economy
{
    /// <summary>
    /// Static inventory manager for power-ups and legendary ingredients.
    /// Stores item counts in PlayerPrefs as JSON.
    /// Handles purchasing (via CaurisManager), granting, and consuming items.
    /// Publishes PowerUpInventoryChangedEvent on all inventory changes.
    /// </summary>
    public static class InventoryManager
    {
        private const string INVENTORY_KEY = "PowerUpInventory";

        [Serializable]
        private class InventoryData
        {
            public int poussePousse;
            public int allumeFeu;
            public int melangeur;
            public int oeilDeMamie;
            public int panierDAvance;
            public int pilon;
            public int mainDeMamie;
            public int sablier;
            public int derniereChance;
            public int adjovan;
            public int kankankan;
            public int selDuVillage;
        }

        private static InventoryData _data;

        /// <summary>
        /// Returns the count of a specific power-up type.
        /// </summary>
        public static int GetPowerUpCount(PowerUpType type)
        {
            EnsureLoaded();
            return type switch
            {
                PowerUpType.PoussePousse => _data.poussePousse,
                PowerUpType.AllumeFeu => _data.allumeFeu,
                PowerUpType.Melangeur => _data.melangeur,
                PowerUpType.OeilDeMamie => _data.oeilDeMamie,
                PowerUpType.PanierDAvance => _data.panierDAvance,
                PowerUpType.Pilon => _data.pilon,
                PowerUpType.MainDeMamie => _data.mainDeMamie,
                PowerUpType.Sablier => _data.sablier,
                PowerUpType.DerniereChance => _data.derniereChance,
                _ => 0
            };
        }

        /// <summary>
        /// Returns the count of a specific legendary ingredient type.
        /// </summary>
        public static int GetLegendaryCount(LegendaryIngredientType type)
        {
            EnsureLoaded();
            return type switch
            {
                LegendaryIngredientType.Adjovan => _data.adjovan,
                LegendaryIngredientType.Kankankan => _data.kankankan,
                LegendaryIngredientType.SelDuVillage => _data.selDuVillage,
                _ => 0
            };
        }

        /// <summary>
        /// Purchases a power-up using cauris.
        /// Deducts cost via CaurisManager, increments inventory, and publishes event.
        /// </summary>
        /// <param name="type">Power-up type to purchase.</param>
        /// <returns>True if purchased successfully, false if insufficient funds.</returns>
        public static bool PurchasePowerUp(PowerUpType type)
        {
            if (type == PowerUpType.None)
            {
                Debug.LogWarning("[InventoryManager] Cannot purchase PowerUpType.None");
                return false;
            }

            int cost = PowerUpTypeHelper.GetCost(type);
            if (!CaurisManager.Spend(cost, $"PowerUpPurchase:{type}"))
            {
                return false;
            }

            EnsureLoaded();
            IncrementPowerUp(type);
            PublishInventoryEvent(type.ToString(), GetPowerUpCount(type), "Purchased");
            Save();

            // Sprint 15: Sync purchase to server via GameEvents bridge
            string payload = $"{{\"item_type\":\"power_up\",\"item_name\":\"{type}\",\"quantity\":1}}";
            GameEvents.Publish(new GameEvents.EconomySyncRequestEvent
            {
                ActionType = 1, // SyncActionType.Purchase
                Payload = payload
            });

            Debug.Log($"[InventoryManager] Purchased {type} for {cost} cauris. New count: {GetPowerUpCount(type)}");
            return true;
        }

        /// <summary>
        /// Purchases a legendary ingredient using cauris.
        /// Deducts cost via CaurisManager, increments inventory, and publishes event.
        /// </summary>
        /// <param name="type">Legendary ingredient type to purchase.</param>
        /// <returns>True if purchased successfully, false if insufficient funds.</returns>
        public static bool PurchaseLegendary(LegendaryIngredientType type)
        {
            if (type == LegendaryIngredientType.None)
            {
                Debug.LogWarning("[InventoryManager] Cannot purchase LegendaryIngredientType.None");
                return false;
            }

            int cost = PowerUpTypeHelper.GetCost(type);
            if (!CaurisManager.Spend(cost, $"LegendaryPurchase:{type}"))
            {
                return false;
            }

            EnsureLoaded();
            IncrementLegendary(type);
            PublishInventoryEvent(type.ToString(), GetLegendaryCount(type), "Purchased");
            Save();

            string payload = $"{{\"item_type\":\"legendary\",\"item_name\":\"{type}\",\"quantity\":1}}";
            GameEvents.Publish(new GameEvents.EconomySyncRequestEvent
            {
                ActionType = 1, // SyncActionType.Purchase
                Payload = payload
            });

            Debug.Log($"[InventoryManager] Purchased {type} for {cost} cauris. New count: {GetLegendaryCount(type)}");
            return true;
        }

        /// <summary>
        /// Grants a power-up to the player for free (no cost).
        /// Used for rewards (e.g., daily login, promotions).
        /// </summary>
        /// <param name="type">Power-up type to grant.</param>
        /// <param name="count">Number of items to grant (default 1).</param>
        public static void GrantPowerUp(PowerUpType type, int count = 1)
        {
            if (type == PowerUpType.None || count <= 0)
            {
                Debug.LogWarning($"[InventoryManager] Invalid grant: {type} x{count}");
                return;
            }

            EnsureLoaded();
            for (int i = 0; i < count; i++)
            {
                IncrementPowerUp(type);
            }

            PublishInventoryEvent(type.ToString(), GetPowerUpCount(type), "Granted");
            Save();

            Debug.Log($"[InventoryManager] Granted {count}x {type}. New count: {GetPowerUpCount(type)}");
        }

        /// <summary>
        /// Grants a legendary ingredient to the player for free (no cost).
        /// Used for rewards (e.g., daily login day 7, events).
        /// </summary>
        /// <param name="type">Legendary ingredient type to grant.</param>
        /// <param name="count">Number of items to grant (default 1).</param>
        public static void GrantLegendary(LegendaryIngredientType type, int count = 1)
        {
            if (type == LegendaryIngredientType.None || count <= 0)
            {
                Debug.LogWarning($"[InventoryManager] Invalid grant: {type} x{count}");
                return;
            }

            EnsureLoaded();
            for (int i = 0; i < count; i++)
            {
                IncrementLegendary(type);
            }

            PublishInventoryEvent(type.ToString(), GetLegendaryCount(type), "Granted");
            Save();

            Debug.Log($"[InventoryManager] Granted {count}x {type}. New count: {GetLegendaryCount(type)}");
        }

        /// <summary>
        /// Consumes a power-up from inventory (decrements count).
        /// Returns false if count is already 0.
        /// </summary>
        /// <param name="type">Power-up type to consume.</param>
        /// <returns>True if consumed successfully, false if none available.</returns>
        public static bool ConsumePowerUp(PowerUpType type)
        {
            if (type == PowerUpType.None)
            {
                Debug.LogWarning("[InventoryManager] Cannot consume PowerUpType.None");
                return false;
            }

            EnsureLoaded();
            int currentCount = GetPowerUpCount(type);
            if (currentCount <= 0)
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
        /// Consumes a legendary ingredient from inventory (decrements count).
        /// Returns false if count is already 0.
        /// </summary>
        /// <param name="type">Legendary ingredient type to consume.</param>
        /// <returns>True if consumed successfully, false if none available.</returns>
        public static bool ConsumeLegendary(LegendaryIngredientType type)
        {
            if (type == LegendaryIngredientType.None)
            {
                Debug.LogWarning("[InventoryManager] Cannot consume LegendaryIngredientType.None");
                return false;
            }

            EnsureLoaded();
            int currentCount = GetLegendaryCount(type);
            if (currentCount <= 0)
            {
                Debug.LogWarning($"[InventoryManager] No {type} available to consume");
                return false;
            }

            DecrementLegendary(type);
            PublishInventoryEvent(type.ToString(), GetLegendaryCount(type), "Consumed");
            Save();

            Debug.Log($"[InventoryManager] Consumed {type}. Remaining: {GetLegendaryCount(type)}");
            return true;
        }

        /// <summary>
        /// Overwrites local inventory with server data.
        /// Called by CloudSaveManager during state reconciliation.
        /// Sprint 15: Cloud save integration.
        /// </summary>
        /// <param name="poussePousse">Count of PoussePousse power-ups.</param>
        /// <param name="allumeFeu">Count of AllumeFeu power-ups.</param>
        /// <param name="melangeur">Count of Melangeur power-ups.</param>
        /// <param name="oeilDeMamie">Count of OeilDeMamie power-ups.</param>
        /// <param name="panierDAvance">Count of PanierDAvance power-ups.</param>
        /// <param name="adjovan">Count of Adjovan legendary ingredients.</param>
        /// <param name="kankankan">Count of Kankankan legendary ingredients.</param>
        /// <param name="selDuVillage">Count of SelDuVillage legendary ingredients.</param>
        public static void SyncFromServer(
            int poussePousse, int allumeFeu, int melangeur,
            int oeilDeMamie, int panierDAvance,
            int pilon, int mainDeMamie, int sablier, int derniereChance,
            int adjovan, int kankankan, int selDuVillage)
        {
            EnsureLoaded();

            _data.poussePousse = poussePousse;
            _data.allumeFeu = allumeFeu;
            _data.melangeur = melangeur;
            _data.oeilDeMamie = oeilDeMamie;
            _data.panierDAvance = panierDAvance;
            _data.pilon = pilon;
            _data.mainDeMamie = mainDeMamie;
            _data.sablier = sablier;
            _data.derniereChance = derniereChance;
            _data.adjovan = adjovan;
            _data.kankankan = kankankan;
            _data.selDuVillage = selDuVillage;

            Save();
            Debug.Log("[InventoryManager] Inventory synced from server");
        }

        /// <summary>
        /// Grants the starter kit on first launch: 1x Oeil de Mamie.
        /// Called once; subsequent calls are no-ops.
        /// </summary>
        public static void GrantStarterKit()
        {
            const string STARTER_KIT_KEY = "StarterKitGranted";
            if (PlayerPrefs.GetInt(STARTER_KIT_KEY, 0) == 1)
                return;

            GrantPowerUp(PowerUpType.OeilDeMamie, 1);
            PlayerPrefs.SetInt(STARTER_KIT_KEY, 1);
            PlayerPrefs.Save();

            Debug.Log("[InventoryManager] Starter kit granted: 1x Oeil de Mamie");
        }

        /// <summary>
        /// Resets inventory to empty state (for testing).
        /// </summary>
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
                case PowerUpType.PoussePousse: _data.poussePousse++; break;
                case PowerUpType.AllumeFeu: _data.allumeFeu++; break;
                case PowerUpType.Melangeur: _data.melangeur++; break;
                case PowerUpType.OeilDeMamie: _data.oeilDeMamie++; break;
                case PowerUpType.PanierDAvance: _data.panierDAvance++; break;
                case PowerUpType.Pilon: _data.pilon++; break;
                case PowerUpType.MainDeMamie: _data.mainDeMamie++; break;
                case PowerUpType.Sablier: _data.sablier++; break;
                case PowerUpType.DerniereChance: _data.derniereChance++; break;
            }
        }

        private static void DecrementPowerUp(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.PoussePousse: _data.poussePousse = Mathf.Max(0, _data.poussePousse - 1); break;
                case PowerUpType.AllumeFeu: _data.allumeFeu = Mathf.Max(0, _data.allumeFeu - 1); break;
                case PowerUpType.Melangeur: _data.melangeur = Mathf.Max(0, _data.melangeur - 1); break;
                case PowerUpType.OeilDeMamie: _data.oeilDeMamie = Mathf.Max(0, _data.oeilDeMamie - 1); break;
                case PowerUpType.PanierDAvance: _data.panierDAvance = Mathf.Max(0, _data.panierDAvance - 1); break;
                case PowerUpType.Pilon: _data.pilon = Mathf.Max(0, _data.pilon - 1); break;
                case PowerUpType.MainDeMamie: _data.mainDeMamie = Mathf.Max(0, _data.mainDeMamie - 1); break;
                case PowerUpType.Sablier: _data.sablier = Mathf.Max(0, _data.sablier - 1); break;
                case PowerUpType.DerniereChance: _data.derniereChance = Mathf.Max(0, _data.derniereChance - 1); break;
            }
        }

        private static void IncrementLegendary(LegendaryIngredientType type)
        {
            switch (type)
            {
                case LegendaryIngredientType.Adjovan: _data.adjovan++; break;
                case LegendaryIngredientType.Kankankan: _data.kankankan++; break;
                case LegendaryIngredientType.SelDuVillage: _data.selDuVillage++; break;
            }
        }

        private static void DecrementLegendary(LegendaryIngredientType type)
        {
            switch (type)
            {
                case LegendaryIngredientType.Adjovan: _data.adjovan = Mathf.Max(0, _data.adjovan - 1); break;
                case LegendaryIngredientType.Kankankan: _data.kankankan = Mathf.Max(0, _data.kankankan - 1); break;
                case LegendaryIngredientType.SelDuVillage: _data.selDuVillage = Mathf.Max(0, _data.selDuVillage - 1); break;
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
                    Debug.LogWarning("[InventoryManager] Failed to parse inventory data, resetting to empty.");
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

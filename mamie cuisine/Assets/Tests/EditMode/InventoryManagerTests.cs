using NUnit.Framework;
using UnityEngine;
using MamieCuisine.Economy;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// Unit tests for InventoryManager.
    /// Tests power-up and legendary ingredient inventory, purchases, consumption, and grants.
    /// </summary>
    [TestFixture]
    public class InventoryManagerTests
    {
        [SetUp]
        public void SetUp()
        {
            CaurisManager.ResetToDefault();
            InventoryManager.ResetToDefault();
            TransactionLog.ResetToDefault();
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();

            CaurisManager.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
        }

        // =========================
        // Initial State Tests
        // =========================

        [Test]
        public void InitialInventory_AllZero()
        {
            Assert.AreEqual(0, InventoryManager.GetPowerUpCount(PowerUpType.PoussePousse),
                "Initial power-up count should be 0");
            Assert.AreEqual(0, InventoryManager.GetPowerUpCount(PowerUpType.AllumeFeu),
                "Initial power-up count should be 0");
            Assert.AreEqual(0, InventoryManager.GetPowerUpCount(PowerUpType.Melangeur),
                "Initial power-up count should be 0");
            Assert.AreEqual(0, InventoryManager.GetPowerUpCount(PowerUpType.OeilDeMamie),
                "Initial power-up count should be 0");
            Assert.AreEqual(0, InventoryManager.GetPowerUpCount(PowerUpType.PanierDAvance),
                "Initial power-up count should be 0");

            Assert.AreEqual(0, InventoryManager.GetLegendaryCount(LegendaryIngredientType.Adjovan),
                "Initial legendary count should be 0");
            Assert.AreEqual(0, InventoryManager.GetLegendaryCount(LegendaryIngredientType.Kankankan),
                "Initial legendary count should be 0");
            Assert.AreEqual(0, InventoryManager.GetLegendaryCount(LegendaryIngredientType.SelDuVillage),
                "Initial legendary count should be 0");
        }

        // =========================
        // Purchase Tests
        // =========================

        [Test]
        public void PurchasePowerUp_SufficientCauris_AddsItem()
        {
            // Balance starts at 500 cauris, Pousse-Pousse costs 30
            bool success = InventoryManager.PurchasePowerUp(PowerUpType.PoussePousse);

            Assert.IsTrue(success, "Purchase should succeed with sufficient cauris");
            Assert.AreEqual(1, InventoryManager.GetPowerUpCount(PowerUpType.PoussePousse),
                "Inventory should have 1 Pousse-Pousse");
            Assert.AreEqual(500 - GameConstants.COST_POUSSE_POUSSE, CaurisManager.Balance,
                "Cauris should be deducted");
        }

        [Test]
        public void PurchasePowerUp_InsufficientCauris_ReturnsFalse()
        {
            // Spend most cauris, leaving less than 50 (cost of Panier d'Avance)
            CaurisManager.Spend(460, "test");  // Balance is now 40

            bool success = InventoryManager.PurchasePowerUp(PowerUpType.PanierDAvance);

            Assert.IsFalse(success, "Purchase should fail with insufficient cauris");
            Assert.AreEqual(0, InventoryManager.GetPowerUpCount(PowerUpType.PanierDAvance),
                "Inventory should remain at 0");
            Assert.AreEqual(40, CaurisManager.Balance, "Balance should not change");
        }

        // =========================
        // Consume Tests
        // =========================

        [Test]
        public void ConsumePowerUp_HasItem_DecreasesCount()
        {
            InventoryManager.GrantPowerUp(PowerUpType.AllumeFeu, 2);

            bool success = InventoryManager.ConsumePowerUp(PowerUpType.AllumeFeu);

            Assert.IsTrue(success, "Consume should succeed when item exists");
            Assert.AreEqual(1, InventoryManager.GetPowerUpCount(PowerUpType.AllumeFeu),
                "Count should decrease by 1");
        }

        [Test]
        public void ConsumePowerUp_NoItems_ReturnsFalse()
        {
            bool success = InventoryManager.ConsumePowerUp(PowerUpType.Melangeur);

            Assert.IsFalse(success, "Consume should fail when no items exist");
            Assert.AreEqual(0, InventoryManager.GetPowerUpCount(PowerUpType.Melangeur),
                "Count should remain 0");
        }

        // =========================
        // Grant Tests
        // =========================

        [Test]
        public void GrantPowerUp_IncreasesCount_NoCaurisDebit()
        {
            int initialBalance = CaurisManager.Balance;

            InventoryManager.GrantPowerUp(PowerUpType.OeilDeMamie, 3);

            Assert.AreEqual(3, InventoryManager.GetPowerUpCount(PowerUpType.OeilDeMamie),
                "Grant should add 3 items");
            Assert.AreEqual(initialBalance, CaurisManager.Balance,
                "Grant should not deduct cauris");
        }

        [Test]
        public void GrantLegendary_IncreasesCount()
        {
            InventoryManager.GrantLegendary(LegendaryIngredientType.Kankankan, 2);

            Assert.AreEqual(2, InventoryManager.GetLegendaryCount(LegendaryIngredientType.Kankankan),
                "Grant should add 2 legendary items");
        }

        // =========================
        // Get Count Tests
        // =========================

        [Test]
        public void GetPowerUpCount_ReturnsCorrectValue()
        {
            InventoryManager.GrantPowerUp(PowerUpType.Melangeur, 5);

            Assert.AreEqual(5, InventoryManager.GetPowerUpCount(PowerUpType.Melangeur),
                "GetPowerUpCount should return correct count");
        }

        // =========================
        // Integration Tests
        // =========================

        [Test]
        public void PurchaseAndConsume_FullFlow()
        {
            // Purchase 2 Oeil de Mamie (25 cauris each)
            InventoryManager.PurchasePowerUp(PowerUpType.OeilDeMamie);
            InventoryManager.PurchasePowerUp(PowerUpType.OeilDeMamie);

            Assert.AreEqual(2, InventoryManager.GetPowerUpCount(PowerUpType.OeilDeMamie),
                "Should have 2 items after purchase");
            Assert.AreEqual(500 - (25 * 2), CaurisManager.Balance,
                "Should have spent 50 cauris");

            // Consume 1
            InventoryManager.ConsumePowerUp(PowerUpType.OeilDeMamie);

            Assert.AreEqual(1, InventoryManager.GetPowerUpCount(PowerUpType.OeilDeMamie),
                "Should have 1 item after consuming");

            // Consume 1 more
            InventoryManager.ConsumePowerUp(PowerUpType.OeilDeMamie);

            Assert.AreEqual(0, InventoryManager.GetPowerUpCount(PowerUpType.OeilDeMamie),
                "Should have 0 items after consuming all");

            // Try to consume when empty
            bool success = InventoryManager.ConsumePowerUp(PowerUpType.OeilDeMamie);

            Assert.IsFalse(success, "Consume should fail when inventory is empty");
        }

        [Test]
        public void ResetToDefault_ClearsAll()
        {
            InventoryManager.GrantPowerUp(PowerUpType.PoussePousse, 5);
            InventoryManager.GrantPowerUp(PowerUpType.Melangeur, 3);
            InventoryManager.GrantLegendary(LegendaryIngredientType.Adjovan, 2);

            InventoryManager.ResetToDefault();

            Assert.AreEqual(0, InventoryManager.GetPowerUpCount(PowerUpType.PoussePousse),
                "Power-up count should be 0 after reset");
            Assert.AreEqual(0, InventoryManager.GetPowerUpCount(PowerUpType.Melangeur),
                "Power-up count should be 0 after reset");
            Assert.AreEqual(0, InventoryManager.GetLegendaryCount(LegendaryIngredientType.Adjovan),
                "Legendary count should be 0 after reset");
        }
    }
}

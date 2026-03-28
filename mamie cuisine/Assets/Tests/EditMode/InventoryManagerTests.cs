using NUnit.Framework;
using UnityEngine;
using MamieCuisine.Economy;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// Unit tests for InventoryManager.
    /// Tests power-up inventory, purchases, consumption, and grants.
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
            Assert.AreEqual(0, InventoryManager.GetPowerUpCount(PowerUpType.EventailDeMamie),
                "Initial power-up count should be 0");
            Assert.AreEqual(0, InventoryManager.GetPowerUpCount(PowerUpType.OeilDeMamie),
                "Initial power-up count should be 0");
            Assert.AreEqual(0, InventoryManager.GetPowerUpCount(PowerUpType.LoucheDeMamie),
                "Initial power-up count should be 0");
            Assert.AreEqual(0, InventoryManager.GetPowerUpCount(PowerUpType.PilonDestructeur),
                "Initial power-up count should be 0");
            Assert.AreEqual(0, InventoryManager.GetPowerUpCount(PowerUpType.CharbonArdent),
                "Initial power-up count should be 0");
        }

        // =========================
        // Purchase Tests
        // =========================

        [Test]
        public void PurchasePowerUp_SufficientCauris_AddsItem()
        {
            // Balance starts at 500 cauris, OeilDeMamie costs COST_OEIL_DE_MAMIE
            bool success = InventoryManager.PurchasePowerUp(PowerUpType.OeilDeMamie);

            Assert.IsTrue(success, "Purchase should succeed with sufficient cauris");
            Assert.AreEqual(1, InventoryManager.GetPowerUpCount(PowerUpType.OeilDeMamie),
                "Inventory should have 1 Oeil de Mamie");
            Assert.AreEqual(500 - GameConstants.COST_OEIL_DE_MAMIE, CaurisManager.Balance,
                "Cauris should be deducted");
        }

        [Test]
        public void PurchasePowerUp_InsufficientCauris_ReturnsFalse()
        {
            // Spend most cauris, leaving less than MamieAdjoua cost (800)
            CaurisManager.Spend(460, "test");  // Balance is now 40

            bool success = InventoryManager.PurchasePowerUp(PowerUpType.MamieAdjoua);

            Assert.IsFalse(success, "Purchase should fail with insufficient cauris");
            Assert.AreEqual(0, InventoryManager.GetPowerUpCount(PowerUpType.MamieAdjoua),
                "Inventory should remain at 0");
            Assert.AreEqual(40, CaurisManager.Balance, "Balance should not change");
        }

        // =========================
        // Consume Tests
        // =========================

        [Test]
        public void ConsumePowerUp_HasItem_DecreasesCount()
        {
            InventoryManager.GrantPowerUp(PowerUpType.EventailDeMamie, 2);

            bool success = InventoryManager.ConsumePowerUp(PowerUpType.EventailDeMamie);

            Assert.IsTrue(success, "Consume should succeed when item exists");
            Assert.AreEqual(1, InventoryManager.GetPowerUpCount(PowerUpType.EventailDeMamie),
                "Count should decrease by 1");
        }

        [Test]
        public void ConsumePowerUp_NoItems_ReturnsFalse()
        {
            bool success = InventoryManager.ConsumePowerUp(PowerUpType.LoucheDeMamie);

            Assert.IsFalse(success, "Consume should fail when no items exist");
            Assert.AreEqual(0, InventoryManager.GetPowerUpCount(PowerUpType.LoucheDeMamie),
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

        // =========================
        // Get Count Tests
        // =========================

        [Test]
        public void GetPowerUpCount_ReturnsCorrectValue()
        {
            InventoryManager.GrantPowerUp(PowerUpType.CharbonArdent, 5);

            Assert.AreEqual(5, InventoryManager.GetPowerUpCount(PowerUpType.CharbonArdent),
                "GetPowerUpCount should return correct count");
        }

        // =========================
        // Integration Tests
        // =========================

        [Test]
        public void PurchaseAndConsume_FullFlow()
        {
            // Purchase 2 Oeil de Mamie (COST_OEIL_DE_MAMIE cauris each)
            InventoryManager.PurchasePowerUp(PowerUpType.OeilDeMamie);
            InventoryManager.PurchasePowerUp(PowerUpType.OeilDeMamie);

            Assert.AreEqual(2, InventoryManager.GetPowerUpCount(PowerUpType.OeilDeMamie),
                "Should have 2 items after purchase");
            Assert.AreEqual(500 - (GameConstants.COST_OEIL_DE_MAMIE * 2), CaurisManager.Balance,
                "Should have spent correct cauris");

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
            InventoryManager.GrantPowerUp(PowerUpType.EventailDeMamie, 5);
            InventoryManager.GrantPowerUp(PowerUpType.LoucheDeMamie, 3);

            InventoryManager.ResetToDefault();

            Assert.AreEqual(0, InventoryManager.GetPowerUpCount(PowerUpType.EventailDeMamie),
                "Power-up count should be 0 after reset");
            Assert.AreEqual(0, InventoryManager.GetPowerUpCount(PowerUpType.LoucheDeMamie),
                "Power-up count should be 0 after reset");
        }
    }
}

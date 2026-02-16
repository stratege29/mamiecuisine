using NUnit.Framework;
using UnityEngine;
using MamieCuisine.Gameplay;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// Unit tests for PowerUpFactory, LegendaryEffectFactory, and individual power-up effects.
    /// Tests factory creation, passive/active behavior, use counts, and effect activation.
    /// </summary>
    [TestFixture]
    public class PowerUpEffectTests
    {
        // =========================
        // PowerUpFactory Tests
        // =========================

        [Test]
        public void PowerUpFactory_PoussePousse_CreatesCorrectType()
        {
            var powerUp = PowerUpFactory.Create(PowerUpType.PoussePousse);

            Assert.IsNotNull(powerUp, "Factory should create PoussePousse power-up");
            Assert.AreEqual(PowerUpType.PoussePousse, powerUp.PowerUpType,
                "Power-up type should be PoussePousse");
        }

        [Test]
        public void PowerUpFactory_None_ReturnsNull()
        {
            var powerUp = PowerUpFactory.Create(PowerUpType.None);

            Assert.IsNull(powerUp, "Factory should return null for PowerUpType.None");
        }

        // =========================
        // Power-Up Passive Tests
        // =========================

        [Test]
        public void PoussePousse_IsPassive_True()
        {
            var powerUp = PowerUpFactory.Create(PowerUpType.PoussePousse);

            Assert.IsTrue(powerUp.IsPassive, "Pousse-Pousse should be passive (auto-applied)");
        }

        [Test]
        public void AllumeFeu_IsPassive_True()
        {
            var powerUp = PowerUpFactory.Create(PowerUpType.AllumeFeu);

            Assert.IsTrue(powerUp.IsPassive, "Allume-Feu should be passive (auto-applied)");
        }

        [Test]
        public void Melangeur_IsPassive_False_OneUse()
        {
            var powerUp = PowerUpFactory.Create(PowerUpType.Melangeur);

            Assert.IsFalse(powerUp.IsPassive, "Melangeur should be active (player-triggered)");
            Assert.AreEqual(1, powerUp.RemainingUses, "Melangeur should have 1 use");
        }

        [Test]
        public void OeilDeMamie_IsPassive_False_TwoUses()
        {
            var powerUp = PowerUpFactory.Create(PowerUpType.OeilDeMamie);

            Assert.IsFalse(powerUp.IsPassive, "Oeil de Mamie should be active (player-triggered)");
            Assert.AreEqual(GameConstants.OEIL_DE_MAMIE_USES, powerUp.RemainingUses,
                "Oeil de Mamie should have 2 uses");
        }

        [Test]
        public void PanierDAvance_IsPassive_True()
        {
            var powerUp = PowerUpFactory.Create(PowerUpType.PanierDAvance);

            Assert.IsTrue(powerUp.IsPassive, "Panier d'Avance should be passive (auto-applied)");
        }

        // =========================
        // Activate Tests
        // =========================

        [Test]
        public void Melangeur_Activate_DecreasesUses()
        {
            var powerUp = PowerUpFactory.Create(PowerUpType.Melangeur);
            var context = new PowerUpContext
            {
                GridData = null,  // Minimal context for test
                FireGauge = null,
                BasketManager = null
            };

            Assert.AreEqual(1, powerUp.RemainingUses, "Should start with 1 use");

            bool success = powerUp.Activate(context);

            Assert.IsTrue(success, "First activation should succeed");
            Assert.AreEqual(0, powerUp.RemainingUses, "Should have 0 uses after activation");
        }

        [Test]
        public void Melangeur_ActivateTwice_SecondReturnsFalse()
        {
            var powerUp = PowerUpFactory.Create(PowerUpType.Melangeur);
            var context = new PowerUpContext
            {
                GridData = null,
                FireGauge = null,
                BasketManager = null
            };

            // First activation
            bool success1 = powerUp.Activate(context);
            Assert.IsTrue(success1, "First activation should succeed");

            // Second activation
            bool success2 = powerUp.Activate(context);
            Assert.IsFalse(success2, "Second activation should fail (no uses left)");
        }

        [Test]
        public void OeilDeMamie_ActivateThrice_ThirdReturnsFalse()
        {
            var powerUp = PowerUpFactory.Create(PowerUpType.OeilDeMamie);
            var context = new PowerUpContext
            {
                GridData = null,
                FireGauge = null,
                BasketManager = null
            };

            Assert.AreEqual(2, powerUp.RemainingUses, "Should start with 2 uses");

            // First activation
            bool success1 = powerUp.Activate(context);
            Assert.IsTrue(success1, "First activation should succeed");
            Assert.AreEqual(1, powerUp.RemainingUses, "Should have 1 use left");

            // Second activation
            bool success2 = powerUp.Activate(context);
            Assert.IsTrue(success2, "Second activation should succeed");
            Assert.AreEqual(0, powerUp.RemainingUses, "Should have 0 uses left");

            // Third activation
            bool success3 = powerUp.Activate(context);
            Assert.IsFalse(success3, "Third activation should fail (no uses left)");
        }

        // =========================
        // LegendaryEffectFactory Tests
        // =========================

        [Test]
        public void LegendaryFactory_Kankankan_CreatesCorrectType()
        {
            var legendary = LegendaryEffectFactory.Create(LegendaryIngredientType.Kankankan);

            Assert.IsNotNull(legendary, "Factory should create Kankankan legendary");
            Assert.AreEqual(LegendaryIngredientType.Kankankan, legendary.LegendaryType,
                "Type should be Kankankan");
        }

        [Test]
        public void LegendaryFactory_None_ReturnsNull()
        {
            var legendary = LegendaryEffectFactory.Create(LegendaryIngredientType.None);

            Assert.IsNull(legendary, "Factory should return null for LegendaryIngredientType.None");
        }
    }
}

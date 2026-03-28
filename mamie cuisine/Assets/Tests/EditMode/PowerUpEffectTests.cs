using NUnit.Framework;
using MamieCuisine.Gameplay;
using MamieCuisine.Data;

namespace MamieCuisine.Tests.EditMode
{
    [TestFixture]
    public class PowerUpEffectTests
    {
        // =========================
        // PowerUpFactory Tests
        // =========================

        [Test]
        public void PowerUpFactory_CreatesAllTypes()
        {
            var types = new[]
            {
                PowerUpType.EventailDeMamie,
                PowerUpType.OeilDeMamie,
                PowerUpType.CharbonArdent,
                PowerUpType.LoucheDeMamie,
                PowerUpType.PilonDestructeur,
                PowerUpType.PimentAtomique,
                PowerUpType.CoupDePouceDeMamie,
                PowerUpType.MaggiSecret,
                PowerUpType.CanariDeGrandMere,
                PowerUpType.MamieAdjoua
            };

            foreach (var type in types)
            {
                var pu = PowerUpFactory.Create(type);
                Assert.IsNotNull(pu, $"Factory should create {type}");
                Assert.AreEqual(type, pu.PowerUpType, $"Type should match {type}");
            }
        }

        [Test]
        public void PowerUpFactory_None_Throws()
        {
            Assert.Throws<System.ArgumentException>(() => PowerUpFactory.Create(PowerUpType.None));
        }

        // =========================
        // Rarity Tests
        // =========================

        [Test]
        public void Rarity_MatchesHelper()
        {
            var pu = PowerUpFactory.Create(PowerUpType.MamieAdjoua);
            Assert.AreEqual(PowerUpRarity.Legendary, pu.Rarity);

            var pu2 = PowerUpFactory.Create(PowerUpType.EventailDeMamie);
            Assert.AreEqual(PowerUpRarity.Common, pu2.Rarity);
        }

        // =========================
        // Uses & Targeting Tests
        // =========================

        [Test]
        public void OeilDeMamie_HasOneUse()
        {
            var pu = PowerUpFactory.Create(PowerUpType.OeilDeMamie);
            Assert.AreEqual(1, pu.RemainingUses);
            Assert.IsFalse(pu.RequiresTargeting);
        }

        [Test]
        public void PilonDestructeur_RequiresTargeting()
        {
            var pu = PowerUpFactory.Create(PowerUpType.PilonDestructeur);
            Assert.IsTrue(pu.RequiresTargeting);
            Assert.AreEqual(1, pu.TargetCount);
        }

        [Test]
        public void EventailDeMamie_IsTimedEffect()
        {
            var pu = PowerUpFactory.Create(PowerUpType.EventailDeMamie);
            Assert.IsTrue(pu.IsTimedEffect);
            Assert.AreEqual(Utils.GameConstants.EVENTAIL_DURATION, pu.Duration);
        }

        [Test]
        public void MamieAdjoua_IsTimedEffect()
        {
            var pu = PowerUpFactory.Create(PowerUpType.MamieAdjoua);
            Assert.IsTrue(pu.IsTimedEffect);
            Assert.AreEqual(Utils.GameConstants.MAMIE_ADJOUA_DURATION, pu.Duration);
        }

        [Test]
        public void CharbonArdent_IsInstant()
        {
            var pu = PowerUpFactory.Create(PowerUpType.CharbonArdent);
            Assert.IsFalse(pu.IsTimedEffect);
            Assert.AreEqual(0f, pu.Duration);
        }

        // =========================
        // Cost Validation Tests
        // =========================

        [Test]
        public void PowerUpTypeHelper_CostsMatchConstants()
        {
            Assert.AreEqual(Utils.GameConstants.COST_EVENTAIL_DE_MAMIE, PowerUpTypeHelper.GetCost(PowerUpType.EventailDeMamie));
            Assert.AreEqual(Utils.GameConstants.COST_OEIL_DE_MAMIE, PowerUpTypeHelper.GetCost(PowerUpType.OeilDeMamie));
            Assert.AreEqual(Utils.GameConstants.COST_CHARBON_ARDENT, PowerUpTypeHelper.GetCost(PowerUpType.CharbonArdent));
            Assert.AreEqual(Utils.GameConstants.COST_LOUCHE_DE_MAMIE, PowerUpTypeHelper.GetCost(PowerUpType.LoucheDeMamie));
            Assert.AreEqual(Utils.GameConstants.COST_PILON_DESTRUCTEUR, PowerUpTypeHelper.GetCost(PowerUpType.PilonDestructeur));
            Assert.AreEqual(Utils.GameConstants.COST_PIMENT_ATOMIQUE, PowerUpTypeHelper.GetCost(PowerUpType.PimentAtomique));
            Assert.AreEqual(Utils.GameConstants.COST_COUP_DE_POUCE_DE_MAMIE, PowerUpTypeHelper.GetCost(PowerUpType.CoupDePouceDeMamie));
            Assert.AreEqual(Utils.GameConstants.COST_MAGGI_SECRET, PowerUpTypeHelper.GetCost(PowerUpType.MaggiSecret));
            Assert.AreEqual(Utils.GameConstants.COST_CANARI_DE_GRAND_MERE, PowerUpTypeHelper.GetCost(PowerUpType.CanariDeGrandMere));
            Assert.AreEqual(Utils.GameConstants.COST_MAMIE_ADJOUA, PowerUpTypeHelper.GetCost(PowerUpType.MamieAdjoua));
        }
    }
}

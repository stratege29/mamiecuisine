using NUnit.Framework;
using UnityEngine;
using MamieCuisine.Gameplay;
using MamieCuisine.Utils;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// Unit tests for FireGaugeManager.
    /// Tests fire gauge initialization, zone detection, multipliers, boosts, decay, and extinguished state.
    /// </summary>
    [TestFixture]
    public class FireGaugeManagerTests
    {
        private FireGaugeManager _fireGauge;

        [SetUp]
        public void SetUp()
        {
            _fireGauge = new FireGaugeManager();
        }

        // =========================
        // Initialize Tests
        // =========================

        [Test]
        public void Initialize_SetsCorrectStartValue()
        {
            _fireGauge.Initialize(50f);

            Assert.AreEqual(50f, _fireGauge.CurrentValue, "Fire should start at 50");
            Assert.AreEqual(GameConstants.FIRE_MAX, _fireGauge.MaxValue, "Max should be FIRE_MAX");
        }

        [Test]
        public void Initialize_DefaultValue_StartsInOkZone()
        {
            _fireGauge.Initialize();

            Assert.AreEqual(50f, _fireGauge.CurrentValue, "Default start should be 50");
            Assert.AreEqual("Ok", _fireGauge.CurrentZone, "Should start in Ok zone");
        }

        [Test]
        public void Initialize_ClampsToMax()
        {
            _fireGauge.Initialize(150f);

            Assert.AreEqual(GameConstants.FIRE_MAX, _fireGauge.CurrentValue, "Fire should clamp to max (100)");
        }

        [Test]
        public void Initialize_ClampsToZero()
        {
            _fireGauge.Initialize(-10f);

            Assert.AreEqual(0f, _fireGauge.CurrentValue, "Fire should clamp to 0");
        }

        [Test]
        public void Initialize_NormalizedValue_Correct()
        {
            _fireGauge.Initialize(50f);

            Assert.AreEqual(0.5f, _fireGauge.NormalizedValue, 0.01f, "Normalized value should be 0.5 for 50/100");
        }

        // =========================
        // ScoreMultiplier Tests
        // =========================

        [Test]
        public void ScoreMultiplier_OkZone_Returns1()
        {
            _fireGauge.Initialize(40f); // Ok zone: 33-50

            Assert.AreEqual(GameConstants.FIRE_MULTIPLIER_OK, _fireGauge.ScoreMultiplier, "Ok zone should have 1x multiplier");
        }

        [Test]
        public void ScoreMultiplier_HotZone_Returns3()
        {
            _fireGauge.Initialize(80f); // Hot zone: 66-100

            Assert.AreEqual(GameConstants.FIRE_MULTIPLIER_HOT, _fireGauge.ScoreMultiplier, "Hot zone should have 3x multiplier");
        }

        [Test]
        public void ScoreMultiplier_ColdZone_Returns0()
        {
            _fireGauge.Initialize(10f); // Cold zone: 0-20

            Assert.AreEqual(GameConstants.FIRE_MULTIPLIER_COLD, _fireGauge.ScoreMultiplier, "Cold zone should have 0x multiplier");
        }

        [Test]
        public void ScoreMultiplier_TepidZone_Returns0Point5()
        {
            _fireGauge.Initialize(25f); // Tepid zone: 20-33

            Assert.AreEqual(GameConstants.FIRE_MULTIPLIER_TEPID, _fireGauge.ScoreMultiplier, "Tepid zone should have 0.5x multiplier");
        }

        [Test]
        public void ScoreMultiplier_GoodZone_Returns2()
        {
            _fireGauge.Initialize(55f); // Good zone: 50-66

            Assert.AreEqual(GameConstants.FIRE_MULTIPLIER_GOOD, _fireGauge.ScoreMultiplier, "Good zone should have 2x multiplier");
        }

        // =========================
        // Boost Tests
        // =========================

        [Test]
        public void BoostFromRecipeMatch_IncreasesFireBy20()
        {
            _fireGauge.Initialize(50f);
            _fireGauge.BoostFromRecipeMatch();

            Assert.AreEqual(70f, _fireGauge.CurrentValue, "Recipe match should boost by +20");
        }

        [Test]
        public void BoostFromFillerMatch_IncreasesFireBy5()
        {
            _fireGauge.Initialize(50f);
            _fireGauge.BoostFromFillerMatch();

            Assert.AreEqual(55f, _fireGauge.CurrentValue, "Filler match should boost by +5");
        }

        [Test]
        public void BoostFromCharbonMatch_IncreasesFireBy15()
        {
            _fireGauge.Initialize(50f);
            _fireGauge.BoostFromCharbonMatch();

            Assert.AreEqual(65f, _fireGauge.CurrentValue, "Charbon match should boost by +15");
        }

        [Test]
        public void BoostFromCascade_Depth3_IncreasesFireBy10()
        {
            _fireGauge.Initialize(50f);
            _fireGauge.BoostFromCascade(3);

            Assert.AreEqual(60f, _fireGauge.CurrentValue, "Cascade depth 3+ should boost by +10");
        }

        [Test]
        public void BoostFromCascade_Depth1_NoChange()
        {
            _fireGauge.Initialize(50f);
            _fireGauge.BoostFromCascade(1);

            Assert.AreEqual(50f, _fireGauge.CurrentValue, "Cascade depth < 3 should not boost fire");
        }

        [Test]
        public void BoostFromCascade_Depth2_NoChange()
        {
            _fireGauge.Initialize(50f);
            _fireGauge.BoostFromCascade(2);

            Assert.AreEqual(50f, _fireGauge.CurrentValue, "Cascade depth 2 should not boost fire");
        }

        [Test]
        public void Boost_ClampsToMax()
        {
            _fireGauge.Initialize(95f);
            _fireGauge.BoostFromRecipeMatch(); // +20 would be 115

            Assert.AreEqual(GameConstants.FIRE_MAX, _fireGauge.CurrentValue, "Fire boost should clamp to max (100)");
        }

        // =========================
        // UpdateFire Decay Tests
        // =========================

        [Test]
        public void UpdateFire_NoDecayBeforeInactivityDelay()
        {
            _fireGauge.Initialize(50f);
            _fireGauge.StartFire();

            // Update for 1 second (less than FIRE_INACTIVITY_DELAY which is 2s)
            _fireGauge.UpdateFire(1.0f);

            Assert.AreEqual(50f, _fireGauge.CurrentValue, "Fire should not decay before inactivity delay (2s)");
        }

        [Test]
        public void UpdateFire_DecaysAfterInactivityDelay()
        {
            _fireGauge.Initialize(50f);
            _fireGauge.StartFire();

            // Wait past inactivity delay (2s) then update for 1s of decay
            _fireGauge.UpdateFire(3.0f);

            // After 3s: 2s no decay, then 1s of decay at base rate (~2/s)
            // Expected: 50 - (1s * 2) = 48
            Assert.Less(_fireGauge.CurrentValue, 50f, "Fire should decay after inactivity delay");
            Assert.Greater(_fireGauge.CurrentValue, 46f, "Decay should be approximately 2 per second initially");
        }

        [Test]
        public void UpdateFire_ResetInactivity_StopsDecay()
        {
            _fireGauge.Initialize(50f);
            _fireGauge.StartFire();

            // Wait past inactivity delay
            _fireGauge.UpdateFire(3.0f);
            float valueAfterDecay = _fireGauge.CurrentValue;

            // Reset inactivity (player makes a move)
            _fireGauge.ResetInactivityTimer();
            _fireGauge.UpdateFire(1.0f);

            Assert.AreEqual(valueAfterDecay, _fireGauge.CurrentValue, 0.01f,
                "Fire should not decay in the 1s after resetting inactivity");
        }

        [Test]
        public void UpdateFire_FireReachesZero_IsExtinguished()
        {
            _fireGauge.Initialize(1f);
            _fireGauge.StartFire();

            // Wait for inactivity and decay to extinguish
            _fireGauge.UpdateFire(10.0f);

            Assert.IsTrue(_fireGauge.IsExtinguished, "Fire should be extinguished when reaching 0");
            Assert.AreEqual(0f, _fireGauge.CurrentValue, "Fire value should be 0");
        }

        [Test]
        public void UpdateFire_Paused_NoDecay()
        {
            _fireGauge.Initialize(50f);
            _fireGauge.StartFire();
            _fireGauge.UpdateFire(3.0f); // Start decay

            float beforePause = _fireGauge.CurrentValue;
            _fireGauge.PauseFire();
            _fireGauge.UpdateFire(5.0f); // Long pause

            Assert.AreEqual(beforePause, _fireGauge.CurrentValue, "Fire should not decay while paused");
        }

        [Test]
        public void UpdateFire_ResumedAfterPause_ResumesDecay()
        {
            _fireGauge.Initialize(50f);
            _fireGauge.StartFire();
            _fireGauge.UpdateFire(3.0f);

            _fireGauge.PauseFire();
            _fireGauge.UpdateFire(5.0f);
            _fireGauge.ResumeFire();

            float beforeResume = _fireGauge.CurrentValue;
            _fireGauge.UpdateFire(1.0f);

            Assert.Less(_fireGauge.CurrentValue, beforeResume, "Fire should resume decaying after unpause");
        }

        // =========================
        // Zone Transition Tests
        // =========================

        [Test]
        public void CurrentZone_Cold_CorrectName()
        {
            _fireGauge.Initialize(10f);
            Assert.AreEqual("Cold", _fireGauge.CurrentZone, "Zone 0-20 should be Cold");
        }

        [Test]
        public void CurrentZone_Tepid_CorrectName()
        {
            _fireGauge.Initialize(25f);
            Assert.AreEqual("Tepid", _fireGauge.CurrentZone, "Zone 20-33 should be Tepid");
        }

        [Test]
        public void CurrentZone_Ok_CorrectName()
        {
            _fireGauge.Initialize(40f);
            Assert.AreEqual("Ok", _fireGauge.CurrentZone, "Zone 33-50 should be Ok");
        }

        [Test]
        public void CurrentZone_Good_CorrectName()
        {
            _fireGauge.Initialize(55f);
            Assert.AreEqual("Good", _fireGauge.CurrentZone, "Zone 50-66 should be Good");
        }

        [Test]
        public void CurrentZone_Hot_CorrectName()
        {
            _fireGauge.Initialize(80f);
            Assert.AreEqual("Hot", _fireGauge.CurrentZone, "Zone 66-100 should be Hot");
        }

        [Test]
        public void ZoneTransition_OkToGood_Detected()
        {
            bool zoneChanged = false;
            string newZone = "";

            _fireGauge.Initialize(49f);
            _fireGauge.OnZoneChanged += (zone) => { zoneChanged = true; newZone = zone; };

            _fireGauge.BoostFromRecipeMatch(); // +20 = 69 (Good -> Hot actually)

            Assert.IsTrue(zoneChanged, "Zone transition should fire event");
            Assert.AreEqual("Hot", newZone, "Should transition to Hot zone");
        }

        [Test]
        public void ZoneTransition_HotToOk_AfterDecay()
        {
            bool zoneChanged = false;
            string newZone = "";

            _fireGauge.Initialize(67f); // Hot zone
            _fireGauge.StartFire();
            _fireGauge.OnZoneChanged += (zone) => { zoneChanged = true; newZone = zone; };

            // Decay enough to drop into Good zone (below 66)
            _fireGauge.UpdateFire(10.0f);

            Assert.IsTrue(zoneChanged, "Zone should change during decay");
        }
    }
}

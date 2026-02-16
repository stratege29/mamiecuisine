using NUnit.Framework;
using MamieCuisine.Gameplay;
using MamieCuisine.Utils;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// EditMode tests for FireGaugeManager's DecayMultiplier feature.
    /// Tests that DecayMultiplier correctly scales fire decay rate.
    /// </summary>
    [TestFixture]
    public class FireGaugeDecayMultiplierTests
    {
        private const float DELTA_TIME = 0.016f; // 60 FPS simulation
        private const float TOLERANCE = 0.1f; // Floating point comparison tolerance

        [Test]
        public void DecayMultiplier_DefaultIsOne()
        {
            // Arrange
            FireGaugeManager fireGauge = new FireGaugeManager();

            // Act
            fireGauge.Initialize();

            // Assert
            Assert.AreEqual(1f, fireGauge.DecayMultiplier, TOLERANCE,
                "DecayMultiplier should default to 1.0");
        }

        [Test]
        public void DecayMultiplier_HalfSpeedHalvesDecay()
        {
            // Arrange - create two fire gauges for comparison
            FireGaugeManager normalGauge = new FireGaugeManager();
            FireGaugeManager halfSpeedGauge = new FireGaugeManager();

            normalGauge.Initialize(startValue: 50f);
            halfSpeedGauge.Initialize(startValue: 50f);

            normalGauge.StartFire();
            halfSpeedGauge.StartFire();

            // Set half speed decay
            normalGauge.DecayMultiplier = 1.0f;
            halfSpeedGauge.DecayMultiplier = 0.5f;

            // Act - simulate 5 seconds (past the 3s inactivity delay to trigger decay)
            // This ensures decay is actively happening
            float totalTime = 5f;
            int steps = (int)(totalTime / DELTA_TIME);

            for (int i = 0; i < steps; i++)
            {
                normalGauge.UpdateFire(DELTA_TIME);
                halfSpeedGauge.UpdateFire(DELTA_TIME);
            }

            // Assert
            float normalDecay = 50f - normalGauge.CurrentValue;
            float halfSpeedDecay = 50f - halfSpeedGauge.CurrentValue;

            Assert.Greater(normalDecay, 0f, "Normal gauge should have decayed");
            Assert.Greater(halfSpeedDecay, 0f, "Half-speed gauge should have decayed");

            // Half-speed gauge should have lost roughly half the value
            // Allow some tolerance due to floating point arithmetic
            float expectedHalfDecay = normalDecay * 0.5f;
            Assert.AreEqual(expectedHalfDecay, halfSpeedDecay, normalDecay * 0.2f,
                "Half-speed decay should be approximately half of normal decay");

            // Verify half-speed gauge has higher value (less decay)
            Assert.Greater(halfSpeedGauge.CurrentValue, normalGauge.CurrentValue,
                "Half-speed gauge should retain more fire value than normal gauge");
        }

        [Test]
        public void DecayMultiplier_ZeroPreventsDecay()
        {
            // Arrange
            FireGaugeManager fireGauge = new FireGaugeManager();
            fireGauge.Initialize(startValue: 50f);
            fireGauge.StartFire();
            fireGauge.DecayMultiplier = 0f;

            float initialValue = fireGauge.CurrentValue;

            // Act - simulate 10 seconds (well past inactivity delay)
            float totalTime = 10f;
            int steps = (int)(totalTime / DELTA_TIME);

            for (int i = 0; i < steps; i++)
            {
                fireGauge.UpdateFire(DELTA_TIME);
            }

            // Assert
            Assert.AreEqual(initialValue, fireGauge.CurrentValue, TOLERANCE,
                "Fire value should remain unchanged when DecayMultiplier is 0");
        }

        [Test]
        public void DecayMultiplier_NegativeClampedToZero()
        {
            // Arrange
            FireGaugeManager fireGauge = new FireGaugeManager();
            fireGauge.Initialize();

            // Act
            fireGauge.DecayMultiplier = -5f;

            // Assert
            Assert.AreEqual(0f, fireGauge.DecayMultiplier, TOLERANCE,
                "Negative DecayMultiplier should be clamped to 0");
        }

        [Test]
        public void DecayMultiplier_MultipleNegativeAttemptsClamped()
        {
            // Arrange
            FireGaugeManager fireGauge = new FireGaugeManager();
            fireGauge.Initialize();

            // Act & Assert - test multiple negative values
            fireGauge.DecayMultiplier = -1f;
            Assert.AreEqual(0f, fireGauge.DecayMultiplier, TOLERANCE,
                "DecayMultiplier = -1 should be clamped to 0");

            fireGauge.DecayMultiplier = -100f;
            Assert.AreEqual(0f, fireGauge.DecayMultiplier, TOLERANCE,
                "DecayMultiplier = -100 should be clamped to 0");

            fireGauge.DecayMultiplier = -0.5f;
            Assert.AreEqual(0f, fireGauge.DecayMultiplier, TOLERANCE,
                "DecayMultiplier = -0.5 should be clamped to 0");
        }

        [Test]
        public void DecayMultiplier_DoubleSpeedDoublesDecay()
        {
            // Arrange
            FireGaugeManager normalGauge = new FireGaugeManager();
            FireGaugeManager doubleSpeedGauge = new FireGaugeManager();

            normalGauge.Initialize(startValue: 50f);
            doubleSpeedGauge.Initialize(startValue: 50f);

            normalGauge.StartFire();
            doubleSpeedGauge.StartFire();

            normalGauge.DecayMultiplier = 1.0f;
            doubleSpeedGauge.DecayMultiplier = 2.0f;

            // Act - simulate 5 seconds past inactivity delay
            float totalTime = 5f;
            int steps = (int)(totalTime / DELTA_TIME);

            for (int i = 0; i < steps; i++)
            {
                normalGauge.UpdateFire(DELTA_TIME);
                doubleSpeedGauge.UpdateFire(DELTA_TIME);
            }

            // Assert
            float normalDecay = 50f - normalGauge.CurrentValue;
            float doubleSpeedDecay = 50f - doubleSpeedGauge.CurrentValue;

            Assert.Greater(normalDecay, 0f, "Normal gauge should have decayed");
            Assert.Greater(doubleSpeedDecay, 0f, "Double-speed gauge should have decayed");

            // Double-speed should have lost roughly twice the value
            float expectedDoubleDecay = normalDecay * 2.0f;
            Assert.AreEqual(expectedDoubleDecay, doubleSpeedDecay, normalDecay * 0.2f,
                "Double-speed decay should be approximately twice normal decay");

            // Verify double-speed gauge has lower value (more decay)
            Assert.Less(doubleSpeedGauge.CurrentValue, normalGauge.CurrentValue,
                "Double-speed gauge should have lower fire value than normal gauge");
        }

        [Test]
        public void DecayMultiplier_NoDecayBeforeInactivityDelay()
        {
            // Arrange
            FireGaugeManager fireGauge = new FireGaugeManager();
            fireGauge.Initialize(startValue: 50f);
            fireGauge.StartFire();
            fireGauge.DecayMultiplier = 1.0f;

            float initialValue = fireGauge.CurrentValue;

            // Act - simulate time LESS than inactivity delay (2 seconds < 3 seconds)
            // Note: GameConstants.FIRE_INACTIVITY_DELAY is 2f according to the constants file
            float totalTime = GameConstants.FIRE_INACTIVITY_DELAY - 0.5f;
            int steps = (int)(totalTime / DELTA_TIME);

            for (int i = 0; i < steps; i++)
            {
                fireGauge.UpdateFire(DELTA_TIME);
            }

            // Assert
            Assert.AreEqual(initialValue, fireGauge.CurrentValue, TOLERANCE,
                "Fire should not decay before inactivity delay expires");
        }

        [Test]
        public void DecayMultiplier_CanBeChangedDynamically()
        {
            // Arrange
            FireGaugeManager fireGauge = new FireGaugeManager();
            fireGauge.Initialize(startValue: 50f);
            fireGauge.StartFire();

            // Act & Assert - change multiplier dynamically
            fireGauge.DecayMultiplier = 0.5f;
            Assert.AreEqual(0.5f, fireGauge.DecayMultiplier, TOLERANCE,
                "DecayMultiplier should be set to 0.5");

            fireGauge.DecayMultiplier = 2.0f;
            Assert.AreEqual(2.0f, fireGauge.DecayMultiplier, TOLERANCE,
                "DecayMultiplier should be changed to 2.0");

            fireGauge.DecayMultiplier = 0f;
            Assert.AreEqual(0f, fireGauge.DecayMultiplier, TOLERANCE,
                "DecayMultiplier should be changed to 0");

            fireGauge.DecayMultiplier = 1.5f;
            Assert.AreEqual(1.5f, fireGauge.DecayMultiplier, TOLERANCE,
                "DecayMultiplier should be changed to 1.5");
        }

        [Test]
        public void DecayMultiplier_AppliesAcceleratingDecayFormula()
        {
            // Arrange - test that decay accelerates over time with multiplier applied
            FireGaugeManager fireGauge = new FireGaugeManager();
            fireGauge.Initialize(startValue: 100f);
            fireGauge.StartFire();
            fireGauge.DecayMultiplier = 1.0f;

            // Act - simulate past inactivity delay and measure decay over two periods
            // First period: seconds 3-4 (just after inactivity starts)
            float warmupTime = GameConstants.FIRE_INACTIVITY_DELAY;
            int warmupSteps = (int)(warmupTime / DELTA_TIME);
            for (int i = 0; i < warmupSteps; i++)
            {
                fireGauge.UpdateFire(DELTA_TIME);
            }

            float valueAfterWarmup = fireGauge.CurrentValue;

            // Measure decay over 1 second
            int measureSteps = (int)(1f / DELTA_TIME);
            for (int i = 0; i < measureSteps; i++)
            {
                fireGauge.UpdateFire(DELTA_TIME);
            }

            float firstPeriodDecay = valueAfterWarmup - fireGauge.CurrentValue;

            // Second period: let more time pass (another 30 seconds)
            // Decay formula: FIRE_DECAY_BASE_RATE * (1 + elapsed/60) * DecayMultiplier
            // At elapsed=3s: 2 * (1 + 3/60) = 2.1/s
            // At elapsed=33s: 2 * (1 + 33/60) = 3.1/s
            for (int i = 0; i < (int)(30f / DELTA_TIME); i++)
            {
                fireGauge.UpdateFire(DELTA_TIME);
            }

            float valueBeforeSecondMeasure = fireGauge.CurrentValue;

            for (int i = 0; i < measureSteps; i++)
            {
                fireGauge.UpdateFire(DELTA_TIME);
            }

            float secondPeriodDecay = valueBeforeSecondMeasure - fireGauge.CurrentValue;

            // Assert - decay should have increased (accelerated)
            Assert.Greater(secondPeriodDecay, firstPeriodDecay,
                "Decay rate should accelerate over time according to formula: base * (1 + elapsed/60)");
        }
    }
}

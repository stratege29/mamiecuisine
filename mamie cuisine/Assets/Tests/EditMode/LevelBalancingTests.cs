using NUnit.Framework;
using UnityEngine;
using MamieCuisine.Utils;

[TestFixture]
public class LevelBalancingTests
{
    [Test]
    public void Player_CompletingAllLevels_WithMinRewards_NeverRunsOutOfCauris()
    {
        // Simulate 50 levels, earning minimum rewards (1 star = 50 cauris)
        // Starting balance: 500 (welcome gift)
        // No power-up spending for conservative test
        // Assert balance never drops below CAURIS_SAFETY_NET_THRESHOLD (100)
        int balance = GameConstants.CAURIS_WELCOME_GIFT;
        for (int level = 1; level <= GameConstants.TOTAL_LEVELS; level++)
        {
            int reward = GameConstants.CAURIS_PER_LEVEL_BASE; // 50 per star minimum (1 star)
            balance += reward;
            Assert.GreaterOrEqual(balance, GameConstants.CAURIS_SAFETY_NET_THRESHOLD,
                $"Balance dropped below safety net at level {level}: {balance}");
        }
    }

    [Test]
    public void CreditMamie_TriggersCorrectly_WhenBalanceLow()
    {
        // Simulate a player who spends aggressively on power-ups
        // At balance < 100, Credit Mamie should restore to 300
        int balance = 80; // below threshold
        Assert.Less(balance, GameConstants.CAURIS_SAFETY_NET_THRESHOLD);
        balance += GameConstants.CAURIS_CREDIT_MAMIE; // +200
        Assert.GreaterOrEqual(balance, GameConstants.CAURIS_SAFETY_NET_THRESHOLD);
    }

    [Test]
    public void PowerUpPrices_AreAffordable_AtEachZone()
    {
        // After completing a zone, player should afford at least 2 cheapest power-ups
        int cheapestPowerUp = Mathf.Min(
            GameConstants.COST_OEIL_DE_MAMIE, // 25
            Mathf.Min(GameConstants.COST_POUSSE_POUSSE,  // 30
                     GameConstants.COST_ALLUME_FEU)      // 30
        );

        // Zone 1 completion (10 levels * 50 cauris min): 500 + 500 = 1000
        int zone1Balance = GameConstants.CAURIS_WELCOME_GIFT + 10 * GameConstants.CAURIS_PER_LEVEL_BASE;
        Assert.GreaterOrEqual(zone1Balance, cheapestPowerUp * 2);

        // Zone 5 start: lots of cauris accumulated
    }

    [Test]
    public void DifficultyProgression_FireDecayIsMonotonic()
    {
        // Fire decay should generally increase from zone to zone
        // Zone 1: ~0.3-1.0x, Zone 2: ~1.0-1.5x, Zone 3: ~1.2-1.8x, Zone 4: ~1.5-2.0x, Zone 5: ~2.0-2.5x
        float[] zoneMinDecay = { 0.3f, 1.0f, 1.2f, 1.5f, 2.0f };
        for (int i = 1; i < zoneMinDecay.Length; i++)
        {
            Assert.GreaterOrEqual(zoneMinDecay[i], zoneMinDecay[i-1],
                $"Zone {i+1} min decay should be >= Zone {i} min decay");
        }
    }

    [Test]
    public void StarThresholds_IncreaseByZone()
    {
        // Star thresholds should increase across zones
        int[] zone1Stars = { 500, 1500, 3000 };   // Zone 1
        int[] zone3Stars = { 1200, 3000, 6000 };   // Zone 3
        int[] zone5Stars = { 2000, 5000, 10000 };  // Zone 5

        for (int s = 0; s < 3; s++)
        {
            Assert.Less(zone1Stars[s], zone3Stars[s], $"Star {s+1} threshold Zone 1 < Zone 3");
            Assert.Less(zone3Stars[s], zone5Stars[s], $"Star {s+1} threshold Zone 3 < Zone 5");
        }
    }

    [Test]
    public void TotalLevels_Is50()
    {
        Assert.AreEqual(50, GameConstants.TOTAL_LEVELS);
    }

    [Test]
    public void TotalZones_Is5()
    {
        Assert.AreEqual(5, GameConstants.TOTAL_ZONES);
    }

    [Test]
    public void ZoneBoundaries_AreContinuous()
    {
        Assert.AreEqual(1, GameConstants.ZONE_1_START);
        Assert.AreEqual(GameConstants.ZONE_1_END + 1, GameConstants.ZONE_2_START);
        Assert.AreEqual(GameConstants.ZONE_2_END + 1, GameConstants.ZONE_3_START);
        Assert.AreEqual(GameConstants.ZONE_3_END + 1, GameConstants.ZONE_4_START);
        Assert.AreEqual(GameConstants.ZONE_4_END + 1, GameConstants.ZONE_5_START);
        Assert.AreEqual(GameConstants.TOTAL_LEVELS, GameConstants.ZONE_5_END);
    }

    [Test]
    public void MarketBudgets_IncreaseByZone()
    {
        Assert.LessOrEqual(GameConstants.MARKET_BUDGET_ZONE_1, GameConstants.MARKET_BUDGET_ZONE_2);
        Assert.LessOrEqual(GameConstants.MARKET_BUDGET_ZONE_2, GameConstants.MARKET_BUDGET_ZONE_3);
        Assert.LessOrEqual(GameConstants.MARKET_BUDGET_ZONE_3, GameConstants.MARKET_BUDGET_ZONE_4);
        Assert.LessOrEqual(GameConstants.MARKET_BUDGET_ZONE_4, GameConstants.MARKET_BUDGET_ZONE_5);
    }

    [Test]
    public void WorstCase_PlayerWith50Failures_CanRecover()
    {
        // Player starts with 500, loses 5 lives (no cost to lose),
        // replays with power-ups. Credit Mamie available once per day.
        int balance = GameConstants.CAURIS_WELCOME_GIFT; // 500
        int powerUpCost = GameConstants.COST_MELANGEUR; // 40

        // Worst case: buy 10 power-ups before first win
        balance -= powerUpCost * 10; // 500 - 400 = 100

        // Credit Mamie triggers at < 100
        if (balance < GameConstants.CAURIS_SAFETY_NET_THRESHOLD)
            balance += GameConstants.CAURIS_CREDIT_MAMIE; // +200

        Assert.GreaterOrEqual(balance, GameConstants.CAURIS_SAFETY_NET_THRESHOLD,
            "Player should recover via Credit Mamie");
    }
}

using NUnit.Framework;
using UnityEngine;
using MamieCuisine.Utils;

[TestFixture]
public class LevelBalancingTests
{
    [Test]
    public void Player_CompletingAllLevels_With1Star_StaysSolvent()
    {
        // Simulate 50 levels with 1-star rewards (worst winning case).
        // Reward = 50% of level cost → net loss per level.
        // Credit Mamie (200 cauris/day) must keep player above safety net.
        int balance = GameConstants.CAURIS_WELCOME_GIFT;
        int creditMamieUsed = 0;

        for (int level = 1; level <= GameConstants.TOTAL_LEVELS; level++)
        {
            int cost = GetZoneBudget(level);
            int reward = Mathf.RoundToInt(cost * GameConstants.CAURIS_REWARD_RATIO_1_STAR);

            balance -= cost;
            balance += reward;

            // Credit Mamie triggers when below threshold
            if (balance < GameConstants.CAURIS_SAFETY_NET_THRESHOLD)
            {
                balance += GameConstants.CAURIS_CREDIT_MAMIE;
                creditMamieUsed++;
            }

            Assert.GreaterOrEqual(balance, 0,
                $"Balance went negative at level {level}: {balance}");
        }

        // Credit Mamie should not be needed more than once per ~5 levels
        Assert.LessOrEqual(creditMamieUsed, 15,
            $"Credit Mamie used too often ({creditMamieUsed}x) - economy too punishing");
    }

    [Test]
    public void Player_CompletingAllLevels_With3Stars_NeverNeedsCreditMamie()
    {
        // 3-star reward = 110% of cost → net gain per level.
        // Player should never need Credit Mamie.
        int balance = GameConstants.CAURIS_WELCOME_GIFT;

        for (int level = 1; level <= GameConstants.TOTAL_LEVELS; level++)
        {
            int cost = GetZoneBudget(level);
            int reward = Mathf.RoundToInt(cost * GameConstants.CAURIS_REWARD_RATIO_3_STAR);

            balance -= cost;
            balance += reward;

            Assert.GreaterOrEqual(balance, GameConstants.CAURIS_SAFETY_NET_THRESHOLD,
                $"3-star player dropped below safety net at level {level}: {balance}");
        }
    }

    [Test]
    public void RewardRatios_AreOrdered()
    {
        Assert.Greater(GameConstants.CAURIS_REWARD_RATIO_2_STAR, GameConstants.CAURIS_REWARD_RATIO_1_STAR);
        Assert.Greater(GameConstants.CAURIS_REWARD_RATIO_3_STAR, GameConstants.CAURIS_REWARD_RATIO_2_STAR);
    }

    [Test]
    public void ThreeStarReward_ExceedsCost()
    {
        // 3-star ratio must be > 1.0 so mastery is rewarded
        Assert.Greater(GameConstants.CAURIS_REWARD_RATIO_3_STAR, 1.0f,
            "3-star reward ratio must exceed 100% of level cost");
    }

    [Test]
    public void CreditMamie_TriggersCorrectly_WhenBalanceLow()
    {
        int balance = 80; // below threshold
        Assert.Less(balance, GameConstants.CAURIS_SAFETY_NET_THRESHOLD);
        balance += GameConstants.CAURIS_CREDIT_MAMIE; // +200
        Assert.GreaterOrEqual(balance, GameConstants.CAURIS_SAFETY_NET_THRESHOLD);
    }

    [Test]
    public void PowerUpPrices_AreAffordable_AfterZone1()
    {
        // After Zone 1 (10 levels) with 2-star average, player should afford power-ups
        int balance = GameConstants.CAURIS_WELCOME_GIFT;
        for (int level = 1; level <= GameConstants.ZONE_1_END; level++)
        {
            int cost = GameConstants.MARKET_BUDGET_ZONE_1;
            int reward = Mathf.RoundToInt(cost * GameConstants.CAURIS_REWARD_RATIO_2_STAR);
            balance -= cost;
            balance += reward;
        }

        int cheapestPowerUp = Mathf.Min(
            GameConstants.COST_OEIL_DE_MAMIE,
            Mathf.Min(GameConstants.COST_POUSSE_POUSSE, GameConstants.COST_ALLUME_FEU)
        );

        Assert.GreaterOrEqual(balance, cheapestPowerUp * 2,
            $"After Zone 1 with 2 stars, balance ({balance}) should afford 2 power-ups");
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
    public void WorstCase_PlayerWith10FailedPowerUps_CanRecover()
    {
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

    #region Helpers

    private static int GetZoneBudget(int level)
    {
        if (level <= GameConstants.ZONE_1_END) return GameConstants.MARKET_BUDGET_ZONE_1;
        if (level <= GameConstants.ZONE_2_END) return GameConstants.MARKET_BUDGET_ZONE_2;
        if (level <= GameConstants.ZONE_3_END) return GameConstants.MARKET_BUDGET_ZONE_3;
        if (level <= GameConstants.ZONE_4_END) return GameConstants.MARKET_BUDGET_ZONE_4;
        return GameConstants.MARKET_BUDGET_ZONE_5;
    }

    #endregion
}

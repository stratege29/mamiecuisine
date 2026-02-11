using NUnit.Framework;
using MamieCuisine.Gameplay;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// EditMode unit tests for BudgetManager.
    /// Tests countdown, cascade bonuses, and budget depletion.
    /// </summary>
    [TestFixture]
    public class BudgetManagerTests
    {
        private BudgetManager _budget;

        [SetUp]
        public void Setup()
        {
            _budget = new BudgetManager();
        }

        #region Initialization Tests

        [Test]
        public void Initialize_SetsBudget()
        {
            _budget.Initialize(100f);

            Assert.AreEqual(100f, _budget.CurrentBudget);
            Assert.AreEqual(100f, _budget.MaxBudget);
            Assert.IsFalse(_budget.IsRunning, "Should not be running initially");
        }

        [Test]
        public void Initialize_IsDepleted_False()
        {
            _budget.Initialize(100f);

            Assert.IsFalse(_budget.IsDepleted, "Should not be depleted with positive budget");
        }

        #endregion

        #region Countdown Tests

        [Test]
        public void StartCountdown_StartsRunning()
        {
            _budget.Initialize(100f);
            _budget.StartCountdown();

            Assert.IsTrue(_budget.IsRunning);
        }

        [Test]
        public void PauseCountdown_StopsRunning()
        {
            _budget.Initialize(100f);
            _budget.StartCountdown();
            _budget.PauseCountdown();

            Assert.IsFalse(_budget.IsRunning);
        }

        [Test]
        public void ResumeCountdown_StartsAgain()
        {
            _budget.Initialize(100f);
            _budget.StartCountdown();
            _budget.PauseCountdown();
            _budget.ResumeCountdown();

            Assert.IsTrue(_budget.IsRunning);
        }

        [Test]
        public void StopCountdown_StopsRunning()
        {
            _budget.Initialize(100f);
            _budget.StartCountdown();
            _budget.StopCountdown();

            Assert.IsFalse(_budget.IsRunning);
        }

        #endregion

        #region Deduction Tests

        [Test]
        public void UpdateCountdown_Deducts1PerSecond()
        {
            _budget.Initialize(100f);
            _budget.StartCountdown();

            // Simulate 1 second
            _budget.UpdateCountdown(1.0f);

            Assert.AreEqual(99f, _budget.CurrentBudget, "Should deduct 1 Cauri after 1 second");
        }

        [Test]
        public void UpdateCountdown_MultipleSeconds_DeductsCorrectly()
        {
            _budget.Initialize(100f);
            _budget.StartCountdown();

            // Simulate 5 seconds (in separate updates)
            _budget.UpdateCountdown(1.0f);
            _budget.UpdateCountdown(1.0f);
            _budget.UpdateCountdown(1.0f);
            _budget.UpdateCountdown(1.0f);
            _budget.UpdateCountdown(1.0f);

            Assert.AreEqual(95f, _budget.CurrentBudget, "Should deduct 5 Cauris after 5 seconds");
        }

        [Test]
        public void UpdateCountdown_FractionalSeconds_AccumulatesCorrectly()
        {
            _budget.Initialize(100f);
            _budget.StartCountdown();

            // Simulate frame-by-frame updates (60fps ~= 0.0167s per frame)
            for (int i = 0; i < 60; i++)
            {
                _budget.UpdateCountdown(0.0167f);
            }

            // After ~1 second worth of frames, should deduct 1 Cauri
            Assert.That(_budget.CurrentBudget, Is.EqualTo(99f).Within(0.1f));
        }

        [Test]
        public void UpdateCountdown_WhenPaused_DoesNotDeduct()
        {
            _budget.Initialize(100f);
            _budget.StartCountdown();
            _budget.PauseCountdown();

            _budget.UpdateCountdown(5.0f);

            Assert.AreEqual(100f, _budget.CurrentBudget, "Should not deduct when paused");
        }

        #endregion

        #region Depletion Tests

        [Test]
        public void UpdateCountdown_ReachingZero_SetsIsDepleted()
        {
            _budget.Initialize(2f);
            _budget.StartCountdown();

            _budget.UpdateCountdown(1.0f); // 1 Cauri left
            _budget.UpdateCountdown(1.0f); // 0 Cauris

            Assert.IsTrue(_budget.IsDepleted);
            Assert.AreEqual(0f, _budget.CurrentBudget);
        }

        [Test]
        public void UpdateCountdown_ReachingZero_StopsRunning()
        {
            _budget.Initialize(1f);
            _budget.StartCountdown();

            _budget.UpdateCountdown(1.0f); // Depletes

            Assert.IsFalse(_budget.IsRunning, "Should stop running when depleted");
        }

        [Test]
        public void UpdateCountdown_ReachingZero_FiresEvent()
        {
            bool fired = false;
            _budget.OnBudgetDepleted += () => fired = true;

            _budget.Initialize(1f);
            _budget.StartCountdown();
            _budget.UpdateCountdown(1.0f);

            Assert.IsTrue(fired, "OnBudgetDepleted should fire");
        }

        [Test]
        public void UpdateCountdown_BelowZero_ClampsAtZero()
        {
            _budget.Initialize(0.5f);
            _budget.StartCountdown();

            _budget.UpdateCountdown(2.0f); // Would go negative

            Assert.AreEqual(0f, _budget.CurrentBudget, "Should clamp at 0");
        }

        #endregion

        #region Cascade Bonus Tests

        [Test]
        public void AddCascadeBonus_x2_Adds2Seconds()
        {
            _budget.Initialize(50f);

            _budget.AddCascadeBonus(2);

            Assert.AreEqual(52f, _budget.CurrentBudget, "x2 cascade should add 2 seconds");
        }

        [Test]
        public void AddCascadeBonus_x3_Adds4Seconds()
        {
            _budget.Initialize(50f);

            _budget.AddCascadeBonus(3);

            Assert.AreEqual(54f, _budget.CurrentBudget, "x3 cascade should add 4 seconds");
        }

        [Test]
        public void AddCascadeBonus_x4_Adds6Seconds()
        {
            _budget.Initialize(50f);

            _budget.AddCascadeBonus(4);

            Assert.AreEqual(56f, _budget.CurrentBudget, "x4 cascade should add 6 seconds");
        }

        [Test]
        public void AddCascadeBonus_x5Plus_Adds8Seconds()
        {
            _budget.Initialize(50f);

            _budget.AddCascadeBonus(5);

            Assert.AreEqual(58f, _budget.CurrentBudget, "x5 cascade should add 8 seconds");

            _budget.Initialize(50f);
            _budget.AddCascadeBonus(10); // x10 should also be 8 seconds

            Assert.AreEqual(58f, _budget.CurrentBudget, "x10 cascade should also add 8 seconds");
        }

        [Test]
        public void AddCascadeBonus_x1_AddsNothing()
        {
            _budget.Initialize(50f);

            _budget.AddCascadeBonus(1);

            Assert.AreEqual(50f, _budget.CurrentBudget, "x1 should not add bonus");
        }

        [Test]
        public void AddCascadeBonus_FiresEvent()
        {
            bool fired = false;
            int bonusSeconds = 0;
            int cascadeMultiplier = 0;

            _budget.OnTimeBonus += (bonus, multiplier) =>
            {
                fired = true;
                bonusSeconds = bonus;
                cascadeMultiplier = multiplier;
            };

            _budget.Initialize(50f);
            _budget.AddCascadeBonus(3);

            Assert.IsTrue(fired);
            Assert.AreEqual(4, bonusSeconds);
            Assert.AreEqual(3, cascadeMultiplier);
        }

        [Test]
        public void AddCascadeBonus_CapsAtMaxBudget()
        {
            _budget.Initialize(100f);
            _budget.StartCountdown();
            _budget.UpdateCountdown(10f); // Down to 90

            _budget.AddCascadeBonus(20); // Try to add 8s (would be 98)

            Assert.AreEqual(98f, _budget.CurrentBudget);

            // Add more bonus (should cap at 100)
            _budget.AddCascadeBonus(20);

            Assert.AreEqual(100f, _budget.CurrentBudget, "Should cap at max budget");
        }

        #endregion

        #region Custom Time Bonus Tests

        [Test]
        public void AddTime_AddsSpecifiedAmount()
        {
            _budget.Initialize(50f);

            _budget.AddTime(10f);

            Assert.AreEqual(60f, _budget.CurrentBudget);
        }

        [Test]
        public void AddTime_CapsAtMaxBudget()
        {
            _budget.Initialize(100f);
            _budget.StartCountdown();
            _budget.UpdateCountdown(5f); // Down to 95

            _budget.AddTime(20f); // Would be 115

            Assert.AreEqual(100f, _budget.CurrentBudget, "Should cap at max");
        }

        [Test]
        public void AddTime_NegativeAmount_Ignored()
        {
            _budget.Initialize(50f);

            _budget.AddTime(-10f);

            Assert.AreEqual(50f, _budget.CurrentBudget, "Negative time should be ignored");
        }

        #endregion

        #region Budget Change Event Tests

        [Test]
        public void OnBudgetChanged_FiresOnDeduction()
        {
            bool fired = false;
            float current = 0f;
            float max = 0f;

            _budget.OnBudgetChanged += (cur, mx) =>
            {
                fired = true;
                current = cur;
                max = mx;
            };

            _budget.Initialize(100f);
            _budget.StartCountdown();
            _budget.UpdateCountdown(1.0f);

            Assert.IsTrue(fired);
            Assert.AreEqual(99f, current);
            Assert.AreEqual(100f, max);
        }

        [Test]
        public void OnBudgetChanged_FiresOnBonus()
        {
            bool fired = false;

            _budget.OnBudgetChanged += (cur, max) => fired = true;

            _budget.Initialize(50f);
            _budget.AddTime(10f);

            Assert.IsTrue(fired);
        }

        #endregion

        #region Utility Methods Tests

        [Test]
        public void GetBudgetInt_RoundsUp()
        {
            _budget.Initialize(50.3f);

            Assert.AreEqual(51, _budget.GetBudgetInt(), "Should ceil to 51");

            _budget.Initialize(50.9f);

            Assert.AreEqual(51, _budget.GetBudgetInt(), "Should ceil to 51");
        }

        [Test]
        public void GetBudgetPercent_CalculatesCorrectly()
        {
            _budget.Initialize(100f);

            Assert.AreEqual(1.0f, _budget.GetBudgetPercent(), 0.01f);

            _budget.StartCountdown();
            _budget.UpdateCountdown(50f); // Down to 50

            Assert.AreEqual(0.5f, _budget.GetBudgetPercent(), 0.01f);

            _budget.UpdateCountdown(50f); // Down to 0

            Assert.AreEqual(0.0f, _budget.GetBudgetPercent(), 0.01f);
        }

        #endregion
    }
}

using NUnit.Framework;
using MamieCuisine.Gameplay;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// EditMode unit tests for BudgetManager (move-based, Sprint 19).
    /// Tests move consumption, depletion, and bonus moves.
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
            _budget.Initialize(25f);

            Assert.AreEqual(25f, _budget.CurrentBudget);
            Assert.AreEqual(25f, _budget.MaxBudget);
            Assert.IsFalse(_budget.IsRunning, "Should not be running initially");
        }

        [Test]
        public void Initialize_RoundsFloat()
        {
            _budget.Initialize(22.7f);

            Assert.AreEqual(23f, _budget.CurrentBudget, "Should round to nearest int");
        }

        [Test]
        public void Initialize_IsDepleted_False()
        {
            _budget.Initialize(25f);

            Assert.IsFalse(_budget.IsDepleted, "Should not be depleted with positive budget");
        }

        #endregion

        #region Countdown Compat Tests

        [Test]
        public void StartCountdown_StartsRunning()
        {
            _budget.Initialize(25f);
            _budget.StartCountdown();

            Assert.IsTrue(_budget.IsRunning);
        }

        [Test]
        public void PauseCountdown_StopsRunning()
        {
            _budget.Initialize(25f);
            _budget.StartCountdown();
            _budget.PauseCountdown();

            Assert.IsFalse(_budget.IsRunning);
        }

        [Test]
        public void ResumeCountdown_StartsAgain()
        {
            _budget.Initialize(25f);
            _budget.StartCountdown();
            _budget.PauseCountdown();
            _budget.ResumeCountdown();

            Assert.IsTrue(_budget.IsRunning);
        }

        [Test]
        public void StopCountdown_StopsRunning()
        {
            _budget.Initialize(25f);
            _budget.StartCountdown();
            _budget.StopCountdown();

            Assert.IsFalse(_budget.IsRunning);
        }

        [Test]
        public void UpdateCountdown_IsNoOp()
        {
            _budget.Initialize(25f);
            _budget.StartCountdown();

            _budget.UpdateCountdown(5.0f);

            Assert.AreEqual(25f, _budget.CurrentBudget, "UpdateCountdown should be a no-op for move-based");
        }

        #endregion

        #region Move Consumption Tests

        [Test]
        public void ConsumeMove_DecrementsBy1()
        {
            _budget.Initialize(10f);
            _budget.StartCountdown();

            _budget.ConsumeMove();

            Assert.AreEqual(9f, _budget.CurrentBudget);
        }

        [Test]
        public void ConsumeMove_MultipleConsumes()
        {
            _budget.Initialize(10f);
            _budget.StartCountdown();

            _budget.ConsumeMove();
            _budget.ConsumeMove();
            _budget.ConsumeMove();

            Assert.AreEqual(7f, _budget.CurrentBudget);
        }

        [Test]
        public void ConsumeMove_WhenNotRunning_DoesNothing()
        {
            _budget.Initialize(10f);
            // Not started

            _budget.ConsumeMove();

            Assert.AreEqual(10f, _budget.CurrentBudget, "Should not consume when not running");
        }

        [Test]
        public void ConsumeMove_WhenDepleted_DoesNothing()
        {
            _budget.Initialize(1f);
            _budget.StartCountdown();

            _budget.ConsumeMove(); // Depletes to 0
            _budget.ConsumeMove(); // Should do nothing

            Assert.AreEqual(0f, _budget.CurrentBudget, "Should not go below 0");
        }

        #endregion

        #region Depletion Tests

        [Test]
        public void ConsumeMove_ReachingZero_SetsIsDepleted()
        {
            _budget.Initialize(2f);
            _budget.StartCountdown();

            _budget.ConsumeMove();
            _budget.ConsumeMove();

            Assert.IsTrue(_budget.IsDepleted);
            Assert.AreEqual(0f, _budget.CurrentBudget);
        }

        [Test]
        public void ConsumeMove_ReachingZero_StopsRunning()
        {
            _budget.Initialize(1f);
            _budget.StartCountdown();

            _budget.ConsumeMove();

            Assert.IsFalse(_budget.IsRunning, "Should stop running when depleted");
        }

        [Test]
        public void ConsumeMove_ReachingZero_FiresEvent()
        {
            bool fired = false;
            _budget.OnBudgetDepleted += () => fired = true;

            _budget.Initialize(1f);
            _budget.StartCountdown();
            _budget.ConsumeMove();

            Assert.IsTrue(fired, "OnBudgetDepleted should fire");
        }

        #endregion

        #region Cascade Bonus Tests (No-Op)

        [Test]
        public void AddCascadeBonus_IsNoOp()
        {
            _budget.Initialize(25f);

            _budget.AddCascadeBonus(3);

            Assert.AreEqual(25f, _budget.CurrentBudget, "Cascade bonus should be a no-op for move-based");
        }

        #endregion

        #region AddTime (Bonus Moves) Tests

        [Test]
        public void AddTime_AddsMoves()
        {
            _budget.Initialize(20f);
            _budget.StartCountdown();

            // Consume some moves first
            _budget.ConsumeMove();
            _budget.ConsumeMove();
            Assert.AreEqual(18f, _budget.CurrentBudget);

            _budget.AddTime(3f);

            Assert.AreEqual(20f, _budget.CurrentBudget, "Should cap at max (20)");
        }

        [Test]
        public void AddTime_CapsAtMaxBudget()
        {
            _budget.Initialize(10f);

            _budget.AddTime(5f);

            Assert.AreEqual(10f, _budget.CurrentBudget, "Should cap at max");
        }

        [Test]
        public void AddTime_NegativeAmount_Ignored()
        {
            _budget.Initialize(10f);

            _budget.AddTime(-5f);

            Assert.AreEqual(10f, _budget.CurrentBudget, "Negative moves should be ignored");
        }

        #endregion

        #region Budget Change Event Tests

        [Test]
        public void OnBudgetChanged_FiresOnConsumeMove()
        {
            bool fired = false;
            float current = 0f;
            float max = 0f;

            _budget.Initialize(10f);
            _budget.StartCountdown();

            _budget.OnBudgetChanged += (cur, mx) =>
            {
                fired = true;
                current = cur;
                max = mx;
            };

            _budget.ConsumeMove();

            Assert.IsTrue(fired);
            Assert.AreEqual(9f, current);
            Assert.AreEqual(10f, max);
        }

        [Test]
        public void OnBudgetChanged_FiresOnAddTime()
        {
            bool fired = false;

            _budget.Initialize(10f);
            _budget.StartCountdown();
            _budget.ConsumeMove(); // 9

            _budget.OnBudgetChanged += (cur, max) => fired = true;

            _budget.AddTime(1f);

            Assert.IsTrue(fired);
        }

        #endregion

        #region Utility Methods Tests

        [Test]
        public void GetBudgetInt_ReturnsRemainingMoves()
        {
            _budget.Initialize(25f);

            Assert.AreEqual(25, _budget.GetBudgetInt());

            _budget.StartCountdown();
            _budget.ConsumeMove();

            Assert.AreEqual(24, _budget.GetBudgetInt());
        }

        [Test]
        public void GetBudgetPercent_CalculatesCorrectly()
        {
            _budget.Initialize(20f);

            Assert.AreEqual(1.0f, _budget.GetBudgetPercent(), 0.01f);

            _budget.StartCountdown();
            _budget.ConsumeMove();
            _budget.ConsumeMove();
            _budget.ConsumeMove();
            _budget.ConsumeMove();
            _budget.ConsumeMove();
            _budget.ConsumeMove();
            _budget.ConsumeMove();
            _budget.ConsumeMove();
            _budget.ConsumeMove();
            _budget.ConsumeMove(); // 10 consumed, 10 remaining

            Assert.AreEqual(0.5f, _budget.GetBudgetPercent(), 0.01f);
        }

        #endregion
    }
}

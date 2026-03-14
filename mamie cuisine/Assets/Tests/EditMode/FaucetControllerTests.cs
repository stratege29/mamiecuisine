using NUnit.Framework;
using MamieCuisine.Gameplay.Beverage;

namespace MamieCuisine.Tests.EditMode
{
    public class FaucetControllerTests
    {
        private FaucetController _faucet;

        [SetUp]
        public void SetUp()
        {
            // baseSpeed=0.01, acceleration=0.001, maxSpeed=0.05
            _faucet = new FaucetController(0.01f, 0.001f, 0.05f);
        }

        [Test]
        public void Initialize_NotFrozen()
        {
            Assert.IsFalse(_faucet.IsFrozen);
        }

        [Test]
        public void GetCurrentSpeed_ReturnsBaseAtTimeZero()
        {
            float speed = _faucet.GetCurrentSpeed(0f);
            Assert.AreEqual(0.01f, speed, 0.0001f);
        }

        [Test]
        public void GetCurrentSpeed_AcceleratesOverTime()
        {
            float speed = _faucet.GetCurrentSpeed(10f);
            // 0.01 + 10 * 0.001 = 0.02
            Assert.AreEqual(0.02f, speed, 0.0001f);
        }

        [Test]
        public void GetCurrentSpeed_ClampsToMax()
        {
            float speed = _faucet.GetCurrentSpeed(1000f);
            Assert.AreEqual(0.05f, speed, 0.0001f);
        }

        [Test]
        public void Freeze_MakesFrozenTrue()
        {
            _faucet.Freeze(3f);
            Assert.IsTrue(_faucet.IsFrozen);
        }

        [Test]
        public void GetCurrentSpeed_ReturnsZeroWhenFrozen()
        {
            _faucet.Freeze(3f);
            Assert.AreEqual(0f, _faucet.GetCurrentSpeed(0f), 0.0001f);
        }

        [Test]
        public void Update_UnfreezesAfterDuration()
        {
            var liquid = new LiquidLevelManager(8);
            _faucet.Freeze(1f);
            Assert.IsTrue(_faucet.IsFrozen);

            // Simulate 1.1 seconds passing
            _faucet.Update(1.1f, 0f, liquid);
            Assert.IsFalse(_faucet.IsFrozen);
        }
    }
}

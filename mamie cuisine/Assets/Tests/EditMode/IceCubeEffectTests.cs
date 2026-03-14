using NUnit.Framework;
using MamieCuisine.Gameplay.Beverage;
using MamieCuisine.Utils;

namespace MamieCuisine.Tests.EditMode
{
    public class IceCubeEffectTests
    {
        private IceCubeEffect _effect;
        private LiquidLevelManager _liquid;
        private FaucetController _faucet;

        [SetUp]
        public void SetUp()
        {
            _effect = new IceCubeEffect();
            _liquid = new LiquidLevelManager(8);
            _faucet = new FaucetController(0.01f, 0.001f, 0.05f);
            _liquid.RaiseLevel(0.5f);
        }

        [Test]
        public void OnIceCubeMatched_LowersLiquid()
        {
            float before = _liquid.CurrentLevel;
            _effect.OnIceCubeMatched(3, _liquid, _faucet);
            Assert.AreEqual(before - GameConstants.BEVERAGE_LIQUID_DROP_ICECUBE,
                _liquid.CurrentLevel, 0.001f);
        }

        [Test]
        public void OnIceCubeMatched_Match3_DoesNotFreeze()
        {
            _effect.OnIceCubeMatched(3, _liquid, _faucet);
            Assert.IsFalse(_faucet.IsFrozen);
        }

        [Test]
        public void OnIceCubeMatched_Match4_FreezesFaucet()
        {
            _effect.OnIceCubeMatched(4, _liquid, _faucet);
            Assert.IsTrue(_faucet.IsFrozen);
        }

        [Test]
        public void OnSpecialCombo_Elan_FreezesFaucet()
        {
            _effect.OnSpecialCombo("Elan", _liquid, _faucet);
            Assert.IsTrue(_faucet.IsFrozen);
        }

        [Test]
        public void OnSpecialCombo_Explosion_LowersLiquid()
        {
            float before = _liquid.CurrentLevel;
            _effect.OnSpecialCombo("Explosion", _liquid, _faucet);
            Assert.AreEqual(before - GameConstants.BEVERAGE_LIQUID_DROP_EXPLOSION_COMBO,
                _liquid.CurrentLevel, 0.001f);
        }

        [Test]
        public void OnSpecialCombo_Tornade_FreezesFaucet()
        {
            _effect.OnSpecialCombo("Tornade", _liquid, _faucet);
            Assert.IsTrue(_faucet.IsFrozen);
        }
    }
}

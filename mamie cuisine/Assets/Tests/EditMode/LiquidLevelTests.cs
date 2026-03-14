using NUnit.Framework;
using MamieCuisine.Gameplay.Beverage;

namespace MamieCuisine.Tests.EditMode
{
    public class LiquidLevelTests
    {
        private LiquidLevelManager _liquid;

        [SetUp]
        public void SetUp()
        {
            _liquid = new LiquidLevelManager(8);
        }

        [Test]
        public void Initialize_StartsAtZero()
        {
            Assert.AreEqual(0f, _liquid.CurrentLevel, 0.001f);
            Assert.IsFalse(_liquid.IsOverflowing);
        }

        [Test]
        public void RaiseLevel_IncreasesLevel()
        {
            _liquid.RaiseLevel(0.3f);
            Assert.AreEqual(0.3f, _liquid.CurrentLevel, 0.001f);
        }

        [Test]
        public void RaiseLevel_ClampsToOne()
        {
            _liquid.RaiseLevel(1.5f);
            Assert.AreEqual(1.0f, _liquid.CurrentLevel, 0.001f);
        }

        [Test]
        public void LowerLevel_DecreasesLevel()
        {
            _liquid.RaiseLevel(0.5f);
            _liquid.LowerLevel(0.2f);
            Assert.AreEqual(0.3f, _liquid.CurrentLevel, 0.001f);
        }

        [Test]
        public void LowerLevel_ClampsToZero()
        {
            _liquid.RaiseLevel(0.1f);
            _liquid.LowerLevel(0.5f);
            Assert.AreEqual(0f, _liquid.CurrentLevel, 0.001f);
        }

        [Test]
        public void IsOverflowing_TrueAtMax()
        {
            _liquid.RaiseLevel(1.0f);
            Assert.IsTrue(_liquid.IsOverflowing);
        }

        [Test]
        public void SubmergedRowCount_ReturnsCorrectValue()
        {
            _liquid.RaiseLevel(0.5f);
            Assert.AreEqual(4, _liquid.SubmergedRowCount); // 0.5 * 8 = 4
        }

        [Test]
        public void TotalRows_ReturnsCtor()
        {
            Assert.AreEqual(8, _liquid.TotalRows);
        }
    }
}

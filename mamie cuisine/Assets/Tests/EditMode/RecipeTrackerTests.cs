using NUnit.Framework;
using MamieCuisine.Gameplay;
using MamieCuisine.Gameplay.Beverage;
using MamieCuisine.Data;

namespace MamieCuisine.Tests.EditMode
{
    public class RecipeTrackerTests
    {
        private RecipeTracker _tracker;

        [SetUp]
        public void SetUp()
        {
            _tracker = new RecipeTracker();
            _tracker.Initialize(new SO_BeverageData.BeverageIngredient[]
            {
                new() { tileType = 102, targetCount = 3, spawnWeight = 0.3f }, // BevSucre
                new() { tileType = 103, targetCount = 2, spawnWeight = 0.3f }  // BevCitron
            });
        }

        [Test]
        public void Initialize_SetsNotComplete()
        {
            Assert.IsFalse(_tracker.IsRecipeComplete);
        }

        [Test]
        public void OnIngredientMatched_IncrementsCount()
        {
            _tracker.OnIngredientMatched(TileType.BevSucre, 1);
            Assert.AreEqual(1, _tracker.GetCurrentCount(TileType.BevSucre));
        }

        [Test]
        public void OnIngredientMatched_ClampsToTarget()
        {
            _tracker.OnIngredientMatched(TileType.BevSucre, 10);
            Assert.AreEqual(3, _tracker.GetCurrentCount(TileType.BevSucre));
        }

        [Test]
        public void OnIngredientMatched_IgnoresUnknownType()
        {
            _tracker.OnIngredientMatched(TileType.BevMangue, 1);
            Assert.AreEqual(0, _tracker.GetCurrentCount(TileType.BevMangue));
        }

        [Test]
        public void GetProgress_ReturnsCorrectFraction()
        {
            _tracker.OnIngredientMatched(TileType.BevCitron, 1);
            Assert.AreEqual(0.5f, _tracker.GetProgress(TileType.BevCitron), 0.001f);
        }

        [Test]
        public void GetOverallProgress_ReturnsWeightedProgress()
        {
            // Total target = 5 (3 + 2)
            _tracker.OnIngredientMatched(TileType.BevSucre, 1);
            // 1 out of 5 total
            Assert.AreEqual(0.2f, _tracker.GetOverallProgress(), 0.001f);
        }

        [Test]
        public void IsRecipeComplete_TrueWhenAllMet()
        {
            _tracker.OnIngredientMatched(TileType.BevSucre, 3);
            Assert.IsFalse(_tracker.IsRecipeComplete);
            _tracker.OnIngredientMatched(TileType.BevCitron, 2);
            Assert.IsTrue(_tracker.IsRecipeComplete);
        }

        [Test]
        public void GetTargetCount_ReturnsConfiguredValue()
        {
            Assert.AreEqual(3, _tracker.GetTargetCount(TileType.BevSucre));
            Assert.AreEqual(2, _tracker.GetTargetCount(TileType.BevCitron));
            Assert.AreEqual(0, _tracker.GetTargetCount(TileType.None));
        }
    }
}

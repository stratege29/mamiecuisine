using NUnit.Framework;
using MamieCuisine.Gameplay;
using System.Collections.Generic;
using UnityEngine;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// EditMode unit tests for BasketManager.
    /// Tests ingredient collection, caps, and basket full conditions.
    /// </summary>
    [TestFixture]
    public class BasketManagerTests
    {
        private BasketManager _basket;

        [SetUp]
        public void Setup()
        {
            _basket = new BasketManager();
        }

        #region Basic Collection Tests

        [Test]
        public void GetCount_NewBasket_ReturnsZero()
        {
            Assert.AreEqual(0, _basket.GetCount("Tomate"), "New basket should have 0 of any ingredient");
        }

        [Test]
        public void CollectIngredient_AddsToBasket()
        {
            _basket.CollectIngredient("Tomate", 3);

            Assert.AreEqual(3, _basket.GetCount("Tomate"), "Should have 3 Tomate");
        }

        [Test]
        public void CollectIngredient_MultipleTypes_TracksIndependently()
        {
            _basket.CollectIngredient("Tomate", 2);
            _basket.CollectIngredient("Oignon", 4);
            _basket.CollectIngredient("Ail", 1);

            Assert.AreEqual(2, _basket.GetCount("Tomate"));
            Assert.AreEqual(4, _basket.GetCount("Oignon"));
            Assert.AreEqual(1, _basket.GetCount("Ail"));
        }

        [Test]
        public void GetTotalCount_SumsAllIngredients()
        {
            _basket.CollectIngredient("Tomate", 3);
            _basket.CollectIngredient("Oignon", 5);
            _basket.CollectIngredient("Ail", 2);

            Assert.AreEqual(10, _basket.GetTotalCount(), "Total should be 10");
        }

        #endregion

        #region Individual Cap Tests (8/ingredient)

        [Test]
        public void IsIngredientCapped_BelowCap_ReturnsFalse()
        {
            _basket.CollectIngredient("Tomate", 5);

            Assert.IsFalse(_basket.IsIngredientCapped("Tomate"), "5/8 should not be capped");
        }

        [Test]
        public void IsIngredientCapped_AtCap_ReturnsTrue()
        {
            _basket.CollectIngredient("Tomate", 8);

            Assert.IsTrue(_basket.IsIngredientCapped("Tomate"), "8/8 should be capped");
        }

        [Test]
        public void CollectIngredient_ExceedingCap_ClampsAt8()
        {
            _basket.CollectIngredient("Tomate", 10); // Try to add 10

            Assert.AreEqual(8, _basket.GetCount("Tomate"), "Should clamp at 8");
        }

        [Test]
        public void CollectIngredient_WhenCapped_IgnoresNewCollection()
        {
            _basket.CollectIngredient("Tomate", 8); // Cap it
            _basket.CollectIngredient("Tomate", 3); // Try to add more

            Assert.AreEqual(8, _basket.GetCount("Tomate"), "Should stay at 8");
        }

        [Test]
        public void OnIngredientCapped_Fires_WhenReachingCap()
        {
            bool fired = false;
            string cappedIngredient = null;

            _basket.OnIngredientCapped += (ingredient) =>
            {
                fired = true;
                cappedIngredient = ingredient;
            };

            _basket.CollectIngredient("Oignon", 8);

            Assert.IsTrue(fired, "Event should fire");
            Assert.AreEqual("Oignon", cappedIngredient);
        }

        #endregion

        #region Total Cap Tests (24 total)

        [Test]
        public void IsBasketFull_BelowCap_ReturnsFalse()
        {
            _basket.CollectIngredient("Tomate", 8);
            _basket.CollectIngredient("Oignon", 8);
            _basket.CollectIngredient("Ail", 7); // Total: 23

            Assert.IsFalse(_basket.IsBasketFull(), "23/24 should not be full");
        }

        [Test]
        public void IsBasketFull_AtCap_ReturnsTrue()
        {
            _basket.CollectIngredient("Tomate", 8);
            _basket.CollectIngredient("Oignon", 8);
            _basket.CollectIngredient("Ail", 8); // Total: 24

            Assert.IsTrue(_basket.IsBasketFull(), "24/24 should be full");
        }

        [Test]
        public void CollectIngredient_ExceedingTotalCap_ClampsAt24()
        {
            _basket.CollectIngredient("Tomate", 8);
            _basket.CollectIngredient("Oignon", 8);
            _basket.CollectIngredient("Ail", 10); // Try to add 10 (would be 26)

            Assert.AreEqual(24, _basket.GetTotalCount(), "Should clamp at 24");
            Assert.AreEqual(8, _basket.GetCount("Ail"), "Ail should only get 8");
        }

        [Test]
        public void CollectIngredient_WhenBasketFull_IgnoresNewCollection()
        {
            _basket.CollectIngredient("Tomate", 8);
            _basket.CollectIngredient("Oignon", 8);
            _basket.CollectIngredient("Ail", 8); // Total: 24

            _basket.CollectIngredient("Poisson", 5); // Try to add more

            Assert.AreEqual(0, _basket.GetCount("Poisson"), "Should not add Poisson");
            Assert.AreEqual(24, _basket.GetTotalCount());
        }

        [Test]
        public void OnBasketFull_Fires_WhenReaching24()
        {
            bool fired = false;

            _basket.OnBasketFull += () => fired = true;

            _basket.CollectIngredient("Tomate", 8);
            _basket.CollectIngredient("Oignon", 8);
            _basket.CollectIngredient("Ail", 8); // Total: 24

            Assert.IsTrue(fired, "OnBasketFull should fire");
        }

        #endregion

        #region Dual Cap Tests

        [Test]
        public void CollectIngredient_RespectsIndividualCap_EvenWhenTotalAvailable()
        {
            // Total is at 16, so 8 more available globally
            // But Tomate is at 8, so can't add more Tomate
            _basket.CollectIngredient("Tomate", 8);
            _basket.CollectIngredient("Oignon", 8);

            _basket.CollectIngredient("Tomate", 5); // Try to add 5 more Tomate

            Assert.AreEqual(8, _basket.GetCount("Tomate"), "Should stay at individual cap");
        }

        [Test]
        public void CollectIngredient_RespectsGlobalCap_EvenWhenIndividualAvailable()
        {
            // Basket at 22/24, Ail at 6/8
            _basket.CollectIngredient("Tomate", 8);
            _basket.CollectIngredient("Oignon", 8);
            _basket.CollectIngredient("Ail", 6);

            _basket.CollectIngredient("Ail", 5); // Try to add 5 (only 2 space left globally)

            Assert.AreEqual(8, _basket.GetCount("Ail"), "Should only add 2 (respecting global cap)");
            Assert.AreEqual(24, _basket.GetTotalCount());
        }

        #endregion

        #region Match Collection Tests

        [Test]
        public void CollectFromMatch_Match3_Adds1()
        {
            var match = new Match
            {
                Type = MatchType.Match3,
                Tiles = new List<MamieCuisine.Core.IMatchable>
                {
                    new Tile(TileType.Tomate, Vector2Int.zero),
                    new Tile(TileType.Tomate, Vector2Int.one),
                    new Tile(TileType.Tomate, new Vector2Int(2, 0))
                }
            };

            _basket.CollectFromMatch(match);

            Assert.AreEqual(1, _basket.GetCount("Tomate"), "Match3 should add 1");
        }

        [Test]
        public void CollectFromMatch_Match4_Adds2()
        {
            var match = new Match
            {
                Type = MatchType.Match4,
                Tiles = new List<MamieCuisine.Core.IMatchable>
                {
                    new Tile(TileType.Oignon, Vector2Int.zero),
                    new Tile(TileType.Oignon, Vector2Int.one),
                    new Tile(TileType.Oignon, new Vector2Int(2, 0)),
                    new Tile(TileType.Oignon, new Vector2Int(3, 0))
                }
            };

            _basket.CollectFromMatch(match);

            Assert.AreEqual(2, _basket.GetCount("Oignon"), "Match4 should add 2");
        }

        [Test]
        public void CollectFromMatch_Match5_Adds3()
        {
            var match = new Match
            {
                Type = MatchType.Match5,
                Tiles = new List<MamieCuisine.Core.IMatchable>
                {
                    new Tile(TileType.Ail, Vector2Int.zero),
                    new Tile(TileType.Ail, Vector2Int.one),
                    new Tile(TileType.Ail, new Vector2Int(2, 0)),
                    new Tile(TileType.Ail, new Vector2Int(3, 0)),
                    new Tile(TileType.Ail, new Vector2Int(4, 0))
                }
            };

            _basket.CollectFromMatch(match);

            Assert.AreEqual(3, _basket.GetCount("Ail"), "Match5 should add 3");
        }

        [Test]
        public void CollectFromMatch_MatchL_Adds2()
        {
            var match = new Match
            {
                Type = MatchType.MatchL,
                Tiles = new List<MamieCuisine.Core.IMatchable>
                {
                    new Tile(TileType.Poisson, Vector2Int.zero),
                    new Tile(TileType.Poisson, Vector2Int.one),
                    new Tile(TileType.Poisson, new Vector2Int(2, 0)),
                    new Tile(TileType.Poisson, new Vector2Int(0, 1)),
                    new Tile(TileType.Poisson, new Vector2Int(0, 2))
                }
            };

            _basket.CollectFromMatch(match);

            Assert.AreEqual(2, _basket.GetCount("Poisson"), "MatchL should add 2");
        }

        #endregion

        #region Collection Events Tests

        [Test]
        public void OnIngredientCollected_FiresOnCollection()
        {
            bool fired = false;
            string ingredient = null;
            int count = 0;
            bool capped = true;

            _basket.OnIngredientCollected += (ing, cnt, cap) =>
            {
                fired = true;
                ingredient = ing;
                count = cnt;
                capped = cap;
            };

            _basket.CollectIngredient("Viande", 3);

            Assert.IsTrue(fired);
            Assert.AreEqual("Viande", ingredient);
            Assert.AreEqual(3, count);
            Assert.IsFalse(capped, "3/8 should not be capped");
        }

        #endregion

        #region Utility Tests

        [Test]
        public void Clear_ResetsBasket()
        {
            _basket.CollectIngredient("Tomate", 5);
            _basket.CollectIngredient("Oignon", 3);

            _basket.Clear();

            Assert.AreEqual(0, _basket.GetTotalCount());
            Assert.AreEqual(0, _basket.GetCount("Tomate"));
            Assert.AreEqual(0, _basket.GetCount("Oignon"));
        }

        [Test]
        public void GetAllCounts_ReturnsAllIngredients()
        {
            _basket.CollectIngredient("Tomate", 3);
            _basket.CollectIngredient("Oignon", 5);

            var counts = _basket.GetAllCounts();

            Assert.AreEqual(2, counts.Count);
            Assert.AreEqual(3, counts["Tomate"]);
            Assert.AreEqual(5, counts["Oignon"]);
        }

        [Test]
        public void GetCollectedIngredients_ReturnsIngredientNames()
        {
            _basket.CollectIngredient("Tomate", 2);
            _basket.CollectIngredient("Ail", 4);

            var ingredients = _basket.GetCollectedIngredients();

            Assert.AreEqual(2, ingredients.Count);
            Assert.Contains("Tomate", ingredients);
            Assert.Contains("Ail", ingredients);
        }

        #endregion
    }
}

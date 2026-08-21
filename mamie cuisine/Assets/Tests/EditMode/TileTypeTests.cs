using NUnit.Framework;
using UnityEngine;
using MamieCuisine.Gameplay;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// EditMode unit tests for TileType enum and TileTypeHelper static utility class.
    /// Tests classification, conversion, randomization, and color mapping.
    /// </summary>
    [TestFixture]
    public class TileTypeTests
    {
        #region TileType Enum Tests

        [Test]
        public void TileType_IngredientValues_AreInRange1To7()
        {
            Assert.AreEqual(1, (int)TileType.Tomate);
            Assert.AreEqual(2, (int)TileType.Oignon);
            Assert.AreEqual(3, (int)TileType.Ail);
            Assert.AreEqual(4, (int)TileType.Poisson);
            Assert.AreEqual(5, (int)TileType.Viande);
            Assert.AreEqual(6, (int)TileType.BananePlantain);
            Assert.AreEqual(7, (int)TileType.Attieke);
        }

        [Test]
        public void TileType_FillerValues_AreInRange10To14()
        {
            Assert.AreEqual(10, (int)TileType.Charbon);
            Assert.AreEqual(11, (int)TileType.Maggi);
            Assert.AreEqual(12, (int)TileType.Piment);
            Assert.AreEqual(13, (int)TileType.Eau);
            Assert.AreEqual(14, (int)TileType.Ustensile);
        }

        [Test]
        public void TileType_SpecialValues_AreInRange20To22()
        {
            Assert.AreEqual(20, (int)TileType.Elan);
            Assert.AreEqual(21, (int)TileType.Tornade);
            Assert.AreEqual(22, (int)TileType.Explosion);
        }

        #endregion

        #region Display Name Tests

        [Test]
        public void ToDisplayName_AllIngredients_ReturnsCorrectNames()
        {
            Assert.AreEqual("Tomate", TileTypeHelper.ToDisplayName(TileType.Tomate));
            Assert.AreEqual("Oignon", TileTypeHelper.ToDisplayName(TileType.Oignon));
            Assert.AreEqual("Ail", TileTypeHelper.ToDisplayName(TileType.Ail));
            Assert.AreEqual("Poisson", TileTypeHelper.ToDisplayName(TileType.Poisson));
            Assert.AreEqual("Viande", TileTypeHelper.ToDisplayName(TileType.Viande));
            Assert.AreEqual("BananePlantain", TileTypeHelper.ToDisplayName(TileType.BananePlantain));
            Assert.AreEqual("Attieke", TileTypeHelper.ToDisplayName(TileType.Attieke));
        }

        [Test]
        public void ToDisplayName_AllFillers_ReturnsCorrectNames()
        {
            Assert.AreEqual("Charbon", TileTypeHelper.ToDisplayName(TileType.Charbon));
            Assert.AreEqual("Maggi", TileTypeHelper.ToDisplayName(TileType.Maggi));
            Assert.AreEqual("Piment", TileTypeHelper.ToDisplayName(TileType.Piment));
            Assert.AreEqual("Eau", TileTypeHelper.ToDisplayName(TileType.Eau));
            Assert.AreEqual("Ustensile", TileTypeHelper.ToDisplayName(TileType.Ustensile));
        }

        [Test]
        public void ToDisplayName_AllSpecials_ReturnsCorrectNames()
        {
            Assert.AreEqual("Elan", TileTypeHelper.ToDisplayName(TileType.Elan));
            Assert.AreEqual("Tornade", TileTypeHelper.ToDisplayName(TileType.Tornade));
            Assert.AreEqual("Explosion", TileTypeHelper.ToDisplayName(TileType.Explosion));
        }

        [Test]
        public void ToDisplayName_None_ReturnsNone()
        {
            Assert.AreEqual("None", TileTypeHelper.ToDisplayName(TileType.None));
        }

        #endregion

        #region Classification Tests

        [Test]
        public void IsIngredient_AllIngredients_ReturnsTrue()
        {
            // Ail was retired from the ingredient list; Piment was promoted to
            // ingredient (it is no longer a filler).
            Assert.IsTrue(TileTypeHelper.IsIngredient(TileType.Tomate));
            Assert.IsTrue(TileTypeHelper.IsIngredient(TileType.Oignon));
            Assert.IsTrue(TileTypeHelper.IsIngredient(TileType.Piment));
            Assert.IsTrue(TileTypeHelper.IsIngredient(TileType.Poisson));
            Assert.IsTrue(TileTypeHelper.IsIngredient(TileType.Viande));
            Assert.IsTrue(TileTypeHelper.IsIngredient(TileType.BananePlantain));
            Assert.IsTrue(TileTypeHelper.IsIngredient(TileType.Attieke));
            Assert.IsFalse(TileTypeHelper.IsIngredient(TileType.Ail),
                "Ail is retired: neither ingredient nor filler");
        }

        [Test]
        public void IsIngredient_NonIngredients_ReturnsFalse()
        {
            Assert.IsFalse(TileTypeHelper.IsIngredient(TileType.None));
            Assert.IsFalse(TileTypeHelper.IsIngredient(TileType.Charbon));
            Assert.IsFalse(TileTypeHelper.IsIngredient(TileType.Elan));
        }

        [Test]
        public void IsFiller_AllFillers_ReturnsTrue()
        {
            Assert.IsTrue(TileTypeHelper.IsFiller(TileType.Charbon));
            Assert.IsTrue(TileTypeHelper.IsFiller(TileType.Maggi));
            Assert.IsTrue(TileTypeHelper.IsFiller(TileType.Eau));
            Assert.IsTrue(TileTypeHelper.IsFiller(TileType.Ustensile));
            Assert.IsFalse(TileTypeHelper.IsFiller(TileType.Piment),
                "Piment was promoted to a full ingredient");
        }

        [Test]
        public void IsFiller_NonFillers_ReturnsFalse()
        {
            Assert.IsFalse(TileTypeHelper.IsFiller(TileType.None));
            Assert.IsFalse(TileTypeHelper.IsFiller(TileType.Tomate));
            Assert.IsFalse(TileTypeHelper.IsFiller(TileType.Elan));
        }

        [Test]
        public void IsSpecial_AllSpecials_ReturnsTrue()
        {
            Assert.IsTrue(TileTypeHelper.IsSpecial(TileType.Elan));
            Assert.IsTrue(TileTypeHelper.IsSpecial(TileType.Tornade));
            Assert.IsTrue(TileTypeHelper.IsSpecial(TileType.Explosion));
        }

        [Test]
        public void IsSpecial_NonSpecials_ReturnsFalse()
        {
            Assert.IsFalse(TileTypeHelper.IsSpecial(TileType.None));
            Assert.IsFalse(TileTypeHelper.IsSpecial(TileType.Tomate));
            Assert.IsFalse(TileTypeHelper.IsSpecial(TileType.Charbon));
        }

        #endregion

        #region FromName Tests

        [Test]
        public void FromName_ValidNames_ReturnsCorrectType()
        {
            Assert.AreEqual(TileType.Tomate, TileTypeHelper.FromName("Tomate"));
            Assert.AreEqual(TileType.Charbon, TileTypeHelper.FromName("Charbon"));
            Assert.AreEqual(TileType.Elan, TileTypeHelper.FromName("Elan"));
        }

        [Test]
        public void FromName_InvalidName_ReturnsNone()
        {
            Assert.AreEqual(TileType.None, TileTypeHelper.FromName("InvalidName"));
            Assert.AreEqual(TileType.None, TileTypeHelper.FromName(""));
        }

        [Test]
        public void FromName_Null_ReturnsNone()
        {
            Assert.AreEqual(TileType.None, TileTypeHelper.FromName(null));
        }

        #endregion

        #region Random Ingredient Tests

        [Test]
        public void GetRandomIngredient_MaxTypes3_ReturnsOnlyFirstThree()
        {
            var types = new System.Collections.Generic.HashSet<TileType>();
            for (int i = 0; i < 50; i++)
            {
                var type = TileTypeHelper.GetRandomIngredient(3);
                types.Add(type);
                Assert.IsTrue(type == TileType.Tomate || type == TileType.Oignon || type == TileType.Poisson,
                    $"With maxTypes=3, should only get Tomate/Oignon/Poisson (first three ingredients), got {type}");
            }
            Assert.GreaterOrEqual(types.Count, 2, "Should produce variety in 50 attempts");
        }

        [Test]
        public void GetRandomIngredient_MaxTypes7_CanReturnAllIngredients()
        {
            var types = new System.Collections.Generic.HashSet<TileType>();
            for (int i = 0; i < 200; i++)
            {
                var type = TileTypeHelper.GetRandomIngredient(7);
                types.Add(type);
                Assert.IsTrue(TileTypeHelper.IsIngredient(type),
                    $"Should only return ingredients, got {type}");
            }
            Assert.GreaterOrEqual(types.Count, 5,
                "Should produce good variety with 7 types in 200 attempts");
        }

        [Test]
        public void GetRandomIngredient_ClampsBounds()
        {
            // Too low
            var type1 = TileTypeHelper.GetRandomIngredient(0);
            Assert.AreEqual(TileType.Tomate, type1, "maxTypes=0 should clamp to 1 (Tomate only)");

            // Too high
            var type2 = TileTypeHelper.GetRandomIngredient(100);
            Assert.IsTrue(TileTypeHelper.IsIngredient(type2), "maxTypes=100 should clamp to 7");
        }

        #endregion

        #region GetIngredientByIndex Tests

        [Test]
        public void GetIngredientByIndex_ValidIndices_ReturnsCorrectTypes()
        {
            // Current canonical order (Ail retired): Tomate, Oignon, Poisson,
            // Viande, BananePlantain, Attieke, Poulet, …
            Assert.AreEqual(TileType.Tomate, TileTypeHelper.GetIngredientByIndex(0));
            Assert.AreEqual(TileType.Oignon, TileTypeHelper.GetIngredientByIndex(1));
            Assert.AreEqual(TileType.Poisson, TileTypeHelper.GetIngredientByIndex(2));
            Assert.AreEqual(TileType.Viande, TileTypeHelper.GetIngredientByIndex(3));
            Assert.AreEqual(TileType.BananePlantain, TileTypeHelper.GetIngredientByIndex(4));
            Assert.AreEqual(TileType.Attieke, TileTypeHelper.GetIngredientByIndex(5));
            Assert.AreEqual(TileType.Poulet, TileTypeHelper.GetIngredientByIndex(6));
        }

        [Test]
        public void GetIngredientByIndex_OutOfBounds_ClampsSafely()
        {
            var type1 = TileTypeHelper.GetIngredientByIndex(-1);
            Assert.AreEqual(TileType.Tomate, type1, "Negative index should clamp to 0 (Tomate)");

            var type2 = TileTypeHelper.GetIngredientByIndex(100);
            Assert.AreEqual(TileTypeHelper.GetIngredientByIndex(TileTypeHelper.IngredientCount - 1), type2,
                "Large index should clamp to the last ingredient");
        }

        #endregion

        #region IngredientCount Tests

        [Test]
        public void IngredientCount_MatchesCanonicalList()
        {
            // 32 since the Sprint 13 + "new ingredients" expansions (Ail,
            // Epices, Huile and Sauce retired; Piment promoted from filler).
            Assert.AreEqual(32, TileTypeHelper.IngredientCount,
                "Update this pin when the canonical ingredient list changes");
        }

        #endregion

        #region Color Tests

        [Test]
        public void GetColorForType_AllIngredients_ReturnsNonGray()
        {
            TileType[] ingredients = {
                TileType.Tomate, TileType.Oignon, TileType.Ail, TileType.Poisson,
                TileType.Viande, TileType.BananePlantain, TileType.Attieke
            };

            foreach (var type in ingredients)
            {
                var color = TileTypeHelper.GetColorForType(type);
                Assert.AreNotEqual(Color.gray, color, $"{type} should have non-gray color");
                Assert.AreNotEqual(Color.clear, color, $"{type} should have non-clear color");
            }
        }

        [Test]
        public void GetColorForType_AllFillers_ReturnsNonGray()
        {
            TileType[] fillers = {
                TileType.Charbon, TileType.Maggi, TileType.Piment,
                TileType.Eau, TileType.Ustensile
            };

            foreach (var type in fillers)
            {
                var color = TileTypeHelper.GetColorForType(type);
                Assert.AreNotEqual(Color.gray, color, $"{type} should have non-gray color");
            }
        }

        [Test]
        public void GetColorForType_AllSpecials_ReturnsNonGray()
        {
            TileType[] specials = { TileType.Elan, TileType.Tornade, TileType.Explosion };

            foreach (var type in specials)
            {
                var color = TileTypeHelper.GetColorForType(type);
                Assert.AreNotEqual(Color.gray, color, $"{type} should have non-gray color");
            }
        }

        [Test]
        public void GetColorForType_InvalidType_ReturnsGray()
        {
            var color = TileTypeHelper.GetColorForType(TileType.None);
            Assert.AreEqual(Color.gray, color, "None should return gray");
        }

        [Test]
        public void GetColorForType_UniqueColors_ForDifferentIngredients()
        {
            var tomateColor = TileTypeHelper.GetColorForType(TileType.Tomate);
            var oignonColor = TileTypeHelper.GetColorForType(TileType.Oignon);
            var ailColor = TileTypeHelper.GetColorForType(TileType.Ail);

            Assert.AreNotEqual(tomateColor, oignonColor, "Tomate and Oignon should have different colors");
            Assert.AreNotEqual(oignonColor, ailColor, "Oignon and Ail should have different colors");
            Assert.AreNotEqual(tomateColor, ailColor, "Tomate and Ail should have different colors");
        }

        #endregion
    }
}

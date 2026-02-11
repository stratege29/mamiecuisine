using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Utils;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// EditMode unit tests for utility extension methods.
    /// Tests collection utilities, vector conversions, float remapping, and color manipulation.
    /// </summary>
    [TestFixture]
    public class ExtensionsTests
    {
        #region IList Extensions - Shuffle

        [Test]
        public void Shuffle_ProducesPermutation_SameLength()
        {
            // Arrange
            var list = new List<int> { 1, 2, 3, 4, 5 };
            int originalCount = list.Count;

            // Act
            list.Shuffle();

            // Assert
            Assert.AreEqual(originalCount, list.Count,
                "Shuffled list should have the same length as original.");
        }

        [Test]
        public void Shuffle_ContainsSameElements()
        {
            // Arrange
            var list = new List<int> { 1, 2, 3, 4, 5 };
            var original = new List<int>(list);

            // Act
            list.Shuffle();

            // Assert
            foreach (var item in original)
            {
                Assert.Contains(item, list,
                    $"Shuffled list should still contain element {item}.");
            }
        }

        [Test]
        public void Shuffle_EmptyList_DoesNotThrow()
        {
            // Arrange
            var list = new List<int>();

            // Act & Assert
            Assert.DoesNotThrow(() => list.Shuffle(),
                "Shuffling an empty list should not throw.");
        }

        [Test]
        public void Shuffle_SingleElement_RemainsUnchanged()
        {
            // Arrange
            var list = new List<int> { 42 };

            // Act
            list.Shuffle();

            // Assert
            Assert.AreEqual(1, list.Count);
            Assert.AreEqual(42, list[0],
                "Single-element list should remain unchanged after shuffle.");
        }

        #endregion

        #region IList Extensions - GetRandom

        [Test]
        public void GetRandom_ReturnsElementFromList()
        {
            // Arrange
            var list = new List<int> { 1, 2, 3, 4, 5 };

            // Act
            int result = list.GetRandom();

            // Assert
            Assert.Contains(result, list,
                "GetRandom should return an element from the list.");
        }

        [Test]
        public void GetRandom_EmptyList_ReturnsDefault()
        {
            // Arrange
            var list = new List<int>();

            // Act
            int result = list.GetRandom();

            // Assert
            Assert.AreEqual(default(int), result,
                "GetRandom on empty list should return default value.");
        }

        [Test]
        public void GetRandom_NullList_ReturnsDefault()
        {
            // Arrange
            List<int> list = null;

            // Act
            int result = list.GetRandom();

            // Assert
            Assert.AreEqual(default(int), result,
                "GetRandom on null list should return default value.");
        }

        [Test]
        public void GetRandom_SingleElement_ReturnsThatElement()
        {
            // Arrange
            var list = new List<string> { "OnlyOne" };

            // Act
            string result = list.GetRandom();

            // Assert
            Assert.AreEqual("OnlyOne", result,
                "GetRandom on single-element list should return that element.");
        }

        #endregion

        #region IList Extensions - GetRandomExcluding

        [Test]
        public void GetRandomExcluding_ReturnsElementNotEqualToExcluded()
        {
            // Arrange
            var list = new List<int> { 1, 2, 3, 4, 5 };

            // Act
            int result = list.GetRandomExcluding(1);

            // Assert
            Assert.AreNotEqual(1, result,
                "GetRandomExcluding should not return the excluded value.");
            Assert.Contains(result, list,
                "Result should still be from the original list.");
        }

        [Test]
        public void GetRandomExcluding_AllElementsMatch_FallsBackToGetRandom()
        {
            // Arrange
            var list = new List<int> { 1, 1, 1 };

            // Act
            int result = list.GetRandomExcluding(1);

            // Assert
            Assert.AreEqual(1, result,
                "When all elements match the excluded value, should fall back to GetRandom.");
        }

        [Test]
        public void GetRandomExcluding_EmptyList_ReturnsDefault()
        {
            // Arrange
            var list = new List<int>();

            // Act
            int result = list.GetRandomExcluding(5);

            // Assert
            Assert.AreEqual(default(int), result,
                "GetRandomExcluding on empty list should return default value.");
        }

        [Test]
        public void GetRandomExcluding_SingleElement_ReturnsThatElement()
        {
            // Arrange
            var list = new List<int> { 42 };

            // Act
            int result = list.GetRandomExcluding(99);

            // Assert
            Assert.AreEqual(42, result,
                "Single-element list should return that element even when trying to exclude a different value.");
        }

        [Test]
        public void GetRandomExcluding_NullList_ReturnsDefault()
        {
            // Arrange
            List<int> list = null;

            // Act
            int result = list.GetRandomExcluding(5);

            // Assert
            Assert.AreEqual(default(int), result,
                "GetRandomExcluding on null list should return default value.");
        }

        #endregion

        #region Vector Extensions - ToGridPosition (Vector2)

        [Test]
        public void ToGridPosition_Vector2_ConvertsCorrectly()
        {
            // Arrange
            Vector2 worldPos = new Vector2(2.5f, 3.5f);
            Vector2 gridOrigin = new Vector2(0f, 0f);
            float cellSize = 1f;

            // Act
            Vector2Int gridPos = worldPos.ToGridPosition(gridOrigin, cellSize);

            // Assert
            Assert.AreEqual(2, gridPos.x, "Column should be 2 (floor of 2.5).");
            Assert.AreEqual(3, gridPos.y, "Row should be 3 (floor of 3.5).");
        }

        [Test]
        public void ToGridPosition_Vector2_WithOffset_ConvertsCorrectly()
        {
            // Arrange
            Vector2 worldPos = new Vector2(5f, 7f);
            Vector2 gridOrigin = new Vector2(2f, 3f);
            float cellSize = 2f;

            // Act
            Vector2Int gridPos = worldPos.ToGridPosition(gridOrigin, cellSize);

            // Assert
            Assert.AreEqual(1, gridPos.x, "Column should be 1: (5-2)/2 = 1.5 -> floor = 1.");
            Assert.AreEqual(2, gridPos.y, "Row should be 2: (7-3)/2 = 2.0 -> floor = 2.");
        }

        [Test]
        public void ToGridPosition_Vector2_NegativePosition_HandlesCorrectly()
        {
            // Arrange
            Vector2 worldPos = new Vector2(-1f, -1f);
            Vector2 gridOrigin = new Vector2(0f, 0f);
            float cellSize = 1f;

            // Act
            Vector2Int gridPos = worldPos.ToGridPosition(gridOrigin, cellSize);

            // Assert
            Assert.AreEqual(-1, gridPos.x, "Negative world X should produce negative column.");
            Assert.AreEqual(-1, gridPos.y, "Negative world Y should produce negative row.");
        }

        #endregion

        #region Vector Extensions - ToGridPosition (Vector3)

        [Test]
        public void ToGridPosition_Vector3_ConvertsCorrectly()
        {
            // Arrange
            Vector3 worldPos = new Vector3(4f, 6f, 100f); // Z is ignored
            Vector2 gridOrigin = new Vector2(0f, 0f);
            float cellSize = 2f;

            // Act
            Vector2Int gridPos = worldPos.ToGridPosition(gridOrigin, cellSize);

            // Assert
            Assert.AreEqual(2, gridPos.x, "Column should be 2: (4-0)/2 = 2.");
            Assert.AreEqual(3, gridPos.y, "Row should be 3: (6-0)/2 = 3.");
        }

        #endregion

        #region Vector Extensions - ToWorldPosition

        [Test]
        public void ToWorldPosition_ConvertsCorrectly()
        {
            // Arrange
            Vector2Int gridPos = new Vector2Int(2, 3);
            Vector2 gridOrigin = new Vector2(0f, 0f);
            float cellSize = 1f;

            // Act
            Vector2 worldPos = gridPos.ToWorldPosition(gridOrigin, cellSize);

            // Assert
            Assert.AreEqual(2.5f, worldPos.x, "World X should be 0 + (2 + 0.5) * 1 = 2.5.");
            Assert.AreEqual(3.5f, worldPos.y, "World Y should be 0 + (3 + 0.5) * 1 = 3.5.");
        }

        [Test]
        public void ToWorldPosition_WithOffset_ConvertsCorrectly()
        {
            // Arrange
            Vector2Int gridPos = new Vector2Int(1, 2);
            Vector2 gridOrigin = new Vector2(5f, 10f);
            float cellSize = 2f;

            // Act
            Vector2 worldPos = gridPos.ToWorldPosition(gridOrigin, cellSize);

            // Assert
            Assert.AreEqual(8f, worldPos.x, "World X should be 5 + (1 + 0.5) * 2 = 8.");
            Assert.AreEqual(15f, worldPos.y, "World Y should be 10 + (2 + 0.5) * 2 = 15.");
        }

        [Test]
        public void ToWorldPosition_AndBack_IsInverse()
        {
            // Arrange
            Vector2Int originalGrid = new Vector2Int(3, 5);
            Vector2 gridOrigin = new Vector2(0f, 0f);
            float cellSize = 1f;

            // Act
            Vector2 worldPos = originalGrid.ToWorldPosition(gridOrigin, cellSize);
            Vector2Int backToGrid = worldPos.ToGridPosition(gridOrigin, cellSize);

            // Assert
            Assert.AreEqual(originalGrid, backToGrid,
                "Converting to world and back to grid should return the original grid position.");
        }

        #endregion

        #region Vector Extensions - ToVector2XY and ToVector3

        [Test]
        public void ToVector2XY_ConvertsCorrectly()
        {
            // Arrange
            Vector3 v3 = new Vector3(1.5f, 2.5f, 3.5f);

            // Act
            Vector2 v2 = v3.ToVector2XY();

            // Assert
            Assert.AreEqual(1.5f, v2.x, "X component should be preserved.");
            Assert.AreEqual(2.5f, v2.y, "Y component should be preserved.");
        }

        [Test]
        public void ToVector3_DefaultZ_ConvertsCorrectly()
        {
            // Arrange
            Vector2 v2 = new Vector2(4.5f, 5.5f);

            // Act
            Vector3 v3 = v2.ToVector3();

            // Assert
            Assert.AreEqual(4.5f, v3.x, "X component should be preserved.");
            Assert.AreEqual(5.5f, v3.y, "Y component should be preserved.");
            Assert.AreEqual(0f, v3.z, "Z component should default to 0.");
        }

        [Test]
        public void ToVector3_CustomZ_ConvertsCorrectly()
        {
            // Arrange
            Vector2 v2 = new Vector2(1f, 2f);

            // Act
            Vector3 v3 = v2.ToVector3(10f);

            // Assert
            Assert.AreEqual(1f, v3.x, "X component should be preserved.");
            Assert.AreEqual(2f, v3.y, "Y component should be preserved.");
            Assert.AreEqual(10f, v3.z, "Z component should be the specified value.");
        }

        #endregion

        #region Float Extensions - Remap

        [Test]
        public void Remap_MidpointValue_RemapsCorrectly()
        {
            // Arrange
            float value = 0.5f;

            // Act
            float result = value.Remap(0f, 1f, 0f, 100f);

            // Assert
            Assert.AreEqual(50f, result, "0.5 remapped from [0,1] to [0,100] should be 50.");
        }

        [Test]
        public void Remap_MinValue_RemapsToMin()
        {
            // Arrange
            float value = 0f;

            // Act
            float result = value.Remap(0f, 1f, 10f, 20f);

            // Assert
            Assert.AreEqual(10f, result, "Min source value should remap to min target value.");
        }

        [Test]
        public void Remap_MaxValue_RemapsToMax()
        {
            // Arrange
            float value = 1f;

            // Act
            float result = value.Remap(0f, 1f, 10f, 20f);

            // Assert
            Assert.AreEqual(20f, result, "Max source value should remap to max target value.");
        }

        [Test]
        public void Remap_OutsideRange_RemapsCorrectly()
        {
            // Arrange
            float value = 2f; // Outside [0,1] range

            // Act
            float result = value.Remap(0f, 1f, 0f, 100f);

            // Assert
            Assert.AreEqual(200f, result, "Value outside source range should extrapolate correctly.");
        }

        [Test]
        public void Remap_EqualFromRange_ReturnsToMin()
        {
            // Arrange
            float value = 5f;

            // Act
            float result = value.Remap(5f, 5f, 0f, 100f);

            // Assert
            Assert.AreEqual(0f, result, "When fromMin equals fromMax, should return toMin.");
        }

        [Test]
        public void Remap_NegativeRanges_RemapsCorrectly()
        {
            // Arrange
            float value = -5f;

            // Act
            float result = value.Remap(-10f, 0f, 0f, 100f);

            // Assert
            Assert.AreEqual(50f, result, "-5 remapped from [-10,0] to [0,100] should be 50.");
        }

        #endregion

        #region Float Extensions - RemapClamped

        [Test]
        public void RemapClamped_WithinRange_RemapsNormally()
        {
            // Arrange
            float value = 0.5f;

            // Act
            float result = value.RemapClamped(0f, 1f, 0f, 100f);

            // Assert
            Assert.AreEqual(50f, result, "Value within range should remap normally.");
        }

        [Test]
        public void RemapClamped_AboveRange_ClampsToMax()
        {
            // Arrange
            float value = 2f; // Above [0,1]

            // Act
            float result = value.RemapClamped(0f, 1f, 0f, 100f);

            // Assert
            Assert.AreEqual(100f, result, "Value above range should clamp to target max.");
        }

        [Test]
        public void RemapClamped_BelowRange_ClampsToMin()
        {
            // Arrange
            float value = -1f; // Below [0,1]

            // Act
            float result = value.RemapClamped(0f, 1f, 0f, 100f);

            // Assert
            Assert.AreEqual(0f, result, "Value below range should clamp to target min.");
        }

        [Test]
        public void RemapClamped_InvertedTargetRange_ClampsCorrectly()
        {
            // Arrange
            float value = 2f;

            // Act
            float result = value.RemapClamped(0f, 1f, 100f, 0f);

            // Assert
            Assert.AreEqual(0f, result, "Should clamp correctly even with inverted target range.");
        }

        #endregion

        #region Float Extensions - IsApproximatelyZero

        [Test]
        public void IsApproximatelyZero_ExactZero_ReturnsTrue()
        {
            // Arrange
            float value = 0f;

            // Act
            bool result = value.IsApproximatelyZero();

            // Assert
            Assert.IsTrue(result, "Exact zero should return true.");
        }

        [Test]
        public void IsApproximatelyZero_VerySmallValue_ReturnsTrue()
        {
            // Arrange
            float value = Mathf.Epsilon * 4f; // Within Unity's approximation threshold

            // Act
            bool result = value.IsApproximatelyZero();

            // Assert
            Assert.IsTrue(result, "Very small value should be approximately zero.");
        }

        [Test]
        public void IsApproximatelyZero_NotZero_ReturnsFalse()
        {
            // Arrange
            float value = 0.1f;

            // Act
            bool result = value.IsApproximatelyZero();

            // Assert
            Assert.IsFalse(result, "0.1 should not be approximately zero.");
        }

        [Test]
        public void IsApproximatelyZero_NegativeSmallValue_ReturnsTrue()
        {
            // Arrange
            float value = -Mathf.Epsilon * 4f; // Within Unity's approximation threshold

            // Act
            bool result = value.IsApproximatelyZero();

            // Assert
            Assert.IsTrue(result, "Very small negative value should be approximately zero.");
        }

        #endregion

        #region Color Extensions - WithAlpha

        [Test]
        public void WithAlpha_PreservesRGB()
        {
            // Arrange
            Color original = new Color(1f, 0.5f, 0.25f, 1f);

            // Act
            Color result = original.WithAlpha(0.5f);

            // Assert
            Assert.AreEqual(1f, result.r, "Red component should be preserved.");
            Assert.AreEqual(0.5f, result.g, "Green component should be preserved.");
            Assert.AreEqual(0.25f, result.b, "Blue component should be preserved.");
            Assert.AreEqual(0.5f, result.a, "Alpha component should be the new value.");
        }

        [Test]
        public void WithAlpha_ZeroAlpha_MakesTransparent()
        {
            // Arrange
            Color original = Color.red;

            // Act
            Color result = original.WithAlpha(0f);

            // Assert
            Assert.AreEqual(0f, result.a, "Alpha should be 0 (fully transparent).");
            Assert.AreEqual(original.r, result.r, "Red should be unchanged.");
        }

        [Test]
        public void WithAlpha_FullAlpha_MakesOpaque()
        {
            // Arrange
            Color original = new Color(0.5f, 0.5f, 0.5f, 0.2f);

            // Act
            Color result = original.WithAlpha(1f);

            // Assert
            Assert.AreEqual(1f, result.a, "Alpha should be 1 (fully opaque).");
        }

        #endregion

        #region String Extensions - IsNullOrWhitespace

        [Test]
        public void IsNullOrWhitespace_NullString_ReturnsTrue()
        {
            // Arrange
            string value = null;

            // Act
            bool result = value.IsNullOrWhitespace();

            // Assert
            Assert.IsTrue(result, "Null string should return true.");
        }

        [Test]
        public void IsNullOrWhitespace_EmptyString_ReturnsTrue()
        {
            // Arrange
            string value = "";

            // Act
            bool result = value.IsNullOrWhitespace();

            // Assert
            Assert.IsTrue(result, "Empty string should return true.");
        }

        [Test]
        public void IsNullOrWhitespace_WhitespaceOnly_ReturnsTrue()
        {
            // Arrange
            string value = "   \t\n   ";

            // Act
            bool result = value.IsNullOrWhitespace();

            // Assert
            Assert.IsTrue(result, "Whitespace-only string should return true.");
        }

        [Test]
        public void IsNullOrWhitespace_ValidString_ReturnsFalse()
        {
            // Arrange
            string value = "Hello";

            // Act
            bool result = value.IsNullOrWhitespace();

            // Assert
            Assert.IsFalse(result, "Non-empty string with content should return false.");
        }

        [Test]
        public void IsNullOrWhitespace_StringWithSpaces_ReturnsFalse()
        {
            // Arrange
            string value = "  Hello  ";

            // Act
            bool result = value.IsNullOrWhitespace();

            // Assert
            Assert.IsFalse(result, "String with content (even with surrounding spaces) should return false.");
        }

        #endregion
    }
}

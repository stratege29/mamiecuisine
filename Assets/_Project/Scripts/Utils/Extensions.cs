using System.Collections.Generic;
using UnityEngine;

namespace MamieCuisine.Utils
{
    /// <summary>
    /// Extension methods used across the project.
    /// Provides convenience utilities for Transform, collections, vectors, and math.
    /// </summary>
    public static class Extensions
    {
        #region Transform Extensions

        /// <summary>
        /// Destroys all child GameObjects of this Transform.
        /// Useful for clearing dynamically generated UI or grid content.
        /// </summary>
        /// <param name="transform">The parent transform whose children will be destroyed.</param>
        public static void DestroyAllChildren(this Transform transform)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Object.Destroy(transform.GetChild(i).gameObject);
            }
        }

        /// <summary>
        /// Immediately destroys all child GameObjects (editor-safe version).
        /// Use this in editor scripts; use DestroyAllChildren() at runtime.
        /// </summary>
        /// <param name="transform">The parent transform whose children will be destroyed.</param>
        public static void DestroyAllChildrenImmediate(this Transform transform)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(transform.GetChild(i).gameObject);
            }
        }

        /// <summary>
        /// Sets only the X position of this transform, preserving Y and Z.
        /// </summary>
        public static void SetPositionX(this Transform transform, float x)
        {
            var pos = transform.position;
            pos.x = x;
            transform.position = pos;
        }

        /// <summary>
        /// Sets only the Y position of this transform, preserving X and Z.
        /// </summary>
        public static void SetPositionY(this Transform transform, float y)
        {
            var pos = transform.position;
            pos.y = y;
            transform.position = pos;
        }

        /// <summary>
        /// Sets only the local scale uniformly on all axes.
        /// </summary>
        public static void SetLocalScaleUniform(this Transform transform, float scale)
        {
            transform.localScale = new Vector3(scale, scale, scale);
        }

        #endregion

        #region IList Extensions

        /// <summary>
        /// Shuffles the list in-place using the Fisher-Yates algorithm.
        /// Produces a uniformly random permutation.
        /// </summary>
        /// <typeparam name="T">Element type.</typeparam>
        /// <param name="list">The list to shuffle.</param>
        public static void Shuffle<T>(this IList<T> list)
        {
            int n = list.Count;
            for (int i = n - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        /// <summary>
        /// Returns a random element from the list.
        /// Returns default(T) if the list is empty.
        /// </summary>
        /// <typeparam name="T">Element type.</typeparam>
        /// <param name="list">The list to pick from.</param>
        /// <returns>A randomly selected element.</returns>
        public static T GetRandom<T>(this IList<T> list)
        {
            if (list == null || list.Count == 0)
            {
                Debug.LogWarning("[Extensions] GetRandom called on null or empty list.");
                return default;
            }

            return list[Random.Range(0, list.Count)];
        }

        /// <summary>
        /// Returns a random element from the list, excluding a specific value.
        /// Falls back to GetRandom if all elements match the excluded value.
        /// </summary>
        /// <typeparam name="T">Element type.</typeparam>
        /// <param name="list">The list to pick from.</param>
        /// <param name="exclude">The value to exclude.</param>
        /// <returns>A randomly selected element that is not equal to exclude.</returns>
        public static T GetRandomExcluding<T>(this IList<T> list, T exclude)
        {
            if (list == null || list.Count == 0)
            {
                Debug.LogWarning("[Extensions] GetRandomExcluding called on null or empty list.");
                return default;
            }

            if (list.Count == 1)
            {
                return list[0];
            }

            // Build a filtered list
            var filtered = new List<T>();
            for (int i = 0; i < list.Count; i++)
            {
                if (!EqualityComparer<T>.Default.Equals(list[i], exclude))
                {
                    filtered.Add(list[i]);
                }
            }

            return filtered.Count > 0 ? filtered.GetRandom() : list.GetRandom();
        }

        #endregion

        #region Vector Extensions

        /// <summary>
        /// Converts a world position Vector2 to a grid position (row, col).
        /// Assumes the grid origin is at the bottom-left and tiles are 1 unit apart.
        /// Adjust cellSize and gridOrigin for your specific grid setup.
        /// </summary>
        /// <param name="worldPosition">World position to convert.</param>
        /// <param name="gridOrigin">Bottom-left corner of the grid in world space.</param>
        /// <param name="cellSize">Size of each grid cell in world units.</param>
        /// <returns>Vector2Int where x = column, y = row.</returns>
        public static Vector2Int ToGridPosition(this Vector2 worldPosition, Vector2 gridOrigin, float cellSize = 1f)
        {
            int col = Mathf.FloorToInt((worldPosition.x - gridOrigin.x) / cellSize);
            int row = Mathf.FloorToInt((worldPosition.y - gridOrigin.y) / cellSize);
            return new Vector2Int(col, row);
        }

        /// <summary>
        /// Converts a world position Vector3 to a grid position (row, col).
        /// Uses X and Y axes (2D game in portrait mode).
        /// </summary>
        /// <param name="worldPosition">World position to convert.</param>
        /// <param name="gridOrigin">Bottom-left corner of the grid in world space.</param>
        /// <param name="cellSize">Size of each grid cell in world units.</param>
        /// <returns>Vector2Int where x = column, y = row.</returns>
        public static Vector2Int ToGridPosition(this Vector3 worldPosition, Vector2 gridOrigin, float cellSize = 1f)
        {
            return new Vector2(worldPosition.x, worldPosition.y).ToGridPosition(gridOrigin, cellSize);
        }

        /// <summary>
        /// Converts a grid position (col, row) to a world position.
        /// Inverse of ToGridPosition.
        /// </summary>
        /// <param name="gridPosition">Grid position (x = column, y = row).</param>
        /// <param name="gridOrigin">Bottom-left corner of the grid in world space.</param>
        /// <param name="cellSize">Size of each grid cell in world units.</param>
        /// <returns>World position Vector2 at the center of the grid cell.</returns>
        public static Vector2 ToWorldPosition(this Vector2Int gridPosition, Vector2 gridOrigin, float cellSize = 1f)
        {
            float x = gridOrigin.x + (gridPosition.x + 0.5f) * cellSize;
            float y = gridOrigin.y + (gridPosition.y + 0.5f) * cellSize;
            return new Vector2(x, y);
        }

        /// <summary>
        /// Returns a Vector2 with only the X and Y components of a Vector3.
        /// </summary>
        public static Vector2 ToVector2XY(this Vector3 v)
        {
            return new Vector2(v.x, v.y);
        }

        /// <summary>
        /// Returns a Vector3 from a Vector2 with Z = 0.
        /// </summary>
        public static Vector3 ToVector3(this Vector2 v, float z = 0f)
        {
            return new Vector3(v.x, v.y, z);
        }

        #endregion

        #region Float Extensions

        /// <summary>
        /// Remaps a value from one range to another.
        /// E.g., 0.5f.Remap(0, 1, 0, 100) = 50
        /// </summary>
        /// <param name="value">The value to remap.</param>
        /// <param name="fromMin">Source range minimum.</param>
        /// <param name="fromMax">Source range maximum.</param>
        /// <param name="toMin">Target range minimum.</param>
        /// <param name="toMax">Target range maximum.</param>
        /// <returns>The remapped value.</returns>
        public static float Remap(this float value, float fromMin, float fromMax, float toMin, float toMax)
        {
            if (Mathf.Approximately(fromMax, fromMin))
            {
                Debug.LogWarning("[Extensions] Remap called with equal fromMin and fromMax. Returning toMin.");
                return toMin;
            }

            return toMin + (value - fromMin) * (toMax - toMin) / (fromMax - fromMin);
        }

        /// <summary>
        /// Remaps a value from one range to another, clamping the result to the target range.
        /// </summary>
        public static float RemapClamped(this float value, float fromMin, float fromMax, float toMin, float toMax)
        {
            float remapped = value.Remap(fromMin, fromMax, toMin, toMax);
            return Mathf.Clamp(remapped, Mathf.Min(toMin, toMax), Mathf.Max(toMin, toMax));
        }

        /// <summary>
        /// Returns true if the float value is approximately zero (within Mathf.Epsilon).
        /// </summary>
        public static bool IsApproximatelyZero(this float value)
        {
            return Mathf.Approximately(value, 0f);
        }

        #endregion

        #region Color Extensions

        /// <summary>
        /// Returns the color with a modified alpha value.
        /// Useful for fading UI elements without changing their color.
        /// </summary>
        /// <param name="color">The original color.</param>
        /// <param name="alpha">The new alpha value (0 to 1).</param>
        /// <returns>A new Color with the same RGB but the specified alpha.</returns>
        public static Color WithAlpha(this Color color, float alpha)
        {
            return new Color(color.r, color.g, color.b, alpha);
        }

        #endregion

        #region String Extensions

        /// <summary>
        /// Returns true if the string is null, empty, or consists only of whitespace.
        /// </summary>
        public static bool IsNullOrWhitespace(this string value)
        {
            return string.IsNullOrWhiteSpace(value);
        }

        #endregion
    }
}

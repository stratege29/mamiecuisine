using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace MamieCuisine.Utils
{
    /// <summary>
    /// Centralized font cache. Loads TMP_FontAsset from Resources/Fonts/ once
    /// and serves cached references to all consumers.
    ///
    /// Usage:
    ///   var font = FontManager.Get(FontManager.Fredoka);
    ///   var font = FontManager.Get(FontManager.Bangers);
    /// </summary>
    public static class FontManager
    {
        // Font IDs — match the SDF asset names in Resources/Fonts/
        public const string Fredoka = "FredokaOne-Regular SDF";
        public const string Bangers = "Bangers-Regular SDF";

        private static readonly Dictionary<string, TMP_FontAsset> _cache = new();

        /// <summary>
        /// Returns the cached TMP_FontAsset for the given font ID.
        /// Loads from Resources on first access. Returns null if not found.
        /// </summary>
        public static TMP_FontAsset Get(string fontId)
        {
            if (_cache.TryGetValue(fontId, out var cached))
                return cached;

            var asset = Resources.Load<TMP_FontAsset>($"Fonts/{fontId}");
            if (asset == null)
            {
                Debug.LogWarning($"[FontManager] Font not found: Fonts/{fontId}");
                return null;
            }

            _cache[fontId] = asset;
            return asset;
        }
    }
}

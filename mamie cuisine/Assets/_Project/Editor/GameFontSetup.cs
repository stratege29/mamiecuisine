using UnityEngine;
using UnityEditor;
using TMPro;
using System.IO;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor tool to generate TMP Font Assets from the project's TTF fonts
    /// and place them in Resources for runtime loading.
    ///
    /// Fonts:
    ///   - FredokaOne: Bubbly rounded font for match quality text ("Bien!", "Super!", etc.)
    ///   - Bangers: Bold impact font for mega combos ("DJAKOUADJO!!", "GBAGBA!!")
    ///
    /// Usage: Mamie Cuisine > Setup Game Fonts
    /// After running, fonts are available via Resources.Load at runtime.
    /// </summary>
    public static class GameFontSetup
    {
        private const string FONTS_DIR = "Assets/_Project/Fonts";
        private const string RESOURCES_DIR = "Assets/_Project/Resources/Fonts";

        [MenuItem("Mamie Cuisine/Setup Game Fonts")]
        public static void SetupFonts()
        {
            if (Application.isPlaying)
            {
                Debug.LogError("[GameFontSetup] Stop Play Mode first.");
                return;
            }

            // Ensure Resources/Fonts directory exists
            if (!AssetDatabase.IsValidFolder(RESOURCES_DIR))
            {
                if (!AssetDatabase.IsValidFolder("Assets/_Project/Resources"))
                    AssetDatabase.CreateFolder("Assets/_Project", "Resources");
                AssetDatabase.CreateFolder("Assets/_Project/Resources", "Fonts");
            }

            int created = 0;

            created += GenerateFontAsset("FredokaOne-Regular", 64, 512);
            created += GenerateFontAsset("Bangers-Regular", 72, 512);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (created > 0)
                Debug.Log($"[GameFontSetup] Created {created} TMP font asset(s) in {RESOURCES_DIR}/. Ready to use!");
            else
                Debug.Log("[GameFontSetup] All font assets already exist. No changes needed.");
        }

        private static int GenerateFontAsset(string fontName, int samplingSize, int atlasSize)
        {
            string ttfPath = $"{FONTS_DIR}/{fontName}.ttf";
            string outputPath = $"{RESOURCES_DIR}/{fontName} SDF.asset";

            // Skip if already generated
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outputPath) != null)
            {
                Debug.Log($"[GameFontSetup] {fontName} SDF already exists, skipping.");
                return 0;
            }

            // Load TTF
            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (sourceFont == null)
            {
                Debug.LogError($"[GameFontSetup] TTF not found at {ttfPath}");
                return 0;
            }

            // Generate TMP Font Asset with SDF
            // Character set: ASCII + French accents + special chars
            string characters = " !\"#$%&'()*+,-./0123456789:;<=>?@"
                + "ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`"
                + "abcdefghijklmnopqrstuvwxyz{|}~"
                + "ÀÁÂÃÄÅÆÇÈÉÊËÌÍÎÏÐÑÒÓÔÕÖÙÚÛÜÝàáâãäåæçèéêëìíîïðñòóôõöùúûüý"
                + "\u0152\u0153\u0178\u00A1\u00BF\u00AB\u00BB\u2026\u2014\u2013\u2018\u2019\u201C\u201D\u2022\u00D7\u00F7\u00B1\u2260\u2264\u2265";

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                samplingSize,
                9,  // padding
                UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                atlasSize,
                atlasSize,
                AtlasPopulationMode.Dynamic
            );

            if (fontAsset == null)
            {
                Debug.LogError($"[GameFontSetup] Failed to create TMP font asset for {fontName}");
                return 0;
            }

            // Configure the font asset
            fontAsset.name = $"{fontName} SDF";

            // Save as asset
            AssetDatabase.CreateAsset(fontAsset, outputPath);

            // Also save the atlas texture
            if (fontAsset.atlasTexture != null)
            {
                fontAsset.atlasTexture.name = $"{fontName} Atlas";
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
            }

            // Save the material
            if (fontAsset.material != null)
            {
                fontAsset.material.name = $"{fontName} Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            Debug.Log($"[GameFontSetup] Created: {outputPath} (atlas {atlasSize}x{atlasSize}, sampling {samplingSize}pt)");
            return 1;
        }
    }
}

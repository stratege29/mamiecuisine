using UnityEditor;
using UnityEngine;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// One-shot editor utility that sets all FireGauge sprites to correct import settings.
    /// Menu: Mamie Cuisine / Fire Gauge / Import Sprites
    /// </summary>
    public static class FireGaugeSpriteImporter
    {
        [MenuItem("Mamie Cuisine/Fire Gauge/Import Sprites")]
        public static void ImportFireGaugeSprites()
        {
            string folder = "Assets/_Project/Sprites/UI/FireGauge";
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });

            int count = 0;
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool changed = false;

                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    changed = true;
                }

                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    changed = true;
                }

                // Set 9-slice border for frame and inner BG
                string fileName = System.IO.Path.GetFileNameWithoutExtension(path);
                if (fileName.Contains("Frame") || fileName.Contains("InnerBG") ||
                    fileName.Contains("Fill") || fileName.Contains("DrainTrail"))
                {
                    // Read texture to determine border
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    if (tex != null)
                    {
                        // Set 9-slice borders (15% of each edge)
                        int bx = Mathf.RoundToInt(tex.width * 0.15f);
                        int by = Mathf.RoundToInt(tex.height * 0.15f);
                        var border = new Vector4(bx, by, bx, by);
                        if (importer.spriteBorder != border)
                        {
                            importer.spriteBorder = border;
                            changed = true;
                        }
                    }
                }

                // Ensure reasonable max size and no compression artifacts
                if (importer.maxTextureSize < 1024)
                {
                    importer.maxTextureSize = 1024;
                    changed = true;
                }

                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                    count++;
                    Debug.Log($"[FireGaugeSpriteImporter] Imported: {path}");
                }
            }

            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Fire Gauge Sprites",
                $"{count} sprite(s) imported/updated in:\n{folder}\n\n" +
                "Now run: Mamie Cuisine > HUD > Build Kitchen HUD", "OK");
        }
    }
}

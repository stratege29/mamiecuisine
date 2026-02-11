using UnityEngine;
using UnityEditor;
using System.IO;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Creates temporary placeholder sprites for missing special tiles.
    /// These are simple geometric shapes with the correct colors until the artist provides final assets.
    /// </summary>
    public static class CreatePlaceholderSpecials
    {
        private const int SIZE = 256;
        private const string OUTPUT_PATH = "Assets/_Project/Sprites/Tiles/Specials/";

        [MenuItem("Mamie Cuisine/Sprites/Generate Placeholder Specials")]
        public static void GeneratePlaceholders()
        {
            if (!Directory.Exists(OUTPUT_PATH))
            {
                Directory.CreateDirectory(OUTPUT_PATH);
            }

            CreateTornadePlaceholder();
            CreateExplosionPlaceholder();

            AssetDatabase.Refresh();
            Debug.Log("[CreatePlaceholderSpecials] Generated placeholder specials: Tornade and Explosion");
            EditorUtility.DisplayDialog("Placeholder Specials",
                "Created placeholder sprites:\n\n" +
                "• Special_Tornade.png (purple spiral)\n" +
                "• Special_Explosion.png (orange burst)\n\n" +
                "These are temporary - replace with final artwork from artist.",
                "OK");
        }

        private static void CreateTornadePlaceholder()
        {
            Texture2D texture = new Texture2D(SIZE, SIZE, TextureFormat.RGBA32, false);
            Color purple = new Color(0.608f, 0.349f, 0.714f, 1f); // #9B59B6
            Color purpleDark = new Color(0.5f, 0.2f, 0.6f, 1f);
            Color transparent = new Color(0, 0, 0, 0);

            // Clear to transparent
            for (int y = 0; y < SIZE; y++)
            {
                for (int x = 0; x < SIZE; x++)
                {
                    texture.SetPixel(x, y, transparent);
                }
            }

            // Draw spiral shape
            Vector2 center = new Vector2(SIZE / 2f, SIZE / 2f);
            float maxRadius = SIZE * 0.4f;

            for (float angle = 0; angle < Mathf.PI * 6; angle += 0.05f)
            {
                float radius = (angle / (Mathf.PI * 6)) * maxRadius;
                float x = center.x + Mathf.Cos(angle) * radius;
                float y = center.y + Mathf.Sin(angle) * radius;

                // Draw thick line
                for (int offsetX = -8; offsetX <= 8; offsetX++)
                {
                    for (int offsetY = -8; offsetY <= 8; offsetY++)
                    {
                        if (offsetX * offsetX + offsetY * offsetY > 64)
                            continue;

                        int px = Mathf.RoundToInt(x) + offsetX;
                        int py = Mathf.RoundToInt(y) + offsetY;

                        if (px >= 0 && px < SIZE && py >= 0 && py < SIZE)
                        {
                            float gradient = 1f - (angle / (Mathf.PI * 6));
                            Color color = Color.Lerp(purpleDark, purple, gradient);
                            texture.SetPixel(px, py, color);
                        }
                    }
                }
            }

            texture.Apply();
            SaveTexture(texture, "Special_Tornade.png");
        }

        private static void CreateExplosionPlaceholder()
        {
            Texture2D texture = new Texture2D(SIZE, SIZE, TextureFormat.RGBA32, false);
            Color orange = new Color(0.902f, 0.494f, 0.133f, 1f); // #E67E22
            Color orangeBright = new Color(1f, 0.843f, 0f, 1f); // Gold
            Color transparent = new Color(0, 0, 0, 0);

            // Clear to transparent
            for (int y = 0; y < SIZE; y++)
            {
                for (int x = 0; x < SIZE; x++)
                {
                    texture.SetPixel(x, y, transparent);
                }
            }

            // Draw burst/star shape
            Vector2 center = new Vector2(SIZE / 2f, SIZE / 2f);
            int rays = 8;

            for (int ray = 0; ray < rays; ray++)
            {
                float angle = (ray / (float)rays) * Mathf.PI * 2;
                float length = SIZE * 0.45f;

                // Draw each ray
                for (float r = 0; r < length; r += 0.5f)
                {
                    float x = center.x + Mathf.Cos(angle) * r;
                    float y = center.y + Mathf.Sin(angle) * r;

                    float widthFactor = 1f - (r / length);
                    int width = Mathf.RoundToInt(20 * widthFactor);

                    for (int offsetX = -width; offsetX <= width; offsetX++)
                    {
                        for (int offsetY = -width; offsetY <= width; offsetY++)
                        {
                            if (offsetX * offsetX + offsetY * offsetY > width * width)
                                continue;

                            int px = Mathf.RoundToInt(x) + offsetX;
                            int py = Mathf.RoundToInt(y) + offsetY;

                            if (px >= 0 && px < SIZE && py >= 0 && py < SIZE)
                            {
                                float gradient = 1f - (r / length);
                                Color color = Color.Lerp(orange, orangeBright, gradient);
                                texture.SetPixel(px, py, color);
                            }
                        }
                    }
                }
            }

            // Draw center circle
            float centerRadius = SIZE * 0.15f;
            for (int y = 0; y < SIZE; y++)
            {
                for (int x = 0; x < SIZE; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center);
                    if (distance < centerRadius)
                    {
                        float gradient = 1f - (distance / centerRadius);
                        Color color = Color.Lerp(orange, orangeBright, gradient);
                        texture.SetPixel(x, y, color);
                    }
                }
            }

            texture.Apply();
            SaveTexture(texture, "Special_Explosion.png");
        }

        private static void SaveTexture(Texture2D texture, string filename)
        {
            byte[] bytes = texture.EncodeToPNG();
            string path = Path.Combine(OUTPUT_PATH, filename);
            File.WriteAllBytes(path, bytes);
            Debug.Log($"[CreatePlaceholderSpecials] Saved: {path}");
        }

        [MenuItem("Mamie Cuisine/Sprites/Delete Placeholder Specials")]
        public static void DeletePlaceholders()
        {
            string tornadePath = Path.Combine(OUTPUT_PATH, "Special_Tornade.png");
            string explosionPath = Path.Combine(OUTPUT_PATH, "Special_Explosion.png");

            bool deleted = false;

            if (File.Exists(tornadePath))
            {
                AssetDatabase.DeleteAsset(tornadePath);
                deleted = true;
            }

            if (File.Exists(explosionPath))
            {
                AssetDatabase.DeleteAsset(explosionPath);
                deleted = true;
            }

            if (deleted)
            {
                AssetDatabase.Refresh();
                Debug.Log("[CreatePlaceholderSpecials] Deleted placeholder specials");
                EditorUtility.DisplayDialog("Placeholder Specials",
                    "Placeholder specials deleted.\n\nReplace with final artwork from artist.",
                    "OK");
            }
            else
            {
                EditorUtility.DisplayDialog("Placeholder Specials",
                    "No placeholder specials found.",
                    "OK");
            }
        }
    }
}

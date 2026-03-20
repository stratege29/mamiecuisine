using UnityEditor;
using UnityEngine;
using System.IO;

/// <summary>
/// Editor tool: Generates a 64x64 anti-aliased circle sprite and saves it as a PNG asset.
/// This produces the same shape used by PowerUpSlotsHUDFactory.GetCircleSprite() at runtime,
/// so the prefab can reference a real asset instead of a procedurally-generated texture.
///
/// Menu: Mamie Cuisine > Assets > Create Circle Sprite Asset
/// Output: Assets/_Project/Sprites/UI/CircleSlot.png
/// </summary>
public class CreateCircleSpriteAsset
{
    [MenuItem("Mamie Cuisine/Prefab Setup/7. Circle Sprite Asset")]
    public static void Create()
    {
        const int size = 64;
        const float radius = size / 2f;
        const float aaWidth = 1.5f;

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - radius + 0.5f;
                float dy = y - radius + 0.5f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01((radius - dist) / aaWidth);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();

        // Ensure directory structure exists
        string dir = "Assets/_Project/Sprites/UI";
        if (!AssetDatabase.IsValidFolder("Assets/_Project/Sprites"))
            AssetDatabase.CreateFolder("Assets/_Project", "Sprites");
        if (!AssetDatabase.IsValidFolder(dir))
            AssetDatabase.CreateFolder("Assets/_Project/Sprites", "UI");

        string path = dir + "/CircleSlot.png";
        File.WriteAllBytes(Application.dataPath + "/../" + path, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path);

        // Configure import settings: sprite, no mipmaps, bilinear
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 64;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        Debug.Log($"[CreateCircleSpriteAsset] Saved circle sprite to {path}");
        EditorUtility.DisplayDialog("Done", $"Circle sprite saved to:\n{path}", "OK");
    }
}

using UnityEngine;
using UnityEditor;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Automatically configures Market Theme sprites on import.
    /// Sets 9-slice borders, texture type, and max size.
    /// </summary>
    public class MarketThemeSpriteImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Contains("MarketTheme")) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;

            string fileName = System.IO.Path.GetFileNameWithoutExtension(assetPath);

            switch (fileName)
            {
                case "BasketPanel_Wood":
                    importer.spriteBorder = new Vector4(180, 120, 180, 120);
                    importer.maxTextureSize = 512;
                    break;
                case "HeaderPill_Dark":
                    importer.spriteBorder = new Vector4(40, 40, 40, 40);
                    importer.maxTextureSize = 256;
                    break;
                case "GridFrame_Wood":
                    importer.spriteBorder = new Vector4(40, 40, 40, 40);
                    importer.maxTextureSize = 512;
                    break;
                case "Icon_Cauris_Gold":
                    importer.maxTextureSize = 256;
                    break;
                case "Awning_Pagne":
                    importer.maxTextureSize = 1024;
                    break;
                case "TileCard_Cream":
                    importer.spriteBorder = new Vector4(30, 30, 30, 30);
                    importer.maxTextureSize = 256;
                    break;
            }
        }
    }
}

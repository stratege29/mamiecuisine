using UnityEngine;
using UnityEditor;
using MamieCuisine.Data;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor utility to auto-assign ingredient sprites from the Raw folder
    /// into the TileSpriteConfig ScriptableObject.
    /// Menu: Mamie Cuisine > Auto-Assign Tile Sprites
    /// </summary>
    public static class TileSpriteAutoAssigner
    {
        private const string RAW_PATH = "Assets/_Project/Sprites/Tiles/Ingredients/Raw/";
        private const string CONFIG_PATH = "Assets/_Project/ScriptableObjects/TileSpriteConfig.asset";

        private static readonly string[] AllIngredients =
        {
            "Tomate", "Oignon", "Ail", "Poisson", "Viande", "BananePlantain", "Attieke",
            "Poulet", "Aubergine", "Piment",
            "Igname", "Riz", "GrainePalme", "Gombo", "Epices",
            "Huile", "Thon", "Placali", "FarineMais", "Sucre", "FarineMil", "PoissonFume",
            "Crabe", "Arachide", "Sauce",
            "Manioc", "FeuilleDah", "Djoumble", "Akpi", "Escargots", "Lait",
            "FeuillePatate", "PommeDeTerre", "FeuilleKplala", "Chou", "Carotte",
            "Adjovan"
        };

        [MenuItem("Mamie Cuisine/Auto-Assign Tile Sprites")]
        public static void AutoAssign()
        {
            var config = AssetDatabase.LoadAssetAtPath<SO_TileSpriteConfig>(CONFIG_PATH);
            if (config == null)
            {
                Debug.LogError($"TileSpriteConfig not found at {CONFIG_PATH}");
                return;
            }

            var so = new SerializedObject(config);
            int assigned = 0;
            int skipped = 0;

            foreach (string ingredient in AllIngredients)
            {
                string fieldName = char.ToLower(ingredient[0]) + ingredient.Substring(1) + "Raw";
                string spritePath = RAW_PATH + $"Ingredient_{ingredient}_Raw.png";
                if (TryAssignSprite(so, fieldName, spritePath, ingredient))
                    assigned++;
                else
                    skipped++;
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();

            Debug.Log($"[TileSpriteAutoAssigner] Done! {assigned} assigned, {skipped} skipped");
        }

        private static bool TryAssignSprite(SerializedObject so, string fieldName, string spritePath, string ingredient)
        {
            var prop = so.FindProperty(fieldName);
            if (prop == null)
            {
                Debug.LogWarning($"Field '{fieldName}' not found in SO_TileSpriteConfig");
                return false;
            }

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sprite == null)
            {
                // Try loading as Texture2D and getting the sprite sub-asset
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(spritePath);
                if (tex != null)
                {
                    var assets = AssetDatabase.LoadAllAssetsAtPath(spritePath);
                    foreach (var asset in assets)
                    {
                        if (asset is Sprite s)
                        {
                            sprite = s;
                            break;
                        }
                    }
                }
            }

            if (sprite == null)
                return false;

            // Set the sprite field within the TileSpriteData
            var spriteProp = prop.FindPropertyRelative("sprite");
            if (spriteProp == null)
            {
                Debug.LogWarning($"'sprite' sub-property not found in {fieldName}");
                return false;
            }

            spriteProp.objectReferenceValue = sprite;

            // Also set the displayName
            var displayNameProp = prop.FindPropertyRelative("displayName");
            if (displayNameProp != null && string.IsNullOrEmpty(displayNameProp.stringValue))
            {
                displayNameProp.stringValue = ingredient;
            }

            return true;
        }
    }
}

using UnityEngine;
using UnityEditor;
using System.IO;
using MamieCuisine.Data;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor utility to create Sprint 9 Power-Up Data assets.
    /// Creates 5 SO_PowerUpData ScriptableObjects for the economy system.
    ///
    /// Menu: Mamie Cuisine > Create Sprint 9 Power-Up Data
    /// </summary>
    public static class Sprint9EconomySetup
    {
        [MenuItem("Mamie Cuisine/Create Sprint 9 Power-Up Data")]
        public static void CreatePowerUpData()
        {
            string basePath = "Assets/_Project/ScriptableObjects/PowerUps";
            EnsureDirectoryExists(basePath);

            int created = 0;
            int updated = 0;

            // Create all 5 power-up data assets
            CreateOrUpdatePowerUp(basePath, "PowerUp_PoussePousse", PowerUpType.PoussePousse,
                "Pousse-pousse", "+5 secondes de budget au marche", 30, "Market", 0,
                ref created, ref updated);

            CreateOrUpdatePowerUp(basePath, "PowerUp_AllumeFeu", PowerUpType.AllumeFeu,
                "Allume-feu", "La jauge de feu demarre en zone verte", 30, "Kitchen", 0,
                ref created, ref updated);

            CreateOrUpdatePowerUp(basePath, "PowerUp_Melangeur", PowerUpType.Melangeur,
                "Melangeur", "Redistribue toutes les tuiles aleatoirement", 40, "Kitchen", 1,
                ref created, ref updated);

            CreateOrUpdatePowerUp(basePath, "PowerUp_OeilDeMamie", PowerUpType.OeilDeMamie,
                "Oeil de Mamie", "Surbrillance du meilleur coup (2 utilisations)", 25, "Both", 2,
                ref created, ref updated);

            CreateOrUpdatePowerUp(basePath, "PowerUp_PanierDAvance", PowerUpType.PanierDAvance,
                "Panier d'avance", "Demarre avec 3 ingredients dans le panier", 50, "Market", 0,
                ref created, ref updated);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string summary = $"Sprint 9 - Power-Up Data Setup Complete\n\n" +
                           $"Created: {created} new assets\n" +
                           $"Updated: {updated} existing assets\n\n" +
                           $"Power-Ups Created:\n" +
                           $"  1. Pousse-pousse (30 cauris) - Market: +5s budget\n" +
                           $"  2. Allume-feu (30 cauris) - Kitchen: fire starts green\n" +
                           $"  3. Melangeur (40 cauris) - Kitchen: shuffle tiles (1 use)\n" +
                           $"  4. Oeil de Mamie (25 cauris) - Both: hint system (2 uses)\n" +
                           $"  5. Panier d'avance (50 cauris) - Market: 3 pre-collected\n\n" +
                           $"All assets saved to:\n{basePath}";

            EditorUtility.DisplayDialog("Sprint 9 Setup Complete", summary, "OK");
            Debug.Log(summary);

            // Select the first power-up in the project window
            string firstAssetPath = $"{basePath}/PowerUp_PoussePousse.asset";
            SO_PowerUpData firstAsset = AssetDatabase.LoadAssetAtPath<SO_PowerUpData>(firstAssetPath);
            if (firstAsset != null)
            {
                Selection.activeObject = firstAsset;
                EditorGUIUtility.PingObject(firstAsset);
            }
        }

        /// <summary>
        /// Creates or updates a power-up ScriptableObject asset.
        /// </summary>
        private static void CreateOrUpdatePowerUp(string basePath, string fileName, PowerUpType type,
            string displayName, string description, int cost, string targetStage, int usesPerStage,
            ref int createdCount, ref int updatedCount)
        {
            string assetPath = $"{basePath}/{fileName}.asset";

            // Check if asset already exists
            SO_PowerUpData existingAsset = AssetDatabase.LoadAssetAtPath<SO_PowerUpData>(assetPath);
            if (existingAsset != null)
            {
                Debug.LogWarning($"{fileName} already exists at {assetPath}. Updating values.");
                existingAsset.powerUpType = type;
                existingAsset.displayName = displayName;
                existingAsset.description = description;
                existingAsset.costCauris = cost;
                existingAsset.targetStage = targetStage;
                existingAsset.usesPerStage = usesPerStage;
                EditorUtility.SetDirty(existingAsset);
                updatedCount++;
                return;
            }

            // Create new power-up data
            SO_PowerUpData powerUpData = ScriptableObject.CreateInstance<SO_PowerUpData>();
            powerUpData.powerUpType = type;
            powerUpData.displayName = displayName;
            powerUpData.description = description;
            powerUpData.costCauris = cost;
            powerUpData.targetStage = targetStage;
            powerUpData.usesPerStage = usesPerStage;

            // Save asset
            AssetDatabase.CreateAsset(powerUpData, assetPath);
            EditorUtility.SetDirty(powerUpData);
            createdCount++;

            Debug.Log($"Created {fileName} at {assetPath}");
        }

        /// <summary>
        /// Ensures a directory exists in the Unity project. Creates it if needed.
        /// </summary>
        private static void EnsureDirectoryExists(string path)
        {
            // Remove "Assets/" prefix for checking physical path
            string relativePath = path.StartsWith("Assets/") ? path.Substring("Assets/".Length) : path;
            string fullPath = Path.Combine(Application.dataPath, relativePath);

            if (!Directory.Exists(fullPath))
            {
                // Create using AssetDatabase for proper Unity tracking
                string parentPath = Path.GetDirectoryName(path).Replace("\\", "/");
                string folderName = Path.GetFileName(path);

                // Ensure parent exists first (recursive)
                if (!string.IsNullOrEmpty(parentPath) && parentPath != "Assets")
                {
                    EnsureDirectoryExists(parentPath);
                }

                // Create folder
                AssetDatabase.CreateFolder(parentPath, folderName);
                Debug.Log($"Created directory: {path}");
            }
        }
    }
}

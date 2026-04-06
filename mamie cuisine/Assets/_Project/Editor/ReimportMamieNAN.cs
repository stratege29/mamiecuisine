using UnityEditor;
using UnityEngine;

namespace MamieCuisine.Editor
{
    public static class ReimportMamieNAN
    {
        private const string ModelFolder =
            "Assets/_Project/Art/Characters/Mamie/Live2D/Mamie_NAN";

        [MenuItem("Mamie Cuisine/Reimport Mamie NAN Live2D (Full Rebuild)")]
        public static void FullRebuild()
        {
            if (!EditorUtility.DisplayDialog(
                "Rebuild Mamie NAN",
                "This will delete the Moc cache and prefab, then reimport from model3.json.\n\n" +
                "Scene references to the prefab will need to be re-linked.\n\nContinue?",
                "Yes, rebuild", "Cancel"))
            {
                return;
            }

            // 1. Supprimer le cache Moc (.asset) pour forcer la reconstruction des meshes
            string mocAssetPath = $"{ModelFolder}/Mamie_NAN_Clean.asset";
            if (AssetDatabase.LoadAssetAtPath<Object>(mocAssetPath) != null)
            {
                AssetDatabase.DeleteAsset(mocAssetPath);
                Debug.Log("[ReimportMamieNAN] Deleted Moc cache asset");
            }

            // 2. Supprimer le prefab existant (contient les anciens drawables)
            string prefabPath = $"{ModelFolder}/Mamie_NAN_Clean.prefab";
            if (AssetDatabase.LoadAssetAtPath<Object>(prefabPath) != null)
            {
                AssetDatabase.DeleteAsset(prefabPath);
                Debug.Log("[ReimportMamieNAN] Deleted old prefab");
            }

            AssetDatabase.Refresh();

            // 3. Reimporter le .moc3 -> recree le .asset avec les nouveaux meshes
            AssetDatabase.ImportAsset($"{ModelFolder}/Mamie_NAN_Clean.moc3",
                ImportAssetOptions.ForceUpdate);
            Debug.Log("[ReimportMamieNAN] Reimported .moc3");

            // 4. Reimporter la texture
            AssetDatabase.ImportAsset($"{ModelFolder}/Mamie_NAN_Clean.2048/texture_00.png",
                ImportAssetOptions.ForceUpdate);
            Debug.Log("[ReimportMamieNAN] Reimported texture");

            // 5. Reimporter le model3.json -> recree le prefab depuis zero
            AssetDatabase.ImportAsset($"{ModelFolder}/Mamie_NAN_Clean.model3.json",
                ImportAssetOptions.ForceUpdate);
            Debug.Log("[ReimportMamieNAN] Reimported model3.json (triggers prefab creation)");

            // 6. Reimporter les expressions
            AssetDatabase.ImportAsset($"{ModelFolder}/expressions",
                ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive);
            Debug.Log("[ReimportMamieNAN] Reimported expressions");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Verifier le resultat
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab != null)
            {
                Debug.Log($"[ReimportMamieNAN] SUCCESS - Prefab recreated with {prefab.GetComponentsInChildren<Transform>().Length} transforms");
            }
            else
            {
                Debug.LogError("[ReimportMamieNAN] Prefab was NOT recreated. Try reimporting model3.json manually.");
            }

            Debug.Log("[ReimportMamieNAN] Done! Re-drag the prefab into the scene if needed.");
        }
    }
}

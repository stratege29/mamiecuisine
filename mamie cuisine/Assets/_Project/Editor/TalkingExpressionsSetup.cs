using UnityEngine;
using UnityEditor;
using Live2D.Cubism.Framework.Expression;
using Live2D.Cubism.Framework.Json;
using System.IO;
using System.Linq;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// One-shot editor tool that imports the 5 talking_*.exp3.json files,
    /// creates the corresponding .exp3.asset ScriptableObjects, and appends
    /// them to the Mamie_NAN.expressionList.asset in the correct order
    /// (indices 18-22 matching model3.json).
    ///
    /// Menu: Mamie Cuisine / Setup Talking Expressions
    /// </summary>
    public static class TalkingExpressionsSetup
    {
        private const string ExpressionsFolder =
            "Assets/_Project/Art/Characters/Mamie/Live2D/Mamie_NAN/expressions";

        private const string ExpressionListPath =
            "Assets/_Project/Art/Characters/Mamie/Live2D/Mamie_NAN/Mamie_NAN.expressionList.asset";

        // Order must match model3.json Expressions array indices 18-22
        private static readonly string[] TalkingNames =
        {
            "talking_open",
            "talking_mid",
            "talking_closed",
            "talking_smile",
            "talking_wide"
        };

        [MenuItem("Mamie Cuisine/Setup Talking Expressions")]
        public static void Run()
        {
            // 1. Load the expression list
            var expressionList = AssetDatabase.LoadAssetAtPath<CubismExpressionList>(ExpressionListPath);
            if (expressionList == null)
            {
                Debug.LogError($"[TalkingExpressionsSetup] ExpressionList not found at {ExpressionListPath}");
                return;
            }

            int existingCount = expressionList.CubismExpressionObjects?.Length ?? 0;
            Debug.Log($"[TalkingExpressionsSetup] ExpressionList has {existingCount} entries. Expected 18 emotion expressions.");

            // Check if talking expressions are already present
            if (existingCount >= 23)
            {
                bool allPresent = true;
                for (int i = 0; i < TalkingNames.Length; i++)
                {
                    int idx = 18 + i;
                    if (idx < existingCount && expressionList.CubismExpressionObjects[idx] != null
                        && expressionList.CubismExpressionObjects[idx].name.Contains(TalkingNames[i]))
                    {
                        continue;
                    }
                    allPresent = false;
                    break;
                }

                if (allPresent)
                {
                    Debug.Log("[TalkingExpressionsSetup] All 5 talking expressions already present at correct indices. Nothing to do.");
                    return;
                }
            }

            // 2. Import each talking expression json -> asset
            var talkingAssets = new CubismExpressionData[TalkingNames.Length];

            for (int i = 0; i < TalkingNames.Length; i++)
            {
                string jsonPath = $"{ExpressionsFolder}/{TalkingNames[i]}.exp3.json";
                string assetPath = $"{ExpressionsFolder}/{TalkingNames[i]}.exp3.asset";

                // Check if .exp3.json exists
                var jsonTextAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(jsonPath);
                if (jsonTextAsset == null)
                {
                    // Force reimport of the folder so Unity picks up new files
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                    jsonTextAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(jsonPath);

                    if (jsonTextAsset == null)
                    {
                        Debug.LogError($"[TalkingExpressionsSetup] JSON not found: {jsonPath}");
                        return;
                    }
                }

                // Check if .exp3.asset already exists
                var existingAsset = AssetDatabase.LoadAssetAtPath<CubismExpressionData>(assetPath);
                if (existingAsset != null)
                {
                    Debug.Log($"[TalkingExpressionsSetup] Asset already exists: {assetPath}");
                    talkingAssets[i] = existingAsset;
                    continue;
                }

                // Parse the json and create the asset
                var exp3Json = CubismExp3Json.LoadFrom(jsonTextAsset);
                if (exp3Json == null)
                {
                    Debug.LogError($"[TalkingExpressionsSetup] Failed to parse: {jsonPath}");
                    return;
                }

                var expressionData = CubismExpressionData.CreateInstance(exp3Json);
                expressionData.name = $"{TalkingNames[i]}.exp3";

                AssetDatabase.CreateAsset(expressionData, assetPath);
                Debug.Log($"[TalkingExpressionsSetup] Created: {assetPath}");

                talkingAssets[i] = expressionData;
            }

            // 3. Append to expression list at the correct indices
            // First, remove any existing talking entries to avoid duplicates
            var cleanList = expressionList.CubismExpressionObjects
                .Where(e => e != null && !TalkingNames.Any(t => e.name.Contains(t)))
                .ToList();

            // Append in order
            foreach (var asset in talkingAssets)
            {
                cleanList.Add(asset);
            }

            expressionList.CubismExpressionObjects = cleanList.ToArray();
            EditorUtility.SetDirty(expressionList);

            // 4. Save
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[TalkingExpressionsSetup] Done! ExpressionList now has {expressionList.CubismExpressionObjects.Length} entries.");
            Debug.Log("[TalkingExpressionsSetup] Order verification:");
            for (int i = 0; i < expressionList.CubismExpressionObjects.Length; i++)
            {
                var expr = expressionList.CubismExpressionObjects[i];
                Debug.Log($"  [{i}] {(expr != null ? expr.name : "NULL")}");
            }
        }
    }
}

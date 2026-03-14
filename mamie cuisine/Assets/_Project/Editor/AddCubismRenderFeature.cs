using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering.Universal;

namespace MamieCuisine.Editor
{
    public class AddCubismRenderFeature
    {
        [MenuItem("Mamie Cuisine/Add CubismRenderPassFeature to Mobile Renderer")]
        public static void AddFeature()
        {
            // Find Mobile_Renderer asset
            var guids = AssetDatabase.FindAssets("Mobile_Renderer t:ScriptableRendererData");
            if (guids.Length == 0)
            {
                EditorUtility.DisplayDialog("Error", "Mobile_Renderer not found!", "OK");
                return;
            }

            var path = AssetDatabase.GUIDToAssetPath(guids[0]);
            var rendererData = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(path);
            if (rendererData == null)
            {
                EditorUtility.DisplayDialog("Error", "Could not load Mobile_Renderer!", "OK");
                return;
            }

            // Check if CubismRenderPassFeature already exists
            var features = rendererData.rendererFeatures;
            foreach (var f in features)
            {
                if (f != null && f.GetType().Name == "CubismRenderPassFeature")
                {
                    EditorUtility.DisplayDialog("Info", "CubismRenderPassFeature already exists on Mobile_Renderer!", "OK");
                    return;
                }
            }

            // Find the CubismRenderPassFeature type
            var featureType = System.Type.GetType("Live2D.Cubism.Rendering.URP.CubismRenderPassFeature, Live2D.Cubism");
            if (featureType == null)
            {
                // Try finding it by searching all assemblies
                foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
                {
                    featureType = asm.GetType("Live2D.Cubism.Rendering.URP.CubismRenderPassFeature");
                    if (featureType != null) break;
                }
            }

            if (featureType == null)
            {
                EditorUtility.DisplayDialog("Error", "CubismRenderPassFeature type not found!", "OK");
                return;
            }

            // Create instance
            var feature = ScriptableObject.CreateInstance(featureType) as ScriptableRendererFeature;
            if (feature == null)
            {
                EditorUtility.DisplayDialog("Error", "Could not create CubismRenderPassFeature instance!", "OK");
                return;
            }

            feature.name = "CubismRenderPassFeature";

            // Add as sub-asset
            AssetDatabase.AddObjectToAsset(feature, rendererData);

            // Add to renderer features list via SerializedObject
            var so = new SerializedObject(rendererData);
            var featuresProp = so.FindProperty("m_RendererFeatures");
            featuresProp.arraySize++;
            featuresProp.GetArrayElementAtIndex(featuresProp.arraySize - 1).objectReferenceValue = feature;
            so.ApplyModifiedProperties();

            // Save
            EditorUtility.SetDirty(rendererData);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog("Success",
                "CubismRenderPassFeature added to Mobile_Renderer!\n\n" +
                "All cameras using Mobile_Renderer can now render Live2D models.",
                "OK");

            Debug.Log("[AddCubismRenderFeature] CubismRenderPassFeature added to Mobile_Renderer successfully.");
        }
    }
}

using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

public class PrefabWiringValidator
{
    [MenuItem("Mamie Cuisine/Prefab Setup/Validate All Wiring")]
    public static void Validate()
    {
        var issues = new List<string>();
        int checkedCount = 0;

        // Check each known component type
        CheckComponent<Component>("ScreenFlash", new[] { "_flashImage", "_canvas" }, issues, ref checkedCount);
        CheckComponent<Component>("ScreenBorderGlow", new[] { "_glowImage" }, issues, ref checkedCount);
        CheckComponent<Component>("ComboMultiplierDisplay", new[] { "_comboText" }, issues, ref checkedCount);
        CheckComponent<Component>("FloatingTextManager", new[] { "_worldCanvas", "_pool" }, issues, ref checkedCount);
        CheckComponent<Component>("MarketHudUI", new[] { "_movesText", "_basketUI" }, issues, ref checkedCount);
        CheckComponent<Component>("BeverageHudUI", new[] { "_counterPrefab", "_counterContainer" }, issues, ref checkedCount);
        CheckComponent<Component>("PowerUpSlotsHUD", new[] { "_slots" }, issues, ref checkedCount);
        CheckComponent<Component>("BasketUI", new[] { "_rowPrefab", "_ingredientContainer", "_tileSpriteConfig" }, issues, ref checkedCount);
        CheckComponent<Component>("CoteIvoireMapUI", new[] { "_mapPanel", "_mapContent", "_scrollRect", "_mapNodePrefab", "_levelInfoPopupPrefab" }, issues, ref checkedCount);
        CheckComponent<Component>("PowerUpUnlockPopupUI", new[] { "_titleText", "_descriptionText", "_confirmButton", "_panel" }, issues, ref checkedCount);

        // Report
        if (issues.Count == 0)
        {
            Debug.Log($"[PrefabWiringValidator] All {checkedCount} components validated — no null references found!");
            EditorUtility.DisplayDialog("Validation Passed", $"All {checkedCount} components have their references wired correctly.", "OK");
        }
        else
        {
            foreach (var issue in issues)
                Debug.LogWarning(issue);
            EditorUtility.DisplayDialog("Validation Issues", $"Found {issues.Count} issue(s) across {checkedCount} components.\nSee Console for details.", "OK");
        }
    }

    private static void CheckComponent<T>(string typeName, string[] fieldNames, List<string> issues, ref int checkedCount) where T : Component
    {
        // Find type by name across all assemblies
        System.Type type = null;
        foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
        {
            try
            {
                foreach (var t in asm.GetTypes())
                {
                    if (t.Name == typeName && typeof(Component).IsAssignableFrom(t))
                    {
                        type = t;
                        break;
                    }
                }
                if (type != null) break;
            }
            catch { }
        }

        if (type == null) return;

        var components = Object.FindObjectsByType(type, FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var comp in components)
        {
            checkedCount++;
            var so = new SerializedObject(comp);
            foreach (var fieldName in fieldNames)
            {
                var prop = so.FindProperty(fieldName);
                if (prop == null) continue;

                bool isNull = false;
                if (prop.isArray)
                {
                    isNull = prop.arraySize == 0;
                    if (!isNull)
                    {
                        for (int i = 0; i < prop.arraySize; i++)
                        {
                            if (prop.GetArrayElementAtIndex(i).objectReferenceValue == null)
                            {
                                isNull = true;
                                break;
                            }
                        }
                    }
                }
                else if (prop.propertyType == SerializedPropertyType.ObjectReference)
                {
                    isNull = prop.objectReferenceValue == null;
                }

                if (isNull)
                {
                    issues.Add($"[PrefabWiringValidator] {typeName}.{fieldName} is null on '{(comp as Component).gameObject.name}'");
                }
            }
        }
    }
}

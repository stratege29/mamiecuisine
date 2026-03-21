using UnityEditor;
using UnityEngine;
using MamieCuisine.Data;
using System.Collections.Generic;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor tool to bulk-update all 50 dish ScriptableObjects
    /// according to the new dish/ingredient/city table.
    /// Menu: Mamie Cuisine > Tools > Update All Dishes
    /// </summary>
    public static class DishBulkUpdater
    {
        private struct DishEntry
        {
            public string assetName;
            public string dishName;
            public string cityName;
            public string[] ingredients;
        }

        private static readonly DishEntry[] _dishes =
        {
            // === Levels 1-15 (named assets) ===
            new() { assetName = "Dish_Alloco",              dishName = "Alloco",                cityName = "Cocody",           ingredients = new[] { "BananePlantain", "Piment", "Oignon" } },
            new() { assetName = "Dish_Attieke_Poisson",     dishName = "Attieke Poisson",       cityName = "Treichville",      ingredients = new[] { "Attieke", "Poisson", "Tomate" } },
            new() { assetName = "Dish_Garba",               dishName = "Garba",                 cityName = "Adjame",           ingredients = new[] { "Attieke", "Thon", "Oignon" } },
            new() { assetName = "Dish_Kedjenou",            dishName = "Kedjenou",              cityName = "Marcory",          ingredients = new[] { "Poulet", "Tomate", "Aubergine" } },
            new() { assetName = "Dish_Placali_sauce_graine",dishName = "Placali sauce graine",  cityName = "Yopougon",         ingredients = new[] { "Placali", "GrainePalme", "PoissonFume" } },
            new() { assetName = "Dish_Foutou_banane",       dishName = "Foutou banane",         cityName = "Daloa",            ingredients = new[] { "BananePlantain", "Manioc", "GrainePalme" } },
            new() { assetName = "Dish_Foutou_igname",       dishName = "Foutou igname",         cityName = "Abobo",            ingredients = new[] { "Igname", "Aubergine", "Poisson" } },
            new() { assetName = "Dish_Riz_gras",            dishName = "Riz gras",              cityName = "Port-Bouet",       ingredients = new[] { "Riz", "Tomate", "Poulet" } },
            new() { assetName = "Dish_Choukouya",           dishName = "Choukouya",             cityName = "Koumassi",         ingredients = new[] { "Viande", "Oignon", "Piment" } },
            new() { assetName = "Dish_Kabato",              dishName = "Kabato",                cityName = "Bouake",           ingredients = new[] { "FarineMais", "Arachide", "PoissonFume" } },
            new() { assetName = "Dish_Poisson_braise",      dishName = "Poisson braise",        cityName = "Vridi",            ingredients = new[] { "Poisson", "Oignon", "Attieke" } },
            new() { assetName = "Dish_Riz_sauce_graine",    dishName = "Riz sauce graine",      cityName = "Man",              ingredients = new[] { "Riz", "GrainePalme", "Crabe" } },
            new() { assetName = "Dish_Sauce_arachide",      dishName = "Sauce arachide",        cityName = "Bondoukou",        ingredients = new[] { "Arachide", "Poulet", "Tomate" } },
            new() { assetName = "Dish_Sauce_claire",        dishName = "Sauce claire",          cityName = "Plateau",          ingredients = new[] { "Poisson", "Tomate", "Piment" } },
            new() { assetName = "Dish_To_sauce_dah",        dishName = "Toh sauce dah",         cityName = "Korhogo",          ingredients = new[] { "FarineMais", "FeuilleDah", "PoissonFume" } },

            // === Levels 16-50 (numbered assets) ===
            new() { assetName = "Dish_16", dishName = "Sauce Djoumble",           cityName = "San-Pedro",        ingredients = new[] { "Djoumble", "Crabe", "GrainePalme" } },
            new() { assetName = "Dish_17", dishName = "Foutou Banane (var.)",     cityName = "Gagnoa",           ingredients = new[] { "BananePlantain", "Manioc", "Aubergine" } },
            new() { assetName = "Dish_18", dishName = "Sauce Graine",             cityName = "Divo",             ingredients = new[] { "GrainePalme", "Viande", "Tomate" } },
            new() { assetName = "Dish_19", dishName = "Poisson Braise (var.)",    cityName = "San-Pedro",        ingredients = new[] { "Poisson", "Oignon", "Tomate" } },
            new() { assetName = "Dish_20", dishName = "Biekosseu",                cityName = "Soubre",           ingredients = new[] { "Tomate", "PoissonFume", "Piment" } },
            new() { assetName = "Dish_21", dishName = "Placali Sauce Kope",       cityName = "Gagnoa",           ingredients = new[] { "Placali", "Gombo", "PoissonFume" } },
            new() { assetName = "Dish_22", dishName = "Attiessou",                cityName = "Divo",             ingredients = new[] { "FarineMais", "Arachide", "BananePlantain" } },
            new() { assetName = "Dish_23", dishName = "Sauce Aubergine",          cityName = "Soubre",           ingredients = new[] { "Aubergine", "Tomate", "Akpi" } },
            new() { assetName = "Dish_24", dishName = "Kedjenou Escargot",        cityName = "San-Pedro",        ingredients = new[] { "Escargots", "Tomate", "Aubergine" } },
            new() { assetName = "Dish_25", dishName = "Tchep Ivoirien",           cityName = "Gagnoa",           ingredients = new[] { "Riz", "Poisson", "Tomate" } },
            new() { assetName = "Dish_26", dishName = "Toh (var.)",               cityName = "Odienne",          ingredients = new[] { "FarineMais", "Gombo", "Viande" } },
            new() { assetName = "Dish_27", dishName = "Kabato (var.)",            cityName = "Boundiali",        ingredients = new[] { "FarineMais", "Arachide", "Oignon" } },
            new() { assetName = "Dish_28", dishName = "Sauce Arachide (var.)",    cityName = "Ferkessedougou",   ingredients = new[] { "Arachide", "Poulet", "Tomate" } },
            new() { assetName = "Dish_29", dishName = "Riz Gras du Nord",         cityName = "Korhogo",          ingredients = new[] { "Riz", "Viande", "Oignon" } },
            new() { assetName = "Dish_30", dishName = "Deguee",                   cityName = "Odienne",          ingredients = new[] { "FarineMil", "Lait", "Sucre" } },
            new() { assetName = "Dish_31", dishName = "Foufou Igname",            cityName = "Bondoukou",        ingredients = new[] { "Igname", "Gombo", "PoissonFume" } },
            new() { assetName = "Dish_32", dishName = "Soupe Claire du Nord",     cityName = "Ferkessedougou",   ingredients = new[] { "Poulet", "Tomate", "Piment" } },
            new() { assetName = "Dish_33", dishName = "Brochettes Suya",          cityName = "Korhogo",          ingredients = new[] { "Viande", "Arachide", "Oignon" } },
            new() { assetName = "Dish_34", dishName = "Riz Sauce Feuilles",       cityName = "Bondoukou",        ingredients = new[] { "Riz", "FeuillePatate", "PoissonFume" } },
            new() { assetName = "Dish_35", dishName = "Ragout PDT",               cityName = "Boundiali",        ingredients = new[] { "PommeDeTerre", "Tomate", "Poulet" } },
            new() { assetName = "Dish_36", dishName = "Ragout Igname",            cityName = "Yamoussoukro",     ingredients = new[] { "Igname", "Viande", "Tomate" } },
            new() { assetName = "Dish_37", dishName = "Poulet Bicyclette",        cityName = "Bouake",           ingredients = new[] { "Poulet", "Oignon", "Tomate" } },
            new() { assetName = "Dish_38", dishName = "Soupe de Poisson",         cityName = "Abidjan",          ingredients = new[] { "Poisson", "Oignon", "Piment" } },
            new() { assetName = "Dish_39", dishName = "Garba Special",            cityName = "Adjame",           ingredients = new[] { "Thon", "Attieke", "Piment" } },
            new() { assetName = "Dish_40", dishName = "Riz Couche",               cityName = "Treichville",      ingredients = new[] { "Riz", "Tomate", "Oignon" } },
            new() { assetName = "Dish_41", dishName = "Sauce Kplala",             cityName = "Yamoussoukro",     ingredients = new[] { "FeuilleKplala", "PoissonFume", "Crabe" } },
            new() { assetName = "Dish_42", dishName = "Foutou Sauce Kope",        cityName = "Bouake",           ingredients = new[] { "BananePlantain", "Gombo", "PoissonFume" } },
            new() { assetName = "Dish_43", dishName = "Poisson Fume Grille",      cityName = "Sassandra",        ingredients = new[] { "PoissonFume", "Oignon", "Tomate" } },
            new() { assetName = "Dish_44", dishName = "Alloco Grand Modele",      cityName = "Cocody",           ingredients = new[] { "BananePlantain", "Piment", "Poisson" } },
            new() { assetName = "Dish_45", dishName = "Kedjenou Royal",           cityName = "Bouake",           ingredients = new[] { "Poulet", "Aubergine", "Tomate" } },
            new() { assetName = "Dish_46", dishName = "Placali Festival",         cityName = "Plateau",          ingredients = new[] { "Placali", "GrainePalme", "Crabe" } },
            new() { assetName = "Dish_47", dishName = "Attiessou Deluxe",         cityName = "Grand-Bassam",     ingredients = new[] { "FarineMais", "Arachide", "Lait" } },
            new() { assetName = "Dish_48", dishName = "Sauce Legumes Speciale",   cityName = "Marcory",          ingredients = new[] { "Chou", "Carotte", "Viande" } },
            new() { assetName = "Dish_49", dishName = "Riz Festival",             cityName = "Yamoussoukro",     ingredients = new[] { "Riz", "Poulet", "Tomate" } },
            new() { assetName = "Dish_50", dishName = "APF",                      cityName = "Abidjan",          ingredients = new[] { "PoissonFume", "Attieke", "Tomate" } },
        };

        // Old duplicate assets that also need updating
        private static readonly Dictionary<string, int> _duplicateAssetToLevel = new()
        {
            { "Alloco", 0 },              // same as Dish_Alloco (level 1)
            { "AttiekePoisson", 1 },       // same as Dish_Attieke_Poisson (level 2)
            { "Garba", 2 },                // same as Dish_Garba (level 3)
            { "Kedjenou", 3 },             // same as Dish_Kedjenou (level 4)
            { "PlacaliSauceGraine", 4 },   // same as Dish_Placali_sauce_graine (level 5)
            { "FoutouBanane", 5 },         // same as Dish_Foutou_banane (level 6)
        };

        [MenuItem("Mamie Cuisine/Tools/Update All Dishes")]
        private static void UpdateAllDishes()
        {
            int updated = 0;
            int errors = 0;
            var validationErrors = new List<string>();

            // Update main dish assets
            foreach (var entry in _dishes)
            {
                string[] guids = AssetDatabase.FindAssets($"t:SO_DishData {entry.assetName}",
                    new[] { "Assets/_Project/ScriptableObjects/Dishes" });

                SO_DishData dish = null;
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (path.EndsWith($"/{entry.assetName}.asset"))
                    {
                        dish = AssetDatabase.LoadAssetAtPath<SO_DishData>(path);
                        break;
                    }
                }

                if (dish == null)
                {
                    Debug.LogError($"[DishBulkUpdater] Asset not found: {entry.assetName}");
                    errors++;
                    continue;
                }

                dish.dishName = entry.dishName;
                dish.cityName = entry.cityName;
                dish.requiredIngredients = new List<string>(entry.ingredients);

                // Validate ingredients parse to valid TileType
                foreach (string ing in entry.ingredients)
                {
                    if (!System.Enum.TryParse<MamieCuisine.Gameplay.TileType>(ing, out var tileType)
                        || !MamieCuisine.Gameplay.TileTypeHelper.IsIngredient(tileType))
                    {
                        validationErrors.Add($"{entry.assetName}: ingredient '{ing}' is not a valid ingredient TileType");
                    }
                }

                EditorUtility.SetDirty(dish);
                updated++;
            }

            // Update duplicate assets
            foreach (var kvp in _duplicateAssetToLevel)
            {
                string[] guids = AssetDatabase.FindAssets($"t:SO_DishData {kvp.Key}",
                    new[] { "Assets/_Project/ScriptableObjects/Dishes" });

                SO_DishData dish = null;
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (path.EndsWith($"/{kvp.Key}.asset"))
                    {
                        dish = AssetDatabase.LoadAssetAtPath<SO_DishData>(path);
                        break;
                    }
                }

                if (dish == null) continue; // Duplicates are optional

                var entry = _dishes[kvp.Value];
                dish.dishName = entry.dishName;
                dish.cityName = entry.cityName;
                dish.requiredIngredients = new List<string>(entry.ingredients);

                EditorUtility.SetDirty(dish);
                updated++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (validationErrors.Count > 0)
            {
                Debug.LogError($"[DishBulkUpdater] Validation errors:\n{string.Join("\n", validationErrors)}");
            }

            Debug.Log($"[DishBulkUpdater] Done. Updated {updated} dishes, {errors} errors, {validationErrors.Count} validation warnings.");
            EditorUtility.DisplayDialog("Dish Bulk Updater",
                $"Updated {updated} dishes.\n{errors} errors.\n{validationErrors.Count} validation warnings.\n\nSee console for details.",
                "OK");
        }

        [MenuItem("Mamie Cuisine/Tools/Validate Dish Ingredients")]
        private static void ValidateDishIngredients()
        {
            string[] guids = AssetDatabase.FindAssets("t:SO_DishData",
                new[] { "Assets/_Project/ScriptableObjects/Dishes" });

            int total = 0;
            int valid = 0;
            var issues = new List<string>();

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var dish = AssetDatabase.LoadAssetAtPath<SO_DishData>(path);
                if (dish == null) continue;

                total++;
                bool dishValid = true;

                if (dish.requiredIngredients == null || dish.requiredIngredients.Count != 3)
                {
                    issues.Add($"{dish.name}: has {dish.requiredIngredients?.Count ?? 0} ingredients (expected 3)");
                    dishValid = false;
                }
                else
                {
                    foreach (string ing in dish.requiredIngredients)
                    {
                        if (!System.Enum.TryParse<MamieCuisine.Gameplay.TileType>(ing, out var tileType))
                        {
                            issues.Add($"{dish.name}: ingredient '{ing}' does not parse to TileType");
                            dishValid = false;
                        }
                        else if (!MamieCuisine.Gameplay.TileTypeHelper.IsIngredient(tileType))
                        {
                            issues.Add($"{dish.name}: ingredient '{ing}' (TileType.{tileType}) is not classified as ingredient");
                            dishValid = false;
                        }
                    }
                }

                if (dishValid) valid++;
            }

            string summary = $"Validated {total} dishes: {valid} valid, {total - valid} with issues.";
            if (issues.Count > 0)
            {
                Debug.LogWarning($"[DishValidator] {summary}\n{string.Join("\n", issues)}");
            }
            else
            {
                Debug.Log($"[DishValidator] {summary} All dishes are valid!");
            }

            EditorUtility.DisplayDialog("Dish Ingredient Validator", summary, "OK");
        }
    }
}

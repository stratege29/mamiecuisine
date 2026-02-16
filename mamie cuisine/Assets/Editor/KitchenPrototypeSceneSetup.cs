using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using MamieCuisine.Gameplay;
using MamieCuisine.UI;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Automated scene setup for KitchenPrototype.
    /// Creates all GameObjects, adds components, and wires up SerializeField references.
    /// Usage: Menu > Mamie Cuisine > Setup Kitchen Prototype Scene
    /// </summary>
    public class KitchenPrototypeSceneSetup : EditorWindow
    {
        [MenuItem("Mamie Cuisine/Setup Kitchen Prototype Scene")]
        public static void SetupScene()
        {
            if (!EditorUtility.DisplayDialog(
                "Setup Kitchen Prototype Scene",
                "This will create a new scene 'KitchenPrototype' with all kitchen components.\n\nContinue?",
                "Yes", "Cancel"))
            {
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            Debug.Log("[KitchenPrototype] Creating scene...");

            SetupCamera();
            var kitchenManagerObj = SetupKitchenGameManager();
            var gridControllerObj = SetupGridController(kitchenManagerObj);
            var canvas = SetupCanvas();
            var fireGaugeObj = SetupFireGaugeUI(canvas);
            var recipeTrackerObj = SetupRecipeTrackerUI(canvas);
            var activeBonusObj = SetupActiveBonusUI(canvas);

            // Wire UI objects to KitchenGameManager
            WireUIToManager(kitchenManagerObj, fireGaugeObj, recipeTrackerObj, activeBonusObj);

            // Save scene
            string scenePath = "Assets/Scenes/KitchenPrototype.unity";
            EnsureDirectoryExists("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, scenePath);

            Debug.Log($"[KitchenPrototype] Scene created successfully at: {scenePath}");
            Debug.Log("[KitchenPrototype] Next steps:");
            Debug.Log("1. Ensure TileView prefab exists at Assets/_Project/TileView.prefab");
            Debug.Log("2. Assign TileView prefab to GridController if not auto-detected");
            Debug.Log("3. Enter Play Mode to test!");

            EditorUtility.DisplayDialog(
                "Scene Created!",
                "KitchenPrototype scene created successfully!\n\n" +
                "Next steps:\n" +
                "1. Ensure TileView prefab exists\n" +
                "2. Enter Play Mode to test\n" +
                "3. Swipe to create recipe matches (3 different ingredients)",
                "OK");
        }

        // =============================================
        // Camera
        // =============================================

        private static void SetupCamera()
        {
            var camera = Camera.main;
            if (camera == null)
            {
                var cameraObj = new GameObject("Main Camera");
                camera = cameraObj.AddComponent<Camera>();
                cameraObj.AddComponent<AudioListener>();
                cameraObj.tag = "MainCamera";
            }

            camera.orthographic = true;
            camera.orthographicSize = 8f;
            camera.transform.position = new Vector3(0, 0, -10);
            camera.backgroundColor = new Color(0.15f, 0.1f, 0.05f); // Dark brown for kitchen

            Debug.Log("[KitchenPrototype] Camera configured");
        }

        // =============================================
        // KitchenGameManager
        // =============================================

        private static GameObject SetupKitchenGameManager()
        {
            var obj = new GameObject("KitchenGameManager");
            var manager = obj.AddComponent<KitchenGameManager>();

            SerializedObject so = new SerializedObject(manager);

            var dishNameProp = so.FindProperty("_dishName");
            if (dishNameProp != null) dishNameProp.stringValue = "Garba";

            var dishTargetProp = so.FindProperty("_dishTargetCount");
            if (dishTargetProp != null) dishTargetProp.intValue = 5;

            var fireStartProp = so.FindProperty("_fireStartValue");
            if (fireStartProp != null) fireStartProp.floatValue = 50f;

            // Recipe: Tomate, Oignon, Ail
            // Use intValue (not enumValueIndex) because TileType has gaps (7->10, 14->20)
            var recipeProp = so.FindProperty("_recipeIngredients");
            if (recipeProp != null)
            {
                recipeProp.arraySize = 3;
                recipeProp.GetArrayElementAtIndex(0).intValue = (int)TileType.Tomate;
                recipeProp.GetArrayElementAtIndex(1).intValue = (int)TileType.Oignon;
                recipeProp.GetArrayElementAtIndex(2).intValue = (int)TileType.Ail;
            }

            // Test basket ingredients
            var basketIngProp = so.FindProperty("_testBasketIngredients");
            if (basketIngProp != null)
            {
                basketIngProp.arraySize = 3;
                basketIngProp.GetArrayElementAtIndex(0).stringValue = "Tomate";
                basketIngProp.GetArrayElementAtIndex(1).stringValue = "Oignon";
                basketIngProp.GetArrayElementAtIndex(2).stringValue = "Ail";
            }

            var basketCountsProp = so.FindProperty("_testBasketCounts");
            if (basketCountsProp != null)
            {
                basketCountsProp.arraySize = 3;
                basketCountsProp.GetArrayElementAtIndex(0).intValue = 5;
                basketCountsProp.GetArrayElementAtIndex(1).intValue = 5;
                basketCountsProp.GetArrayElementAtIndex(2).intValue = 5;
            }

            // Ingredient rarity
            var rarityStartProp = so.FindProperty("_ingredientRarityStart");
            if (rarityStartProp != null) rarityStartProp.floatValue = 0.25f;

            var rarityMinProp = so.FindProperty("_ingredientRarityMin");
            if (rarityMinProp != null) rarityMinProp.floatValue = 0.1f;

            var rarityDecayProp = so.FindProperty("_ingredientRarityDecayRate");
            if (rarityDecayProp != null) rarityDecayProp.floatValue = 0.001f;

            so.ApplyModifiedPropertiesWithoutUndo();

            Debug.Log("[KitchenPrototype] KitchenGameManager created");
            return obj;
        }

        // =============================================
        // GridController (child of KitchenGameManager)
        // =============================================

        private static GameObject SetupGridController(GameObject parent)
        {
            var obj = new GameObject("GridController");
            obj.transform.SetParent(parent.transform);

            var controller = obj.AddComponent<GridController>();

            SerializedObject so = new SerializedObject(controller);

            var colsProp = so.FindProperty("_cols");
            if (colsProp != null) colsProp.intValue = 6; // Kitchen: 6 cols

            var rowsProp = so.FindProperty("_rows");
            if (rowsProp != null) rowsProp.intValue = 7; // Kitchen: 7 rows

            var numTileTypesProp = so.FindProperty("_numTileTypes");
            if (numTileTypesProp != null) numTileTypesProp.intValue = 3;

            var cellSizeProp = so.FindProperty("_cellSize");
            if (cellSizeProp != null) cellSizeProp.floatValue = 0.8f;

            var cellSpacingProp = so.FindProperty("_cellSpacing");
            if (cellSpacingProp != null) cellSpacingProp.floatValue = 0.05f;

            var inputQueuingProp = so.FindProperty("_enableInputQueuing");
            if (inputQueuingProp != null) inputQueuingProp.boolValue = true;

            var maxSwipesProp = so.FindProperty("_maxQueuedSwipes");
            if (maxSwipesProp != null) maxSwipesProp.intValue = 3;

            // Try to find TileView prefab
            var tilePrefab = AssetDatabase.LoadAssetAtPath<TileView>("Assets/_Project/TileView.prefab");
            if (tilePrefab != null)
            {
                var tilePrefabProp = so.FindProperty("_tilePrefab");
                if (tilePrefabProp != null) tilePrefabProp.objectReferenceValue = tilePrefab;
                Debug.Log("[KitchenPrototype] TileView prefab found and assigned");
            }
            else
            {
                Debug.LogWarning("[KitchenPrototype] TileView prefab not found at Assets/_Project/TileView.prefab - assign manually");
            }

            so.ApplyModifiedPropertiesWithoutUndo();

            // Wire GridController to parent KitchenGameManager
            SerializedObject parentSO = new SerializedObject(parent.GetComponent<KitchenGameManager>());
            var gridControllerProp = parentSO.FindProperty("_gridController");
            if (gridControllerProp != null) gridControllerProp.objectReferenceValue = controller;
            parentSO.ApplyModifiedPropertiesWithoutUndo();

            Debug.Log("[KitchenPrototype] GridController created (6x7) and wired");
            return obj;
        }

        // =============================================
        // Canvas + EventSystem
        // =============================================

        private static GameObject SetupCanvas()
        {
            var obj = new GameObject("Canvas");
            var canvas = obj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = obj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            obj.AddComponent<GraphicRaycaster>();

            // EventSystem
            if (GameObject.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var eventSystemObj = new GameObject("EventSystem");
                eventSystemObj.AddComponent<UnityEngine.EventSystems.EventSystem>();

                var inputModuleType = System.Type.GetType(
                    "UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
                if (inputModuleType != null)
                {
                    eventSystemObj.AddComponent(inputModuleType);
                    Debug.Log("[KitchenPrototype] Using InputSystemUIInputModule");
                }
                else
                {
                    eventSystemObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
                    Debug.LogWarning("[KitchenPrototype] Using legacy StandaloneInputModule");
                }
            }

            Debug.Log("[KitchenPrototype] Canvas created");
            return obj;
        }

        // =============================================
        // FireGaugeUI (left side vertical bar)
        // =============================================

        private static GameObject SetupFireGaugeUI(GameObject canvas)
        {
            var obj = new GameObject("FireGaugeUI");
            obj.AddComponent<RectTransform>();
            obj.transform.SetParent(canvas.transform, false);

            var rectTransform = obj.GetComponent<RectTransform>();
            rectTransform.anchorMin = new Vector2(0, 0.2f);
            rectTransform.anchorMax = new Vector2(0, 0.8f);
            rectTransform.pivot = new Vector2(0, 0.5f);
            rectTransform.anchoredPosition = new Vector2(20, 0);
            rectTransform.sizeDelta = new Vector2(60, 0);

            var fireGaugeUI = obj.AddComponent<FireGaugeUI>();

            // Bar Background
            var bgObj = new GameObject("BarBackground");
            bgObj.transform.SetParent(obj.transform, false);
            var bgImage = bgObj.AddComponent<Image>();
            bgImage.color = new Color(0.15f, 0.15f, 0.15f, 0.9f);
            var bgRect = bgObj.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.sizeDelta = Vector2.zero;

            // Fill Image (vertical fill)
            var fillObj = new GameObject("FillImage");
            fillObj.transform.SetParent(obj.transform, false);
            var fillImage = fillObj.AddComponent<Image>();
            fillImage.color = new Color(1f, 0.8f, 0.2f); // Yellow (Ok zone start)
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Vertical;
            fillImage.fillAmount = 0.5f;
            var fillRect = fillObj.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0.1f, 0.02f);
            fillRect.anchorMax = new Vector2(0.9f, 0.98f);
            fillRect.sizeDelta = Vector2.zero;

            // Danger Overlay
            var dangerObj = new GameObject("DangerOverlay");
            dangerObj.transform.SetParent(obj.transform, false);
            var dangerImage = dangerObj.AddComponent<Image>();
            dangerImage.color = new Color(1f, 0f, 0f, 0.3f);
            var dangerRect = dangerObj.GetComponent<RectTransform>();
            dangerRect.anchorMin = Vector2.zero;
            dangerRect.anchorMax = Vector2.one;
            dangerRect.sizeDelta = Vector2.zero;
            dangerObj.SetActive(false);

            // Multiplier Text (right of bar)
            var multObj = new GameObject("MultiplierText");
            multObj.transform.SetParent(obj.transform, false);
            var multText = multObj.AddComponent<Text>();
            multText.text = "x1";
            multText.fontSize = 20;
            multText.alignment = TextAnchor.MiddleCenter;
            multText.color = Color.white;
            multText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var multRect = multObj.GetComponent<RectTransform>();
            multRect.anchorMin = new Vector2(0, 1);
            multRect.anchorMax = new Vector2(1, 1);
            multRect.pivot = new Vector2(0.5f, 0);
            multRect.anchoredPosition = new Vector2(0, 5);
            multRect.sizeDelta = new Vector2(0, 30);

            // Percent Text (below bar)
            var pctObj = new GameObject("PercentText");
            pctObj.transform.SetParent(obj.transform, false);
            var pctText = pctObj.AddComponent<Text>();
            pctText.text = "50%";
            pctText.fontSize = 16;
            pctText.alignment = TextAnchor.MiddleCenter;
            pctText.color = Color.white;
            pctText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var pctRect = pctObj.GetComponent<RectTransform>();
            pctRect.anchorMin = new Vector2(0, 0);
            pctRect.anchorMax = new Vector2(1, 0);
            pctRect.pivot = new Vector2(0.5f, 1);
            pctRect.anchoredPosition = new Vector2(0, -5);
            pctRect.sizeDelta = new Vector2(0, 25);

            // Wire SerializeFields
            SerializedObject so = new SerializedObject(fireGaugeUI);

            var fillProp = so.FindProperty("_fillImage");
            if (fillProp != null) fillProp.objectReferenceValue = fillImage;

            var bgProp = so.FindProperty("_backgroundImage");
            if (bgProp != null) bgProp.objectReferenceValue = bgImage;

            var dangerProp = so.FindProperty("_dangerOverlay");
            if (dangerProp != null) dangerProp.objectReferenceValue = dangerImage;

            var multProp = so.FindProperty("_multiplierText");
            if (multProp != null) multProp.objectReferenceValue = multText;

            var pctProp = so.FindProperty("_percentText");
            if (pctProp != null) pctProp.objectReferenceValue = pctText;

            so.ApplyModifiedPropertiesWithoutUndo();

            Debug.Log("[KitchenPrototype] FireGaugeUI created and wired");
            return obj;
        }

        // =============================================
        // RecipeTrackerUI (top center)
        // =============================================

        private static GameObject SetupRecipeTrackerUI(GameObject canvas)
        {
            var obj = new GameObject("RecipeTrackerUI");
            obj.transform.SetParent(canvas.transform, false);

            var bgImage = obj.AddComponent<Image>();
            bgImage.color = new Color(0.1f, 0.1f, 0.1f, 0.8f);

            var rectTransform = obj.GetComponent<RectTransform>();
            rectTransform.anchorMin = new Vector2(0.15f, 1);
            rectTransform.anchorMax = new Vector2(0.85f, 1);
            rectTransform.pivot = new Vector2(0.5f, 1);
            rectTransform.anchoredPosition = new Vector2(0, -20);
            rectTransform.sizeDelta = new Vector2(0, 120);

            var recipeTrackerUI = obj.AddComponent<RecipeTrackerUI>();

            // Ingredient icons (3 colored squares)
            Color[] iconColors = new Color[]
            {
                TileTypeHelper.GetColorForType(TileType.Tomate),
                TileTypeHelper.GetColorForType(TileType.Oignon),
                TileTypeHelper.GetColorForType(TileType.Ail)
            };

            Image[] icons = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var iconObj = new GameObject($"IngredientIcon{i}");
                iconObj.transform.SetParent(obj.transform, false);
                var icon = iconObj.AddComponent<Image>();
                icon.color = iconColors[i];
                var iconRect = iconObj.GetComponent<RectTransform>();
                float xPos = 0.15f + i * 0.25f; // Spread across top
                iconRect.anchorMin = new Vector2(xPos, 0.55f);
                iconRect.anchorMax = new Vector2(xPos, 0.55f);
                iconRect.pivot = new Vector2(0.5f, 0.5f);
                iconRect.anchoredPosition = Vector2.zero;
                iconRect.sizeDelta = new Vector2(40, 40);
                icons[i] = icon;
            }

            // Dish Name Text
            var nameObj = new GameObject("DishNameText");
            nameObj.transform.SetParent(obj.transform, false);
            var nameText = nameObj.AddComponent<Text>();
            nameText.text = "Garba";
            nameText.fontSize = 22;
            nameText.alignment = TextAnchor.MiddleCenter;
            nameText.color = Color.white;
            nameText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var nameRect = nameObj.GetComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0, 0);
            nameRect.anchorMax = new Vector2(0.5f, 0.45f);
            nameRect.sizeDelta = Vector2.zero;

            // Dish Counter Text
            var counterObj = new GameObject("DishCounterText");
            counterObj.transform.SetParent(obj.transform, false);
            var counterText = counterObj.AddComponent<Text>();
            counterText.text = "0/5";
            counterText.fontSize = 28;
            counterText.fontStyle = FontStyle.Bold;
            counterText.alignment = TextAnchor.MiddleCenter;
            counterText.color = Color.yellow;
            counterText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var counterRect = counterObj.GetComponent<RectTransform>();
            counterRect.anchorMin = new Vector2(0.5f, 0);
            counterRect.anchorMax = new Vector2(1, 0.45f);
            counterRect.sizeDelta = Vector2.zero;

            // Wire SerializeFields
            SerializedObject so = new SerializedObject(recipeTrackerUI);

            var icon0Prop = so.FindProperty("_ingredientIcon0");
            if (icon0Prop != null) icon0Prop.objectReferenceValue = icons[0];

            var icon1Prop = so.FindProperty("_ingredientIcon1");
            if (icon1Prop != null) icon1Prop.objectReferenceValue = icons[1];

            var icon2Prop = so.FindProperty("_ingredientIcon2");
            if (icon2Prop != null) icon2Prop.objectReferenceValue = icons[2];

            var dishCounterProp = so.FindProperty("_dishCounterText");
            if (dishCounterProp != null) dishCounterProp.objectReferenceValue = counterText;

            var dishNameProp = so.FindProperty("_dishNameText");
            if (dishNameProp != null) dishNameProp.objectReferenceValue = nameText;

            so.ApplyModifiedPropertiesWithoutUndo();

            Debug.Log("[KitchenPrototype] RecipeTrackerUI created and wired");
            return obj;
        }

        // =============================================
        // ActiveBonusUI (top right)
        // =============================================

        private static GameObject SetupActiveBonusUI(GameObject canvas)
        {
            var obj = new GameObject("ActiveBonusUI");
            obj.AddComponent<RectTransform>();
            obj.transform.SetParent(canvas.transform, false);

            var rectTransform = obj.GetComponent<RectTransform>();
            rectTransform.anchorMin = new Vector2(1, 1);
            rectTransform.anchorMax = new Vector2(1, 1);
            rectTransform.pivot = new Vector2(1, 1);
            rectTransform.anchoredPosition = new Vector2(-20, -20);
            rectTransform.sizeDelta = new Vector2(150, 160);

            var activeBonusUI = obj.AddComponent<ActiveBonusUI>();

            // --- Maggi Badge ---
            var maggiBadge = new GameObject("MaggiBadge");
            maggiBadge.transform.SetParent(obj.transform, false);
            var maggiBadgeImage = maggiBadge.AddComponent<Image>();
            maggiBadgeImage.color = new Color(1f, 0.843f, 0f, 0.9f); // Gold
            var maggiBadgeRect = maggiBadge.GetComponent<RectTransform>();
            maggiBadgeRect.anchorMin = new Vector2(0, 0.55f);
            maggiBadgeRect.anchorMax = new Vector2(1, 1);
            maggiBadgeRect.sizeDelta = Vector2.zero;
            maggiBadge.SetActive(false);

            var maggiLabelObj = new GameObject("MaggiLabel");
            maggiLabelObj.transform.SetParent(maggiBadge.transform, false);
            var maggiLabel = maggiLabelObj.AddComponent<Text>();
            maggiLabel.text = "NEXT x2";
            maggiLabel.fontSize = 20;
            maggiLabel.fontStyle = FontStyle.Bold;
            maggiLabel.alignment = TextAnchor.MiddleCenter;
            maggiLabel.color = new Color(0.3f, 0.15f, 0f); // Dark brown on gold
            maggiLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var maggiLabelRect = maggiLabelObj.GetComponent<RectTransform>();
            maggiLabelRect.anchorMin = Vector2.zero;
            maggiLabelRect.anchorMax = Vector2.one;
            maggiLabelRect.sizeDelta = Vector2.zero;

            // --- Piment Badge ---
            var pimentBadge = new GameObject("PimentBadge");
            pimentBadge.transform.SetParent(obj.transform, false);
            var pimentBadgeImage = pimentBadge.AddComponent<Image>();
            pimentBadgeImage.color = new Color(1f, 0.271f, 0f, 0.9f); // Hot orange
            var pimentBadgeRect = pimentBadge.GetComponent<RectTransform>();
            pimentBadgeRect.anchorMin = new Vector2(0, 0);
            pimentBadgeRect.anchorMax = new Vector2(1, 0.5f);
            pimentBadgeRect.sizeDelta = Vector2.zero;
            pimentBadge.SetActive(false);

            var pimentLabelObj = new GameObject("PimentLabel");
            pimentLabelObj.transform.SetParent(pimentBadge.transform, false);
            var pimentLabel = pimentLabelObj.AddComponent<Text>();
            pimentLabel.text = "x2";
            pimentLabel.fontSize = 22;
            pimentLabel.fontStyle = FontStyle.Bold;
            pimentLabel.alignment = TextAnchor.MiddleCenter;
            pimentLabel.color = Color.white;
            pimentLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var pimentLabelRect = pimentLabelObj.GetComponent<RectTransform>();
            pimentLabelRect.anchorMin = new Vector2(0, 0.5f);
            pimentLabelRect.anchorMax = new Vector2(1, 1);
            pimentLabelRect.sizeDelta = Vector2.zero;

            var timerObj = new GameObject("TimerText");
            timerObj.transform.SetParent(pimentBadge.transform, false);
            var timerText = timerObj.AddComponent<Text>();
            timerText.text = "8.0s";
            timerText.fontSize = 16;
            timerText.alignment = TextAnchor.MiddleCenter;
            timerText.color = Color.white;
            timerText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var timerRect = timerObj.GetComponent<RectTransform>();
            timerRect.anchorMin = new Vector2(0, 0.25f);
            timerRect.anchorMax = new Vector2(1, 0.5f);
            timerRect.sizeDelta = Vector2.zero;

            var fillBarObj = new GameObject("FillBar");
            fillBarObj.transform.SetParent(pimentBadge.transform, false);
            var fillBar = fillBarObj.AddComponent<Image>();
            fillBar.color = new Color(1f, 0.5f, 0.2f);
            fillBar.type = Image.Type.Filled;
            fillBar.fillMethod = Image.FillMethod.Horizontal;
            fillBar.fillAmount = 1f;
            var fillBarRect = fillBarObj.GetComponent<RectTransform>();
            fillBarRect.anchorMin = new Vector2(0.05f, 0.05f);
            fillBarRect.anchorMax = new Vector2(0.95f, 0.2f);
            fillBarRect.sizeDelta = Vector2.zero;

            // Wire SerializeFields
            SerializedObject so = new SerializedObject(activeBonusUI);

            var maggiBadgeProp = so.FindProperty("_maggiBadge");
            if (maggiBadgeProp != null) maggiBadgeProp.objectReferenceValue = maggiBadge;

            var maggiLabelProp = so.FindProperty("_maggiLabel");
            if (maggiLabelProp != null) maggiLabelProp.objectReferenceValue = maggiLabel;

            var pimentBadgeProp = so.FindProperty("_pimentBadge");
            if (pimentBadgeProp != null) pimentBadgeProp.objectReferenceValue = pimentBadge;

            var pimentLabelProp = so.FindProperty("_pimentLabel");
            if (pimentLabelProp != null) pimentLabelProp.objectReferenceValue = pimentLabel;

            var pimentTimerProp = so.FindProperty("_pimentTimerText");
            if (pimentTimerProp != null) pimentTimerProp.objectReferenceValue = timerText;

            var pimentFillProp = so.FindProperty("_pimentFillBar");
            if (pimentFillProp != null) pimentFillProp.objectReferenceValue = fillBar;

            so.ApplyModifiedPropertiesWithoutUndo();

            Debug.Log("[KitchenPrototype] ActiveBonusUI created and wired");
            return obj;
        }

        // =============================================
        // Wire UI objects to KitchenGameManager
        // =============================================

        private static void WireUIToManager(
            GameObject managerObj, GameObject fireGaugeObj,
            GameObject recipeTrackerObj, GameObject activeBonusObj)
        {
            var manager = managerObj.GetComponent<KitchenGameManager>();
            SerializedObject so = new SerializedObject(manager);

            var fireGaugeProp = so.FindProperty("_fireGaugeUIObject");
            if (fireGaugeProp != null) fireGaugeProp.objectReferenceValue = fireGaugeObj;

            var recipeTrackerProp = so.FindProperty("_recipeTrackerUIObject");
            if (recipeTrackerProp != null) recipeTrackerProp.objectReferenceValue = recipeTrackerObj;

            var activeBonusProp = so.FindProperty("_activeBonusUIObject");
            if (activeBonusProp != null) activeBonusProp.objectReferenceValue = activeBonusObj;

            so.ApplyModifiedPropertiesWithoutUndo();

            Debug.Log("[KitchenPrototype] UI objects wired to KitchenGameManager");
        }

        // =============================================
        // Utilities
        // =============================================

        private static void EnsureDirectoryExists(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                string parent = System.IO.Path.GetDirectoryName(path);
                string folder = System.IO.Path.GetFileName(path);
                if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                {
                    EnsureDirectoryExists(parent);
                }
                AssetDatabase.CreateFolder(parent, folder);
            }
        }
    }
}

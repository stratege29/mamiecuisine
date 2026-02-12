using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using MamieCuisine.Gameplay;
using MamieCuisine.UI;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Automated scene setup for MarketPrototype.
    /// Creates all GameObjects, adds components, and wires up references.
    /// Usage: Menu > Mamie Cuisine > Setup Market Prototype Scene
    /// </summary>
    public class MarketPrototypeSceneSetup : EditorWindow
    {
        [MenuItem("Mamie Cuisine/Setup Market Prototype Scene")]
        public static void SetupScene()
        {
            if (!EditorUtility.DisplayDialog(
                "Setup Market Prototype Scene",
                "This will create a new scene 'MarketPrototype' with all components.\n\nContinue?",
                "Yes", "Cancel"))
            {
                return;
            }

            // Create new scene
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            Debug.Log("[MarketPrototype] Creating scene...");

            // Setup scene components
            SetupCamera();
            var marketGameManager = SetupMarketGameManager();
            var gridController = SetupGridController(marketGameManager);
            var canvas = SetupCanvas();
            SetupBasketUI(canvas, marketGameManager);
            SetupBudgetUI(canvas, marketGameManager);
            SetupMarketRecapUI(canvas, marketGameManager);

            // Save scene
            string scenePath = "Assets/Scenes/MarketPrototype.unity";
            EditorSceneManager.SaveScene(scene, scenePath);

            Debug.Log($"[MarketPrototype] Scene created successfully at: {scenePath}");
            Debug.Log("[MarketPrototype] Next steps:");
            Debug.Log("1. Create TileView prefab if not exists");
            Debug.Log("2. Assign TileView prefab to GridController");
            Debug.Log("3. Create UI prefabs for BasketUI and MarketRecapUI ingredient items");
            Debug.Log("4. Enter Play Mode to test!");

            EditorUtility.DisplayDialog(
                "Scene Created!",
                "MarketPrototype scene created successfully!\n\n" +
                "Next steps:\n" +
                "1. Create TileView prefab\n" +
                "2. Assign to GridController\n" +
                "3. Create UI item prefabs\n" +
                "4. Test in Play Mode",
                "OK");
        }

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
            camera.backgroundColor = new Color(0.2f, 0.2f, 0.2f);

            Debug.Log("[MarketPrototype] Camera configured");
        }

        private static GameObject SetupMarketGameManager()
        {
            var obj = new GameObject("MarketGameManager");
            var manager = obj.AddComponent<MarketGameManager>();

            // Configure settings via SerializedObject (with null checks)
            SerializedObject so = new SerializedObject(manager);
            var budgetProp = so.FindProperty("_startingBudget");
            if (budgetProp != null) budgetProp.floatValue = 100f;

            var tileTypesProp = so.FindProperty("_numTileTypes");
            if (tileTypesProp != null) tileTypesProp.intValue = 3;

            so.ApplyModifiedPropertiesWithoutUndo();

            Debug.Log("[MarketPrototype] MarketGameManager created");
            return obj;
        }

        private static GameObject SetupGridController(GameObject parent)
        {
            var obj = new GameObject("GridController");
            obj.transform.SetParent(parent.transform);

            var controller = obj.AddComponent<GridController>();

            // Configure via SerializedObject (with null checks)
            SerializedObject so = new SerializedObject(controller);
            var colsProp = so.FindProperty("_cols");
            if (colsProp != null) colsProp.intValue = 7;

            var rowsProp = so.FindProperty("_rows");
            if (rowsProp != null) rowsProp.intValue = 8;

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

            so.ApplyModifiedPropertiesWithoutUndo();

            // Wire up to parent
            SerializedObject parentSO = new SerializedObject(parent.GetComponent<MarketGameManager>());
            var gridControllerProp = parentSO.FindProperty("_gridController");
            if (gridControllerProp != null) gridControllerProp.objectReferenceValue = controller;
            parentSO.ApplyModifiedPropertiesWithoutUndo();

            Debug.Log("[MarketPrototype] GridController created and wired");
            return obj;
        }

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

            // Ensure EventSystem exists with Input System support
            if (GameObject.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var eventSystemObj = new GameObject("EventSystem");
                eventSystemObj.AddComponent<UnityEngine.EventSystems.EventSystem>();

                // Try to add InputSystemUIInputModule (for new Input System)
                var inputModuleType = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
                if (inputModuleType != null)
                {
                    eventSystemObj.AddComponent(inputModuleType);
                    Debug.Log("[MarketPrototype] Using InputSystemUIInputModule");
                }
                else
                {
                    // Fallback to StandaloneInputModule if Input System package not found
                    eventSystemObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
                    Debug.LogWarning("[MarketPrototype] Using legacy StandaloneInputModule");
                }
            }

            Debug.Log("[MarketPrototype] Canvas created");
            return obj;
        }

        private static GameObject SetupBasketUI(GameObject canvas, GameObject marketGameManager)
        {
            // Create panel
            var obj = new GameObject("BasketUI");
            obj.transform.SetParent(canvas.transform, false);

            var image = obj.AddComponent<Image>();
            image.color = new Color(0.1f, 0.1f, 0.1f, 0.8f);

            var rectTransform = obj.GetComponent<RectTransform>();
            rectTransform.anchorMin = new Vector2(0, 1);
            rectTransform.anchorMax = new Vector2(0, 1);
            rectTransform.pivot = new Vector2(0, 1);
            rectTransform.anchoredPosition = new Vector2(20, -100);
            rectTransform.sizeDelta = new Vector2(350, 600);

            // Add BasketUI component
            var basketUI = obj.AddComponent<BasketUI>();

            // Create Title Text
            var titleObj = new GameObject("TitleText");
            titleObj.transform.SetParent(obj.transform, false);
            var titleText = titleObj.AddComponent<TextMeshProUGUI>();
            titleText.text = "PANIER";
            titleText.fontSize = 32;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.color = Color.white;
            var titleRect = titleObj.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0, 1);
            titleRect.anchorMax = new Vector2(1, 1);
            titleRect.pivot = new Vector2(0.5f, 1);
            titleRect.anchoredPosition = new Vector2(0, -10);
            titleRect.sizeDelta = new Vector2(0, 50);

            // Create Ingredient List Container
            var containerObj = new GameObject("IngredientListContainer");
            containerObj.transform.SetParent(obj.transform, false);
            var containerLayout = containerObj.AddComponent<VerticalLayoutGroup>();
            containerLayout.spacing = 10;
            containerLayout.childAlignment = TextAnchor.UpperCenter;
            containerLayout.childControlWidth = true;
            containerLayout.childControlHeight = false;
            containerLayout.childForceExpandWidth = true;
            containerLayout.childForceExpandHeight = false;
            var containerRect = containerObj.GetComponent<RectTransform>();
            containerRect.anchorMin = new Vector2(0, 0);
            containerRect.anchorMax = new Vector2(1, 1);
            containerRect.pivot = new Vector2(0.5f, 1);
            containerRect.anchoredPosition = new Vector2(0, -70);
            containerRect.sizeDelta = new Vector2(-20, -80);

            // Create ingredient row prefab
            var ingredientRowPrefab = CreateIngredientRowPrefab();

            // Wire up references (with null checks)
            SerializedObject so = new SerializedObject(basketUI);

            var containerProp = so.FindProperty("_ingredientContainer");
            if (containerProp != null)
            {
                containerProp.objectReferenceValue = containerObj.transform;
                Debug.Log("[MarketPrototype] BasketUI._ingredientContainer assigned");
            }

            var prefabProp = so.FindProperty("_ingredientRowPrefab");
            if (prefabProp != null && ingredientRowPrefab != null)
            {
                prefabProp.objectReferenceValue = ingredientRowPrefab;
                Debug.Log("[MarketPrototype] BasketUI._ingredientRowPrefab assigned");
            }

            so.ApplyModifiedPropertiesWithoutUndo();

            // Wire to MarketGameManager
            SerializedObject managerSO = new SerializedObject(marketGameManager.GetComponent<MarketGameManager>());
            var basketUIProp = managerSO.FindProperty("_basketUIObject");
            if (basketUIProp != null) basketUIProp.objectReferenceValue = obj;
            managerSO.ApplyModifiedPropertiesWithoutUndo();

            Debug.Log("[MarketPrototype] BasketUI created and wired");
            return obj;
        }

        private static GameObject CreateIngredientRowPrefab()
        {
            // Create prefab directory if it doesn't exist
            string prefabDir = "Assets/Prefabs/UI";
            if (!AssetDatabase.IsValidFolder(prefabDir))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                    AssetDatabase.CreateFolder("Assets", "Prefabs");
                AssetDatabase.CreateFolder("Assets/Prefabs", "UI");
            }

            string prefabPath = prefabDir + "/IngredientRow.prefab";

            // Check if prefab already exists
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (existing != null)
            {
                Debug.Log($"[MarketPrototype] Using existing ingredient row prefab at {prefabPath}");
                return existing;
            }

            // Create the ingredient row structure
            var rowObj = new GameObject("IngredientRow");
            var rowRect = rowObj.AddComponent<RectTransform>();
            rowRect.sizeDelta = new Vector2(300, 60);

            // Add background image
            var bgImage = rowObj.AddComponent<Image>();
            bgImage.color = new Color(0.2f, 0.2f, 0.2f, 0.5f);

            // Create NameText (left side)
            var nameObj = new GameObject("NameText");
            nameObj.transform.SetParent(rowObj.transform, false);
            var nameText = nameObj.AddComponent<TextMeshProUGUI>();
            nameText.text = "Ingredient";
            nameText.fontSize = 20;
            nameText.alignment = TextAlignmentOptions.Left;
            nameText.color = Color.white;
            var nameRect = nameObj.GetComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0, 0.5f);
            nameRect.anchorMax = new Vector2(0.4f, 0.5f);
            nameRect.pivot = new Vector2(0, 0.5f);
            nameRect.anchoredPosition = new Vector2(10, 0);
            nameRect.sizeDelta = new Vector2(0, 40);

            // Create CountText (right side)
            var countObj = new GameObject("CountText");
            countObj.transform.SetParent(rowObj.transform, false);
            var countText = countObj.AddComponent<TextMeshProUGUI>();
            countText.text = "0/8";
            countText.fontSize = 18;
            countText.alignment = TextAlignmentOptions.Right;
            countText.color = Color.white;
            var countRect = countObj.GetComponent<RectTransform>();
            countRect.anchorMin = new Vector2(0.6f, 0.5f);
            countRect.anchorMax = new Vector2(1, 0.5f);
            countRect.pivot = new Vector2(1, 0.5f);
            countRect.anchoredPosition = new Vector2(-10, 0);
            countRect.sizeDelta = new Vector2(0, 40);

            // Create Slider (bottom)
            var sliderObj = new GameObject("ProgressSlider");
            sliderObj.transform.SetParent(rowObj.transform, false);
            var slider = sliderObj.AddComponent<Slider>();
            slider.minValue = 0;
            slider.maxValue = 8;
            slider.value = 0;
            slider.interactable = false;
            var sliderRect = sliderObj.GetComponent<RectTransform>();
            sliderRect.anchorMin = new Vector2(0.05f, 0);
            sliderRect.anchorMax = new Vector2(0.95f, 0);
            sliderRect.pivot = new Vector2(0.5f, 0);
            sliderRect.anchoredPosition = new Vector2(0, 5);
            sliderRect.sizeDelta = new Vector2(0, 15);

            // Create slider background
            var bgObj = new GameObject("Background");
            bgObj.transform.SetParent(sliderObj.transform, false);
            var bgSliderImage = bgObj.AddComponent<Image>();
            bgSliderImage.color = new Color(0.3f, 0.3f, 0.3f, 0.8f);
            var bgSliderRect = bgObj.GetComponent<RectTransform>();
            bgSliderRect.anchorMin = Vector2.zero;
            bgSliderRect.anchorMax = Vector2.one;
            bgSliderRect.sizeDelta = Vector2.zero;

            // Create fill area
            var fillAreaObj = new GameObject("Fill Area");
            fillAreaObj.transform.SetParent(sliderObj.transform, false);
            var fillAreaRect = fillAreaObj.AddComponent<RectTransform>();
            fillAreaRect.anchorMin = Vector2.zero;
            fillAreaRect.anchorMax = Vector2.one;
            fillAreaRect.sizeDelta = Vector2.zero;

            // Create fill
            var fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(fillAreaObj.transform, false);
            var fillImage = fillObj.AddComponent<Image>();
            fillImage.color = new Color(0.2f, 0.8f, 0.3f, 1f); // Green
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            var fillRect = fillObj.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.sizeDelta = Vector2.zero;

            // Wire up slider references
            slider.fillRect = fillRect;
            slider.targetGraphic = fillImage;

            // Save as prefab
            var prefab = PrefabUtility.SaveAsPrefabAsset(rowObj, prefabPath);
            Object.DestroyImmediate(rowObj); // Clean up temp object

            Debug.Log($"[MarketPrototype] Created ingredient row prefab at {prefabPath}");
            return prefab;
        }

        private static GameObject SetupBudgetUI(GameObject canvas, GameObject marketGameManager)
        {
            // Create panel
            var obj = new GameObject("BudgetUI");
            obj.transform.SetParent(canvas.transform, false);

            var image = obj.AddComponent<Image>();
            image.color = new Color(0.1f, 0.1f, 0.1f, 0.8f);

            var rectTransform = obj.GetComponent<RectTransform>();
            rectTransform.anchorMin = new Vector2(0.5f, 1);
            rectTransform.anchorMax = new Vector2(0.5f, 1);
            rectTransform.pivot = new Vector2(0.5f, 1);
            rectTransform.anchoredPosition = new Vector2(0, -20);
            rectTransform.sizeDelta = new Vector2(300, 100);

            // Add BudgetUI component
            var budgetUI = obj.AddComponent<BudgetUI>();

            // Create Budget Text
            var textObj = new GameObject("BudgetText");
            textObj.transform.SetParent(obj.transform, false);
            var budgetText = textObj.AddComponent<TextMeshProUGUI>();
            budgetText.text = "100";
            budgetText.fontSize = 48;
            budgetText.alignment = TextAlignmentOptions.Center;
            budgetText.color = Color.white;
            var textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;

            // Create Bonus Text (optional)
            var bonusObj = new GameObject("BonusText");
            bonusObj.transform.SetParent(obj.transform, false);
            var bonusText = bonusObj.AddComponent<TextMeshProUGUI>();
            bonusText.text = "+2s (x2)";
            bonusText.fontSize = 24;
            bonusText.alignment = TextAlignmentOptions.Center;
            bonusText.color = Color.yellow;
            var bonusRect = bonusObj.GetComponent<RectTransform>();
            bonusRect.anchorMin = new Vector2(0, 0);
            bonusRect.anchorMax = new Vector2(1, 0);
            bonusRect.pivot = new Vector2(0.5f, 0);
            bonusRect.anchoredPosition = new Vector2(0, 10);
            bonusRect.sizeDelta = new Vector2(0, 30);
            bonusObj.SetActive(false);

            // Wire up references (with null checks)
            SerializedObject so = new SerializedObject(budgetUI);
            var budgetTextProp = so.FindProperty("_budgetText");
            if (budgetTextProp != null) budgetTextProp.objectReferenceValue = budgetText;

            var bonusTextProp = so.FindProperty("_bonusText");
            if (bonusTextProp != null) bonusTextProp.objectReferenceValue = bonusText;

            var normalColorProp = so.FindProperty("_normalColor");
            if (normalColorProp != null) normalColorProp.colorValue = Color.white;

            var lowColorProp = so.FindProperty("_lowColor");
            if (lowColorProp != null) lowColorProp.colorValue = Color.yellow;

            var criticalColorProp = so.FindProperty("_criticalColor");
            if (criticalColorProp != null) criticalColorProp.colorValue = Color.red;

            var lowThresholdProp = so.FindProperty("_lowThreshold");
            if (lowThresholdProp != null) lowThresholdProp.floatValue = 0.3f;

            var criticalThresholdProp = so.FindProperty("_criticalThreshold");
            if (criticalThresholdProp != null) criticalThresholdProp.floatValue = 0.15f;

            so.ApplyModifiedPropertiesWithoutUndo();

            // Wire to MarketGameManager
            SerializedObject managerSO = new SerializedObject(marketGameManager.GetComponent<MarketGameManager>());
            var budgetUIProp = managerSO.FindProperty("_budgetUIObject");
            if (budgetUIProp != null) budgetUIProp.objectReferenceValue = obj;
            managerSO.ApplyModifiedPropertiesWithoutUndo();

            Debug.Log("[MarketPrototype] BudgetUI created and wired");
            return obj;
        }

        private static GameObject SetupMarketRecapUI(GameObject canvas, GameObject marketGameManager)
        {
            // Create full-screen panel
            var obj = new GameObject("MarketRecapUI");
            obj.transform.SetParent(canvas.transform, false);
            obj.SetActive(false); // Hidden by default

            var image = obj.AddComponent<Image>();
            image.color = new Color(0, 0, 0, 0.8f);

            var rectTransform = obj.GetComponent<RectTransform>();
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.sizeDelta = Vector2.zero;

            // Add MarketRecapUI component
            var recapUI = obj.AddComponent<MarketRecapUI>();

            // Create Title Text
            var titleObj = new GameObject("TitleText");
            titleObj.transform.SetParent(obj.transform, false);
            var titleText = titleObj.AddComponent<TextMeshProUGUI>();
            titleText.text = "Marché Terminé";
            titleText.fontSize = 48;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.color = Color.white;
            var titleRect = titleObj.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0, 1);
            titleRect.anchorMax = new Vector2(1, 1);
            titleRect.pivot = new Vector2(0.5f, 1);
            titleRect.anchoredPosition = new Vector2(0, -50);
            titleRect.sizeDelta = new Vector2(0, 60);

            // Create Reason Text
            var reasonObj = new GameObject("ReasonText");
            reasonObj.transform.SetParent(obj.transform, false);
            var reasonText = reasonObj.AddComponent<TextMeshProUGUI>();
            reasonText.text = "Budget épuisé!";
            reasonText.fontSize = 28;
            reasonText.alignment = TextAlignmentOptions.Center;
            reasonText.color = Color.yellow;
            var reasonRect = reasonObj.GetComponent<RectTransform>();
            reasonRect.anchorMin = new Vector2(0, 1);
            reasonRect.anchorMax = new Vector2(1, 1);
            reasonRect.pivot = new Vector2(0.5f, 1);
            reasonRect.anchoredPosition = new Vector2(0, -120);
            reasonRect.sizeDelta = new Vector2(0, 40);

            // Create Ingredient List Container
            var containerObj = new GameObject("IngredientListContainer");
            containerObj.transform.SetParent(obj.transform, false);
            var scrollRect = containerObj.AddComponent<ScrollRect>();
            var containerRect = containerObj.GetComponent<RectTransform>();
            containerRect.anchorMin = new Vector2(0.1f, 0.2f);
            containerRect.anchorMax = new Vector2(0.9f, 0.8f);
            containerRect.sizeDelta = Vector2.zero;

            var contentObj = new GameObject("Content");
            contentObj.transform.SetParent(containerObj.transform, false);
            var contentLayout = contentObj.AddComponent<VerticalLayoutGroup>();
            contentLayout.spacing = 10;
            contentLayout.childAlignment = TextAnchor.UpperCenter;
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = false;
            var contentFitter = contentObj.AddComponent<ContentSizeFitter>();
            contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var contentRect = contentObj.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0, 1);
            contentRect.anchorMax = new Vector2(1, 1);
            contentRect.pivot = new Vector2(0.5f, 1);
            contentRect.sizeDelta = new Vector2(0, 0);

            scrollRect.content = contentRect;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;

            // Create Continue Button
            var buttonObj = new GameObject("ContinueButton");
            buttonObj.transform.SetParent(obj.transform, false);
            var button = buttonObj.AddComponent<Button>();
            var buttonImage = buttonObj.AddComponent<Image>();
            buttonImage.color = new Color(0.2f, 0.7f, 0.2f);
            var buttonRect = buttonObj.GetComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0.3f, 0.05f);
            buttonRect.anchorMax = new Vector2(0.7f, 0.15f);
            buttonRect.sizeDelta = Vector2.zero;

            var buttonTextObj = new GameObject("Text");
            buttonTextObj.transform.SetParent(buttonObj.transform, false);
            var buttonText = buttonTextObj.AddComponent<TextMeshProUGUI>();
            buttonText.text = "CONTINUER";
            buttonText.fontSize = 32;
            buttonText.alignment = TextAlignmentOptions.Center;
            buttonText.color = Color.white;
            var buttonTextRect = buttonTextObj.GetComponent<RectTransform>();
            buttonTextRect.anchorMin = Vector2.zero;
            buttonTextRect.anchorMax = Vector2.one;
            buttonTextRect.sizeDelta = Vector2.zero;

            // Wire up references (with null checks)
            SerializedObject so = new SerializedObject(recapUI);
            var titleProp = so.FindProperty("_titleText");
            if (titleProp != null) titleProp.objectReferenceValue = titleText;

            var reasonProp = so.FindProperty("_reasonText");
            if (reasonProp != null) reasonProp.objectReferenceValue = reasonText;

            var containerProp = so.FindProperty("_ingredientListContainer");
            if (containerProp != null) containerProp.objectReferenceValue = contentObj.transform;

            var buttonProp = so.FindProperty("_continueButton");
            if (buttonProp != null) buttonProp.objectReferenceValue = button;

            var goodColorProp = so.FindProperty("_goodColor");
            if (goodColorProp != null) goodColorProp.colorValue = Color.green;

            var warningColorProp = so.FindProperty("_warningColor");
            if (warningColorProp != null) warningColorProp.colorValue = Color.yellow;

            var missingColorProp = so.FindProperty("_missingColor");
            if (missingColorProp != null) missingColorProp.colorValue = Color.red;

            var warningThresholdProp = so.FindProperty("_warningThreshold");
            if (warningThresholdProp != null) warningThresholdProp.intValue = 3;

            // Note: _ingredientItemPrefab needs to be assigned manually
            so.ApplyModifiedPropertiesWithoutUndo();

            // Wire to MarketGameManager
            SerializedObject managerSO = new SerializedObject(marketGameManager.GetComponent<MarketGameManager>());
            var recapProp = managerSO.FindProperty("_recapScreen");
            if (recapProp != null) recapProp.objectReferenceValue = obj;
            managerSO.ApplyModifiedPropertiesWithoutUndo();

            Debug.Log("[MarketPrototype] MarketRecapUI created and wired");
            return obj;
        }
    }
}

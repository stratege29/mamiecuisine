using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Gameplay;
using MamieCuisine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Automated scene setup for LevelPlay (complete level flow: Market + Kitchen + UI screens).
    /// Creates all GameObjects, adds components, and wires up SerializeField references.
    /// Usage: Menu > Mamie Cuisine > Setup LevelPlay Scene
    /// </summary>
    public class LevelPlaySceneSetup : EditorWindow
    {
        [MenuItem("Mamie Cuisine/Setup LevelPlay Scene")]
        public static void SetupScene()
        {
            if (!EditorUtility.DisplayDialog(
                "Setup LevelPlay Scene",
                "Met a jour la scene courante avec les objets LevelPlay.\n" +
                "Les objets existants sont preserves, les manquants sont crees.\n" +
                "Les references sont re-wirees.\n\n" +
                "Sections:\n" +
                "- Market (7x8), Kitchen (6x7), Mamie Challenge (6x7)\n" +
                "- Intro/Victory/Defeat screens, Mamie Dialogue\n" +
                "- LevelFlowManager\n\n" +
                "Continuer?",
                "Oui", "Annuler"))
            {
                return;
            }

            int createdCount = 0;
            int preservedCount = 0;

            Debug.Log("[LevelPlay] Updating scene (incremental mode)...");

            // Setup camera
            SetupCamera();

            // Core managers (GameManager, LevelManager) - singletons needed for level flow
            SetupCoreManagers();

            // LevelFlowManager
            var (levelFlowManagerObj, lfmCreated) = FindOrCreate("LevelFlowManager");
            EnsureComponent<LevelFlowManager>(levelFlowManagerObj);
            if (lfmCreated) createdCount++; else preservedCount++;

            // Market section
            var (marketSection, marketCreated) = FindOrCreate("MarketSection", levelFlowManagerObj.transform);
            if (marketCreated)
            {
                SetupMarketSection(levelFlowManagerObj, marketSection);
                createdCount++;
            }
            else preservedCount++;
            var marketGameManager = marketSection.transform.Find("MarketGameManager")?.gameObject;

            // Kitchen section
            var (kitchenSection, kitchenCreated) = FindOrCreate("KitchenSection", levelFlowManagerObj.transform);
            if (kitchenCreated)
            {
                SetupKitchenSection(levelFlowManagerObj, kitchenSection);
                createdCount++;
            }
            else preservedCount++;
            var kitchenGameManager = kitchenSection.transform.Find("KitchenGameManager")?.gameObject;

            // Mamie Challenge section
            var (mamieSection, mamieCreated) = FindOrCreate("MamieSection", levelFlowManagerObj.transform);
            if (mamieCreated)
            {
                SetupMamieSection(levelFlowManagerObj, mamieSection);
                createdCount++;
            }
            else preservedCount++;
            var mamieGameManager = mamieSection.transform.Find("MamieChallengeManager")?.gameObject;

            // UI Canvas
            var (uiCanvas, uiCreated) = FindOrCreate("UICanvas");
            if (uiCreated)
            {
                SetupUICanvasContents(uiCanvas);
                createdCount++;
            }
            else preservedCount++;

            // Ensure EventSystem
            SetupEventSystem();

            // Intro screen
            var (introScreen, introCreated) = FindOrCreate("IntroScreen", uiCanvas.transform);
            if (introCreated)
            {
                SetupIntroScreen(uiCanvas, introScreen);
                createdCount++;
            }
            else preservedCount++;

            // Results section
            var (resultsSection, resultsCreated) = FindOrCreate("ResultsSection", uiCanvas.transform);
            if (resultsCreated)
            {
                resultsSection.AddComponent<RectTransform>();
                var resultsRect = resultsSection.GetComponent<RectTransform>();
                resultsRect.anchorMin = Vector2.zero;
                resultsRect.anchorMax = Vector2.one;
                resultsRect.sizeDelta = Vector2.zero;
                resultsSection.SetActive(false);
                createdCount++;
            }
            else preservedCount++;

            // Victory screen
            var (victoryScreen, victoryCreated) = FindOrCreate("VictoryScreen", resultsSection.transform);
            if (victoryCreated)
            {
                SetupVictoryScreen(uiCanvas, victoryScreen);
                victoryScreen.transform.SetParent(resultsSection.transform, false);
                createdCount++;
            }
            else preservedCount++;

            // Defeat screen
            var (defeatScreen, defeatCreated) = FindOrCreate("DefeatScreen", resultsSection.transform);
            if (defeatCreated)
            {
                SetupDefeatScreen(uiCanvas, defeatScreen);
                defeatScreen.transform.SetParent(resultsSection.transform, false);
                createdCount++;
            }
            else preservedCount++;

            // Mamie Dialogue UI
            var (mamieDialogueUI, dialogueCreated) = FindOrCreate("MamieDialogueUI", uiCanvas.transform);
            if (dialogueCreated)
            {
                mamieDialogueUI.AddComponent<RectTransform>();
                var mamieDialogueRect = mamieDialogueUI.GetComponent<RectTransform>();
                mamieDialogueRect.anchorMin = Vector2.zero;
                mamieDialogueRect.anchorMax = Vector2.one;
                mamieDialogueRect.sizeDelta = Vector2.zero;
                EnsureComponent<MamieDialogueUI>(mamieDialogueUI);
                mamieDialogueUI.SetActive(false);
                createdCount++;
            }
            else preservedCount++;

            // Wire all LevelFlowManager references (always)
            WireLevelFlowManager(levelFlowManagerObj, marketSection, kitchenSection,
                marketGameManager, kitchenGameManager, introScreen, resultsSection,
                victoryScreen, defeatScreen, mamieSection, mamieGameManager,
                mamieDialogueUI);

            // Mark scene dirty for user to save
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            string summary = $"LevelPlay scene mise a jour !\n\n" +
                           $"Crees: {createdCount} objets\n" +
                           $"Preserves: {preservedCount} objets existants\n\n" +
                           $"Ctrl+S pour sauvegarder la scene.";

            Debug.Log($"[LevelPlay] Done. Created: {createdCount}, Preserved: {preservedCount}");
            EditorUtility.DisplayDialog("Setup LevelPlay", summary, "OK");
        }

        /// <summary>
        /// Creates a brand new LevelPlay scene from scratch (destroys existing scene).
        /// Use this only when you want a completely fresh start.
        /// </summary>
        [MenuItem("Mamie Cuisine/Setup LevelPlay Scene (Fresh)")]
        public static void SetupNewScene()
        {
            if (!EditorUtility.DisplayDialog(
                "Setup Fresh LevelPlay Scene",
                "ATTENTION: Ceci va CREER UNE NOUVELLE SCENE.\n" +
                "Tous les objets existants seront perdus !\n\n" +
                "Utilisez 'Setup LevelPlay Scene' pour preserver les objets existants.\n\n" +
                "Continuer?",
                "Oui, nouvelle scene", "Annuler"))
            {
                return;
            }

            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Run the incremental setup on the now-empty scene
            // (bypass the dialog since we already confirmed)
            SetupSceneInternal();

            // Save
            string scenePath = "Assets/Scenes/LevelPlay.unity";
            EnsureDirectoryExists("Assets/Scenes");
            EditorSceneManager.SaveScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene(), scenePath);

            Debug.Log($"[LevelPlay] Fresh scene created at: {scenePath}");
        }

        /// <summary>
        /// Internal setup without dialog confirmation (used by SetupNewScene).
        /// </summary>
        private static void SetupSceneInternal()
        {
            int createdCount = 0;
            int preservedCount = 0;

            SetupCamera();

            var (levelFlowManagerObj, _) = FindOrCreate("LevelFlowManager");
            EnsureComponent<LevelFlowManager>(levelFlowManagerObj);
            createdCount++;

            var (marketSection, _) = FindOrCreate("MarketSection", levelFlowManagerObj.transform);
            SetupMarketSection(levelFlowManagerObj, marketSection);
            createdCount++;
            var marketGameManager = marketSection.transform.Find("MarketGameManager")?.gameObject;

            var (kitchenSection, _) = FindOrCreate("KitchenSection", levelFlowManagerObj.transform);
            SetupKitchenSection(levelFlowManagerObj, kitchenSection);
            createdCount++;
            var kitchenGameManager = kitchenSection.transform.Find("KitchenGameManager")?.gameObject;

            var (mamieSection, _) = FindOrCreate("MamieSection", levelFlowManagerObj.transform);
            SetupMamieSection(levelFlowManagerObj, mamieSection);
            createdCount++;
            var mamieGameManager = mamieSection.transform.Find("MamieChallengeManager")?.gameObject;

            var (uiCanvas, _) = FindOrCreate("UICanvas");
            SetupUICanvasContents(uiCanvas);
            createdCount++;

            SetupEventSystem();

            var (introScreen, _) = FindOrCreate("IntroScreen", uiCanvas.transform);
            SetupIntroScreen(uiCanvas, introScreen);
            createdCount++;

            var (resultsSection, _) = FindOrCreate("ResultsSection", uiCanvas.transform);
            resultsSection.AddComponent<RectTransform>();
            var resultsRect = resultsSection.GetComponent<RectTransform>();
            resultsRect.anchorMin = Vector2.zero;
            resultsRect.anchorMax = Vector2.one;
            resultsRect.sizeDelta = Vector2.zero;
            resultsSection.SetActive(false);

            var (victoryScreen, _) = FindOrCreate("VictoryScreen", resultsSection.transform);
            SetupVictoryScreen(uiCanvas, victoryScreen);
            victoryScreen.transform.SetParent(resultsSection.transform, false);
            createdCount++;

            var (defeatScreen, _) = FindOrCreate("DefeatScreen", resultsSection.transform);
            SetupDefeatScreen(uiCanvas, defeatScreen);
            defeatScreen.transform.SetParent(resultsSection.transform, false);
            createdCount++;

            var (mamieDialogueUI, _) = FindOrCreate("MamieDialogueUI", uiCanvas.transform);
            mamieDialogueUI.AddComponent<RectTransform>();
            var mamieDialogueRect = mamieDialogueUI.GetComponent<RectTransform>();
            mamieDialogueRect.anchorMin = Vector2.zero;
            mamieDialogueRect.anchorMax = Vector2.one;
            mamieDialogueRect.sizeDelta = Vector2.zero;
            EnsureComponent<MamieDialogueUI>(mamieDialogueUI);
            mamieDialogueUI.SetActive(false);
            createdCount++;

            WireLevelFlowManager(levelFlowManagerObj, marketSection, kitchenSection,
                marketGameManager, kitchenGameManager, introScreen, resultsSection,
                victoryScreen, defeatScreen, mamieSection, mamieGameManager,
                mamieDialogueUI);

            Debug.Log($"[LevelPlay] Internal setup done. Created: {createdCount}");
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
            camera.orthographicSize = 6f; // For level play flow
            camera.transform.position = new Vector3(0, 0, -10);
            camera.backgroundColor = new Color(0.15f, 0.1f, 0.05f);

            Debug.Log("[LevelPlay] Camera configured (orthographic, size=6)");
        }

        // =============================================
        // LevelFlowManager
        // =============================================

        // =============================================
        // Market Section (inactive by default)
        // =============================================

        private static void SetupMarketSection(GameObject levelFlowManager, GameObject section)
        {
            section.transform.SetParent(levelFlowManager.transform);

            // Market GameManager
            var marketManagerObj = new GameObject("MarketGameManager");
            marketManagerObj.transform.SetParent(section.transform);
            var marketManager = marketManagerObj.AddComponent<MarketGameManager>();

            // Configure MarketGameManager
            SerializedObject marketSO = new SerializedObject(marketManager);
            var autoInitProp = marketSO.FindProperty("_autoInitialize");
            if (autoInitProp != null) autoInitProp.boolValue = false;

            var budgetProp = marketSO.FindProperty("_startingBudget");
            if (budgetProp != null) budgetProp.floatValue = 100f;

            var tileTypesProp = marketSO.FindProperty("_numTileTypes");
            if (tileTypesProp != null) tileTypesProp.intValue = 3;

            marketSO.ApplyModifiedPropertiesWithoutUndo();

            // Market GridController
            // Note: GridView, TilePoolManager, SwipeInputManager are created by GridController.Start().
            // Do NOT add them here or GetComponent<> returns the wrong (uninitialized) duplicate.
            var marketGridObj = new GameObject("MarketGrid");
            marketGridObj.transform.SetParent(section.transform);
            var marketGrid = marketGridObj.AddComponent<GridController>();

            SerializedObject gridSO = new SerializedObject(marketGrid);
            var colsProp = gridSO.FindProperty("_cols");
            if (colsProp != null) colsProp.intValue = 7;

            var rowsProp = gridSO.FindProperty("_rows");
            if (rowsProp != null) rowsProp.intValue = 8;

            var cellSizeProp = gridSO.FindProperty("_cellSize");
            if (cellSizeProp != null) cellSizeProp.floatValue = 0.8f;

            var cellSpacingProp = gridSO.FindProperty("_cellSpacing");
            if (cellSpacingProp != null) cellSpacingProp.floatValue = 0.05f;

            var numTileTypesProp = gridSO.FindProperty("_numTileTypes");
            if (numTileTypesProp != null) numTileTypesProp.intValue = 3;

            // Wire TileSpriteConfig to market GridController (isKitchenMode = false)
            var spriteConfigAsset = AssetDatabase.LoadAssetAtPath<SO_TileSpriteConfig>(
                "Assets/_Project/ScriptableObjects/TileSpriteConfig.asset");
            var spriteConfigProp = gridSO.FindProperty("_tileSpriteConfig");
            if (spriteConfigProp != null && spriteConfigAsset != null)
                spriteConfigProp.objectReferenceValue = spriteConfigAsset;
            var kitchenModeProp = gridSO.FindProperty("_isKitchenMode");
            if (kitchenModeProp != null) kitchenModeProp.boolValue = false;

            gridSO.ApplyModifiedPropertiesWithoutUndo();

            // Wire GridController to MarketGameManager
            marketSO = new SerializedObject(marketManager);
            var gridControllerProp = marketSO.FindProperty("_gridController");
            if (gridControllerProp != null) gridControllerProp.objectReferenceValue = marketGrid;
            marketSO.ApplyModifiedPropertiesWithoutUndo();

            // Market Canvas
            var marketCanvas = SetupMarketCanvas(section, marketManagerObj);

            // Set section inactive by default
            section.SetActive(false);

            Debug.Log("[LevelPlay] MarketSection created (inactive, 7x8 grid)");
        }

        private static GameObject SetupMarketCanvas(GameObject parent, GameObject marketGameManager)
        {
            var canvasObj = new GameObject("MarketCanvas");
            canvasObj.transform.SetParent(parent.transform);

            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;

            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            // BasketUI
            SetupBasketUI(canvasObj, marketGameManager);

            // BudgetUI
            SetupBudgetUI(canvasObj, marketGameManager);

            // MarketRecapPanel
            SetupMarketRecapUI(canvasObj, marketGameManager);

            Debug.Log("[LevelPlay] MarketCanvas created with BasketUI, BudgetUI, MarketRecapUI");
            return canvasObj;
        }

        private static void SetupBasketUI(GameObject canvas, GameObject marketGameManager)
        {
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

            var basketUI = obj.AddComponent<BasketUI>();

            // Title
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

            // Container
            var containerObj = new GameObject("IngredientListContainer");
            containerObj.transform.SetParent(obj.transform, false);
            var containerLayout = containerObj.AddComponent<VerticalLayoutGroup>();
            containerLayout.spacing = 10;
            containerLayout.childAlignment = TextAnchor.UpperCenter;
            containerLayout.childControlWidth = true;
            containerLayout.childControlHeight = false;
            var containerRect = containerObj.GetComponent<RectTransform>();
            containerRect.anchorMin = new Vector2(0, 0);
            containerRect.anchorMax = new Vector2(1, 1);
            containerRect.pivot = new Vector2(0.5f, 1);
            containerRect.anchoredPosition = new Vector2(0, -70);
            containerRect.sizeDelta = new Vector2(-20, -80);

            // Ingredient Row Template (used as prefab for Instantiate)
            var rowTemplate = new GameObject("IngredientRowTemplate");
            rowTemplate.transform.SetParent(obj.transform, false);
            var rowLayout = rowTemplate.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 5;
            rowLayout.childAlignment = TextAnchor.MiddleLeft;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = false;
            var rowLayoutElement = rowTemplate.AddComponent<LayoutElement>();
            rowLayoutElement.preferredHeight = 50;
            var rowRect = rowTemplate.GetComponent<RectTransform>();
            rowRect.sizeDelta = new Vector2(320, 50);

            // NameText child
            var nameTextObj = new GameObject("NameText");
            nameTextObj.transform.SetParent(rowTemplate.transform, false);
            var nameText = nameTextObj.AddComponent<TextMeshProUGUI>();
            nameText.text = "Ingredient";
            nameText.fontSize = 22;
            nameText.alignment = TextAlignmentOptions.MidlineLeft;
            nameText.color = Color.white;
            var nameLE = nameTextObj.AddComponent<LayoutElement>();
            nameLE.preferredWidth = 120;
            nameLE.flexibleWidth = 0;

            // Slider child
            var sliderObj = new GameObject("ProgressSlider");
            sliderObj.transform.SetParent(rowTemplate.transform, false);
            var slider = sliderObj.AddComponent<Slider>();
            slider.minValue = 0;
            slider.maxValue = 8;
            slider.value = 0;
            var sliderLE = sliderObj.AddComponent<LayoutElement>();
            sliderLE.preferredWidth = 120;
            sliderLE.flexibleWidth = 1;
            sliderLE.preferredHeight = 20;

            // Slider background
            var sliderBgObj = new GameObject("Background");
            sliderBgObj.transform.SetParent(sliderObj.transform, false);
            var sliderBgImage = sliderBgObj.AddComponent<Image>();
            sliderBgImage.color = new Color(0.2f, 0.2f, 0.2f);
            var sliderBgRect = sliderBgObj.GetComponent<RectTransform>();
            sliderBgRect.anchorMin = Vector2.zero;
            sliderBgRect.anchorMax = Vector2.one;
            sliderBgRect.sizeDelta = Vector2.zero;

            // Slider fill area
            var fillAreaObj = new GameObject("Fill Area");
            fillAreaObj.transform.SetParent(sliderObj.transform, false);
            var fillAreaRect = fillAreaObj.AddComponent<RectTransform>();
            fillAreaRect.anchorMin = Vector2.zero;
            fillAreaRect.anchorMax = Vector2.one;
            fillAreaRect.sizeDelta = Vector2.zero;

            // Slider fill
            var fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(fillAreaObj.transform, false);
            var fillImage = fillObj.AddComponent<Image>();
            fillImage.color = new Color(0.2f, 0.8f, 0.2f);
            var fillRect = fillObj.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.sizeDelta = Vector2.zero;

            slider.fillRect = fillRect;

            // CountText child
            var countTextObj = new GameObject("CountText");
            countTextObj.transform.SetParent(rowTemplate.transform, false);
            var countText = countTextObj.AddComponent<TextMeshProUGUI>();
            countText.text = "0/8";
            countText.fontSize = 22;
            countText.alignment = TextAlignmentOptions.MidlineRight;
            countText.color = Color.yellow;
            var countLE = countTextObj.AddComponent<LayoutElement>();
            countLE.preferredWidth = 60;
            countLE.flexibleWidth = 0;

            // Hide the template (it's used as a prefab via Instantiate)
            rowTemplate.SetActive(false);

            // Wire BasketUI
            SerializedObject so = new SerializedObject(basketUI);
            var containerProp = so.FindProperty("_ingredientContainer");
            if (containerProp != null) containerProp.objectReferenceValue = containerObj.transform;
            var prefabProp = so.FindProperty("_ingredientRowPrefab");
            if (prefabProp != null) prefabProp.objectReferenceValue = rowTemplate;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Wire to MarketGameManager
            SerializedObject managerSO = new SerializedObject(marketGameManager.GetComponent<MarketGameManager>());
            var basketUIProp = managerSO.FindProperty("_basketUIObject");
            if (basketUIProp != null) basketUIProp.objectReferenceValue = obj;
            managerSO.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetupBudgetUI(GameObject canvas, GameObject marketGameManager)
        {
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

            var budgetUI = obj.AddComponent<BudgetUI>();

            // Budget Text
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

            // Wire BudgetUI
            SerializedObject so = new SerializedObject(budgetUI);
            var budgetTextProp = so.FindProperty("_budgetText");
            if (budgetTextProp != null) budgetTextProp.objectReferenceValue = budgetText;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Wire to MarketGameManager
            SerializedObject managerSO = new SerializedObject(marketGameManager.GetComponent<MarketGameManager>());
            var budgetUIProp = managerSO.FindProperty("_budgetUIObject");
            if (budgetUIProp != null) budgetUIProp.objectReferenceValue = obj;
            managerSO.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetupMarketRecapUI(GameObject canvas, GameObject marketGameManager)
        {
            var obj = new GameObject("MarketRecapPanel");
            obj.transform.SetParent(canvas.transform, false);
            obj.SetActive(false); // Hidden by default

            var image = obj.AddComponent<Image>();
            image.color = new Color(0, 0, 0, 0.8f);

            var rectTransform = obj.GetComponent<RectTransform>();
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.sizeDelta = Vector2.zero;

            var recapUI = obj.AddComponent<MarketRecapUI>();

            // Title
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

            // Reason Text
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

            // Container with ScrollRect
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

            // Continue Button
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
            buttonText.raycastTarget = false;
            var buttonTextRect = buttonTextObj.GetComponent<RectTransform>();
            buttonTextRect.anchorMin = Vector2.zero;
            buttonTextRect.anchorMax = Vector2.one;
            buttonTextRect.sizeDelta = Vector2.zero;

            // Wire MarketRecapUI
            SerializedObject so = new SerializedObject(recapUI);
            var titleProp = so.FindProperty("_titleText");
            if (titleProp != null) titleProp.objectReferenceValue = titleText;

            var reasonProp = so.FindProperty("_reasonText");
            if (reasonProp != null) reasonProp.objectReferenceValue = reasonText;

            var containerProp = so.FindProperty("_ingredientListContainer");
            if (containerProp != null) containerProp.objectReferenceValue = contentObj.transform;

            var buttonProp = so.FindProperty("_continueButton");
            if (buttonProp != null) buttonProp.objectReferenceValue = button;

            so.ApplyModifiedPropertiesWithoutUndo();

            // Wire to MarketGameManager
            SerializedObject managerSO = new SerializedObject(marketGameManager.GetComponent<MarketGameManager>());
            var recapProp = managerSO.FindProperty("_recapScreen");
            if (recapProp != null) recapProp.objectReferenceValue = obj;
            managerSO.ApplyModifiedPropertiesWithoutUndo();
        }

        // =============================================
        // Kitchen Section (inactive by default)
        // =============================================

        private static void SetupKitchenSection(GameObject levelFlowManager, GameObject section)
        {
            section.transform.SetParent(levelFlowManager.transform);

            // Kitchen GameManager
            var kitchenManagerObj = new GameObject("KitchenGameManager");
            kitchenManagerObj.transform.SetParent(section.transform);
            var kitchenManager = kitchenManagerObj.AddComponent<KitchenGameManager>();

            // Configure KitchenGameManager
            SerializedObject kitchenSO = new SerializedObject(kitchenManager);
            var autoInitProp = kitchenSO.FindProperty("_autoInitialize");
            if (autoInitProp != null) autoInitProp.boolValue = false;

            var dishNameProp = kitchenSO.FindProperty("_dishName");
            if (dishNameProp != null) dishNameProp.stringValue = "Garba";

            var dishTargetProp = kitchenSO.FindProperty("_dishTargetCount");
            if (dishTargetProp != null) dishTargetProp.intValue = 5;

            var fireStartProp = kitchenSO.FindProperty("_fireStartValue");
            if (fireStartProp != null) fireStartProp.floatValue = 50f;

            kitchenSO.ApplyModifiedPropertiesWithoutUndo();

            // Kitchen GridController
            // Note: GridView, TilePoolManager, SwipeInputManager are created by GridController.Start().
            // Do NOT add them here or GetComponent<> returns the wrong (uninitialized) duplicate.
            var kitchenGridObj = new GameObject("KitchenGrid");
            kitchenGridObj.transform.SetParent(section.transform);
            var kitchenGrid = kitchenGridObj.AddComponent<GridController>();

            SerializedObject gridSO = new SerializedObject(kitchenGrid);
            var colsProp = gridSO.FindProperty("_cols");
            if (colsProp != null) colsProp.intValue = 6;

            var rowsProp = gridSO.FindProperty("_rows");
            if (rowsProp != null) rowsProp.intValue = 7;

            var cellSizeProp = gridSO.FindProperty("_cellSize");
            if (cellSizeProp != null) cellSizeProp.floatValue = 0.8f;

            var cellSpacingProp = gridSO.FindProperty("_cellSpacing");
            if (cellSpacingProp != null) cellSpacingProp.floatValue = 0.05f;

            var numTileTypesProp = gridSO.FindProperty("_numTileTypes");
            if (numTileTypesProp != null) numTileTypesProp.intValue = 3;

            // Wire TileSpriteConfig to kitchen GridController (isKitchenMode = true)
            var spriteConfigAsset = AssetDatabase.LoadAssetAtPath<SO_TileSpriteConfig>(
                "Assets/_Project/ScriptableObjects/TileSpriteConfig.asset");
            var spriteConfigProp = gridSO.FindProperty("_tileSpriteConfig");
            if (spriteConfigProp != null && spriteConfigAsset != null)
                spriteConfigProp.objectReferenceValue = spriteConfigAsset;
            var kitchenModeProp = gridSO.FindProperty("_isKitchenMode");
            if (kitchenModeProp != null) kitchenModeProp.boolValue = true;

            gridSO.ApplyModifiedPropertiesWithoutUndo();

            // Wire GridController to KitchenGameManager
            kitchenSO = new SerializedObject(kitchenManager);
            var gridControllerProp = kitchenSO.FindProperty("_gridController");
            if (gridControllerProp != null) gridControllerProp.objectReferenceValue = kitchenGrid;
            kitchenSO.ApplyModifiedPropertiesWithoutUndo();

            // Kitchen Canvas
            var kitchenCanvas = SetupKitchenCanvas(section, kitchenManagerObj);

            // Set section inactive by default
            section.SetActive(false);

            Debug.Log("[LevelPlay] KitchenSection created (inactive, 6x7 grid)");
        }

        private static GameObject SetupKitchenCanvas(GameObject parent, GameObject kitchenGameManager)
        {
            var canvasObj = new GameObject("KitchenCanvas");
            canvasObj.transform.SetParent(parent.transform);

            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;

            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            // FireGaugeUI
            SetupFireGaugeUI(canvasObj, kitchenGameManager);

            // RecipeTrackerUI
            SetupRecipeTrackerUI(canvasObj, kitchenGameManager);

            // ActiveBonusUI
            SetupActiveBonusUI(canvasObj, kitchenGameManager);

            // IngredientPurchasePopup (recipe deadlock → buy with cauris)
            SetupIngredientPurchasePopup(canvasObj, kitchenGameManager);

            Debug.Log("[LevelPlay] KitchenCanvas created with FireGaugeUI, RecipeTrackerUI, ActiveBonusUI, IngredientPurchasePopup");
            return canvasObj;
        }

        private static void SetupFireGaugeUI(GameObject canvas, GameObject kitchenGameManager)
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

            // Background
            var bgObj = new GameObject("BarBackground");
            bgObj.transform.SetParent(obj.transform, false);
            var bgImage = bgObj.AddComponent<Image>();
            bgImage.color = new Color(0.15f, 0.15f, 0.15f, 0.9f);
            var bgRect = bgObj.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.sizeDelta = Vector2.zero;

            // Fill
            var fillObj = new GameObject("FillImage");
            fillObj.transform.SetParent(obj.transform, false);
            var fillImage = fillObj.AddComponent<Image>();
            fillImage.color = new Color(1f, 0.8f, 0.2f);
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

            // Multiplier Text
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

            // Percent Text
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

            // Wire FireGaugeUI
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

            // Wire to KitchenGameManager
            SerializedObject managerSO = new SerializedObject(kitchenGameManager.GetComponent<KitchenGameManager>());
            var fireGaugeProp = managerSO.FindProperty("_fireGaugeUIObject");
            if (fireGaugeProp != null) fireGaugeProp.objectReferenceValue = obj;
            managerSO.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetupRecipeTrackerUI(GameObject canvas, GameObject kitchenGameManager)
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
                float xPos = 0.15f + i * 0.25f;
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

            // Wire RecipeTrackerUI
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

            // Wire TileSpriteConfig to RecipeTrackerUI
            var recipeSpriteConfig = AssetDatabase.LoadAssetAtPath<SO_TileSpriteConfig>(
                "Assets/_Project/ScriptableObjects/TileSpriteConfig.asset");
            var recipeSpriteConfigProp = so.FindProperty("_tileSpriteConfig");
            if (recipeSpriteConfigProp != null && recipeSpriteConfig != null)
                recipeSpriteConfigProp.objectReferenceValue = recipeSpriteConfig;

            so.ApplyModifiedPropertiesWithoutUndo();

            // Wire to KitchenGameManager
            SerializedObject managerSO = new SerializedObject(kitchenGameManager.GetComponent<KitchenGameManager>());
            var recipeTrackerProp = managerSO.FindProperty("_recipeTrackerUIObject");
            if (recipeTrackerProp != null) recipeTrackerProp.objectReferenceValue = obj;
            managerSO.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetupActiveBonusUI(GameObject canvas, GameObject kitchenGameManager)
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

            // Maggi Badge
            var maggiBadge = new GameObject("MaggiBadge");
            maggiBadge.transform.SetParent(obj.transform, false);
            var maggiBadgeImage = maggiBadge.AddComponent<Image>();
            maggiBadgeImage.color = new Color(1f, 0.843f, 0f, 0.9f);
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
            maggiLabel.color = new Color(0.3f, 0.15f, 0f);
            maggiLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var maggiLabelRect = maggiLabelObj.GetComponent<RectTransform>();
            maggiLabelRect.anchorMin = Vector2.zero;
            maggiLabelRect.anchorMax = Vector2.one;
            maggiLabelRect.sizeDelta = Vector2.zero;

            // Piment Badge
            var pimentBadge = new GameObject("PimentBadge");
            pimentBadge.transform.SetParent(obj.transform, false);
            var pimentBadgeImage = pimentBadge.AddComponent<Image>();
            pimentBadgeImage.color = new Color(1f, 0.271f, 0f, 0.9f);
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

            // Wire ActiveBonusUI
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

            // Wire to KitchenGameManager
            SerializedObject managerSO = new SerializedObject(kitchenGameManager.GetComponent<KitchenGameManager>());
            var activeBonusProp = managerSO.FindProperty("_activeBonusUIObject");
            if (activeBonusProp != null) activeBonusProp.objectReferenceValue = obj;
            managerSO.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Creates the IngredientPurchasePopup (recipe deadlock popup) under the kitchen canvas.
        /// Starts inactive. Shows when player has no recipe match possible and needs to buy ingredients.
        /// </summary>
        private static void SetupIngredientPurchasePopup(GameObject canvas, GameObject kitchenGameManager)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var obj = new GameObject("IngredientPurchasePopup");
            obj.AddComponent<RectTransform>();
            obj.transform.SetParent(canvas.transform, false);

            // Stretch-fill to cover the screen
            var rootRT = obj.GetComponent<RectTransform>();
            rootRT.anchorMin = Vector2.zero;
            rootRT.anchorMax = Vector2.one;
            rootRT.offsetMin = Vector2.zero;
            rootRT.offsetMax = Vector2.zero;

            // Dark overlay
            var overlayImg = obj.AddComponent<Image>();
            overlayImg.color = new Color(0f, 0f, 0f, 0.70f);

            // Panel (centered card)
            var panelGO = new GameObject("Panel", typeof(RectTransform));
            panelGO.transform.SetParent(obj.transform, false);
            var panelRT = panelGO.GetComponent<RectTransform>();
            panelRT.anchorMin = new Vector2(0.08f, 0.30f);
            panelRT.anchorMax = new Vector2(0.92f, 0.70f);
            panelRT.offsetMin = Vector2.zero;
            panelRT.offsetMax = Vector2.zero;
            var panelImg = panelGO.AddComponent<Image>();
            panelImg.color = new Color(0.18f, 0.12f, 0.06f, 0.96f);

            // Title
            var titleGO = new GameObject("Title", typeof(RectTransform));
            titleGO.transform.SetParent(panelGO.transform, false);
            var titleRT = titleGO.GetComponent<RectTransform>();
            titleRT.anchorMin = new Vector2(0.05f, 0.80f);
            titleRT.anchorMax = new Vector2(0.95f, 0.95f);
            titleRT.offsetMin = Vector2.zero;
            titleRT.offsetMax = Vector2.zero;
            var titleText = titleGO.AddComponent<Text>();
            titleText.text = "Ingredients manquants !";
            titleText.font = font;
            titleText.fontSize = 28;
            titleText.fontStyle = FontStyle.Bold;
            titleText.alignment = TextAnchor.MiddleCenter;
            titleText.color = new Color(1f, 0.85f, 0.2f);
            titleText.raycastTarget = false;

            // Description
            var descGO = new GameObject("Description", typeof(RectTransform));
            descGO.transform.SetParent(panelGO.transform, false);
            var descRT = descGO.GetComponent<RectTransform>();
            descRT.anchorMin = new Vector2(0.08f, 0.45f);
            descRT.anchorMax = new Vector2(0.92f, 0.78f);
            descRT.offsetMin = Vector2.zero;
            descRT.offsetMax = Vector2.zero;
            var descText = descGO.AddComponent<Text>();
            descText.text = "Il te manque : ...\nAchete 3 de chaque pour continuer !";
            descText.font = font;
            descText.fontSize = 20;
            descText.alignment = TextAnchor.MiddleCenter;
            descText.color = Color.white;
            descText.raycastTarget = false;
            descText.horizontalOverflow = HorizontalWrapMode.Wrap;

            // Balance text
            var balanceGO = new GameObject("BalanceText", typeof(RectTransform));
            balanceGO.transform.SetParent(panelGO.transform, false);
            var balanceRT = balanceGO.GetComponent<RectTransform>();
            balanceRT.anchorMin = new Vector2(0.1f, 0.36f);
            balanceRT.anchorMax = new Vector2(0.9f, 0.45f);
            balanceRT.offsetMin = Vector2.zero;
            balanceRT.offsetMax = Vector2.zero;
            var balanceText = balanceGO.AddComponent<Text>();
            balanceText.text = "Solde : 500 cauris";
            balanceText.font = font;
            balanceText.fontSize = 18;
            balanceText.alignment = TextAnchor.MiddleCenter;
            balanceText.color = new Color(1f, 0.82f, 0.2f);
            balanceText.raycastTarget = false;

            // Buy button
            var buyBtnGO = new GameObject("BuyButton", typeof(RectTransform));
            buyBtnGO.transform.SetParent(panelGO.transform, false);
            var buyBtnRT = buyBtnGO.GetComponent<RectTransform>();
            buyBtnRT.anchorMin = new Vector2(0.12f, 0.12f);
            buyBtnRT.anchorMax = new Vector2(0.55f, 0.30f);
            buyBtnRT.offsetMin = Vector2.zero;
            buyBtnRT.offsetMax = Vector2.zero;
            var buyBtnImg = buyBtnGO.AddComponent<Image>();
            buyBtnImg.color = new Color(0.15f, 0.55f, 0.15f);
            var buyBtn = buyBtnGO.AddComponent<Button>();
            buyBtn.targetGraphic = buyBtnImg;

            var buyTextGO = new GameObject("BuyBtnText", typeof(RectTransform));
            buyTextGO.transform.SetParent(buyBtnGO.transform, false);
            var buyTextRT = buyTextGO.GetComponent<RectTransform>();
            buyTextRT.anchorMin = Vector2.zero;
            buyTextRT.anchorMax = Vector2.one;
            buyTextRT.offsetMin = Vector2.zero;
            buyTextRT.offsetMax = Vector2.zero;
            var buyBtnText = buyTextGO.AddComponent<Text>();
            buyBtnText.text = "Acheter (80 cauris)";
            buyBtnText.font = font;
            buyBtnText.fontSize = 22;
            buyBtnText.fontStyle = FontStyle.Bold;
            buyBtnText.alignment = TextAnchor.MiddleCenter;
            buyBtnText.color = Color.white;
            buyBtnText.raycastTarget = false;

            // Decline button
            var decBtnGO = new GameObject("DeclineButton", typeof(RectTransform));
            decBtnGO.transform.SetParent(panelGO.transform, false);
            var decBtnRT = decBtnGO.GetComponent<RectTransform>();
            decBtnRT.anchorMin = new Vector2(0.58f, 0.12f);
            decBtnRT.anchorMax = new Vector2(0.88f, 0.30f);
            decBtnRT.offsetMin = Vector2.zero;
            decBtnRT.offsetMax = Vector2.zero;
            var decBtnImg = decBtnGO.AddComponent<Image>();
            decBtnImg.color = new Color(0.55f, 0.15f, 0.12f);
            var decBtn = decBtnGO.AddComponent<Button>();
            decBtn.targetGraphic = decBtnImg;

            var decTextGO = new GameObject("DecBtnText", typeof(RectTransform));
            decTextGO.transform.SetParent(decBtnGO.transform, false);
            var decTextRT = decTextGO.GetComponent<RectTransform>();
            decTextRT.anchorMin = Vector2.zero;
            decTextRT.anchorMax = Vector2.one;
            decTextRT.offsetMin = Vector2.zero;
            decTextRT.offsetMax = Vector2.zero;
            var decBtnText = decTextGO.AddComponent<Text>();
            decBtnText.text = "Continuer sans";
            decBtnText.font = font;
            decBtnText.fontSize = 20;
            decBtnText.alignment = TextAnchor.MiddleCenter;
            decBtnText.color = Color.white;
            decBtnText.raycastTarget = false;

            // Attach IngredientPurchasePopupUI and wire serialized fields
            var popupUI = obj.AddComponent<IngredientPurchasePopupUI>();
            var so = new SerializedObject(popupUI);
            so.FindProperty("_titleText").objectReferenceValue = titleText;
            so.FindProperty("_descriptionText").objectReferenceValue = descText;
            so.FindProperty("_balanceText").objectReferenceValue = balanceText;
            so.FindProperty("_buyButton").objectReferenceValue = buyBtn;
            so.FindProperty("_buyButtonText").objectReferenceValue = buyBtnText;
            so.FindProperty("_declineButton").objectReferenceValue = decBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Start inactive
            obj.SetActive(false);

            // Wire to KitchenGameManager
            SerializedObject managerSO = new SerializedObject(kitchenGameManager.GetComponent<KitchenGameManager>());
            var purchasePopupProp = managerSO.FindProperty("_ingredientPurchasePopup");
            if (purchasePopupProp != null) purchasePopupProp.objectReferenceValue = obj;
            managerSO.ApplyModifiedPropertiesWithoutUndo();

            Debug.Log("[LevelPlay] IngredientPurchasePopup created and wired to KitchenGameManager.");
        }

        // =============================================
        // Mamie Challenge Section (inactive by default)
        // =============================================

        private static void SetupMamieSection(GameObject levelFlowManager, GameObject section)
        {
            section.transform.SetParent(levelFlowManager.transform);

            // MamieChallengeManager
            var mamieManagerObj = new GameObject("MamieChallengeManager");
            mamieManagerObj.transform.SetParent(section.transform);
            var mamieManager = mamieManagerObj.AddComponent<MamieChallengeManager>();

            // Configure MamieChallengeManager
            SerializedObject mamieSO = new SerializedObject(mamieManager);
            var autoInitProp = mamieSO.FindProperty("_autoInitialize");
            if (autoInitProp != null) autoInitProp.boolValue = false;

            var debugLogsProp = mamieSO.FindProperty("_enableDebugLogs");
            if (debugLogsProp != null) debugLogsProp.boolValue = true;

            mamieSO.ApplyModifiedPropertiesWithoutUndo();

            // Mamie GridController (6x7, same as kitchen)
            var mamieGridObj = new GameObject("MamieGrid");
            mamieGridObj.transform.SetParent(section.transform);
            var mamieGrid = mamieGridObj.AddComponent<GridController>();

            SerializedObject gridSO = new SerializedObject(mamieGrid);
            var colsProp = gridSO.FindProperty("_cols");
            if (colsProp != null) colsProp.intValue = 6;

            var rowsProp = gridSO.FindProperty("_rows");
            if (rowsProp != null) rowsProp.intValue = 7;

            var cellSizeProp = gridSO.FindProperty("_cellSize");
            if (cellSizeProp != null) cellSizeProp.floatValue = 0.8f;

            var cellSpacingProp = gridSO.FindProperty("_cellSpacing");
            if (cellSpacingProp != null) cellSpacingProp.floatValue = 0.05f;

            var numTileTypesProp = gridSO.FindProperty("_numTileTypes");
            if (numTileTypesProp != null) numTileTypesProp.intValue = 3;

            // Wire TileSpriteConfig to Mamie GridController (isKitchenMode = true)
            var spriteConfigAsset = AssetDatabase.LoadAssetAtPath<SO_TileSpriteConfig>(
                "Assets/_Project/ScriptableObjects/TileSpriteConfig.asset");
            var spriteConfigProp = gridSO.FindProperty("_tileSpriteConfig");
            if (spriteConfigProp != null && spriteConfigAsset != null)
                spriteConfigProp.objectReferenceValue = spriteConfigAsset;
            var kitchenModeProp = gridSO.FindProperty("_isKitchenMode");
            if (kitchenModeProp != null) kitchenModeProp.boolValue = true;

            gridSO.ApplyModifiedPropertiesWithoutUndo();

            // Wire GridController to MamieChallengeManager
            mamieSO = new SerializedObject(mamieManager);
            var gridControllerProp = mamieSO.FindProperty("_gridController");
            if (gridControllerProp != null) gridControllerProp.objectReferenceValue = mamieGrid;
            mamieSO.ApplyModifiedPropertiesWithoutUndo();

            // Mamie Canvas (for HUD elements during challenge)
            var mamieCanvas = new GameObject("MamieCanvas");
            mamieCanvas.transform.SetParent(section.transform);

            var canvas = mamieCanvas.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;

            var scaler = mamieCanvas.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            mamieCanvas.AddComponent<GraphicRaycaster>();

            // Mamie Banner UI
            var mamieBanner = new GameObject("MamieBannerUI");
            mamieBanner.AddComponent<RectTransform>();
            mamieBanner.transform.SetParent(mamieCanvas.transform, false);
            mamieBanner.AddComponent<MamieBannerUI>();
            var bannerRect = mamieBanner.GetComponent<RectTransform>();
            bannerRect.anchorMin = new Vector2(0, 0.85f);
            bannerRect.anchorMax = new Vector2(1, 1);
            bannerRect.sizeDelta = Vector2.zero;
            var bannerBg = mamieBanner.AddComponent<Image>();
            bannerBg.color = new Color(0.3f, 0.15f, 0.05f, 0.9f);

            // Banner portrait placeholder
            var portraitObj = new GameObject("PortraitImage");
            portraitObj.transform.SetParent(mamieBanner.transform, false);
            var portraitImage = portraitObj.AddComponent<Image>();
            portraitImage.color = new Color(0.8f, 0.6f, 0.4f);
            var portraitRect = portraitObj.GetComponent<RectTransform>();
            portraitRect.anchorMin = new Vector2(0, 0);
            portraitRect.anchorMax = new Vector2(0, 1);
            portraitRect.pivot = new Vector2(0, 0.5f);
            portraitRect.anchoredPosition = new Vector2(10, 0);
            portraitRect.sizeDelta = new Vector2(100, 0);

            // Banner constraint text
            var constraintTextObj = new GameObject("ConstraintText");
            constraintTextObj.transform.SetParent(mamieBanner.transform, false);
            var constraintText = constraintTextObj.AddComponent<TextMeshProUGUI>();
            constraintText.text = "Defi Mamie!";
            constraintText.fontSize = 28;
            constraintText.fontStyle = FontStyles.Bold;
            constraintText.alignment = TextAlignmentOptions.MidlineLeft;
            constraintText.color = Color.white;
            var constraintRect = constraintTextObj.GetComponent<RectTransform>();
            constraintRect.anchorMin = new Vector2(0, 0);
            constraintRect.anchorMax = new Vector2(1, 1);
            constraintRect.offsetMin = new Vector2(120, 10);
            constraintRect.offsetMax = new Vector2(-10, -10);

            // Wire MamieBannerUI to MamieChallengeManager
            mamieSO = new SerializedObject(mamieManager);
            var bannerProp = mamieSO.FindProperty("_mamieBannerUIObject");
            if (bannerProp != null) bannerProp.objectReferenceValue = mamieBanner;
            mamieSO.ApplyModifiedPropertiesWithoutUndo();

            // Move Counter UI (for Commande Speciale)
            var moveCounterObj = new GameObject("MoveCounterUI");
            moveCounterObj.AddComponent<RectTransform>();
            moveCounterObj.transform.SetParent(mamieCanvas.transform, false);
            moveCounterObj.AddComponent<MoveCounterUI>();
            var moveCounterRect = moveCounterObj.GetComponent<RectTransform>();
            moveCounterRect.anchorMin = new Vector2(0.5f, 0.85f);
            moveCounterRect.anchorMax = new Vector2(0.5f, 0.85f);
            moveCounterRect.pivot = new Vector2(0.5f, 1);
            moveCounterRect.anchoredPosition = Vector2.zero;
            moveCounterRect.sizeDelta = new Vector2(200, 60);

            var moveCounterText = new GameObject("CountText");
            moveCounterText.transform.SetParent(moveCounterObj.transform, false);
            var moveText = moveCounterText.AddComponent<TextMeshProUGUI>();
            moveText.text = "15";
            moveText.fontSize = 36;
            moveText.fontStyle = FontStyles.Bold;
            moveText.alignment = TextAlignmentOptions.Center;
            moveText.color = Color.white;
            var moveTextRect = moveCounterText.GetComponent<RectTransform>();
            moveTextRect.anchorMin = Vector2.zero;
            moveTextRect.anchorMax = Vector2.one;
            moveTextRect.sizeDelta = Vector2.zero;
            moveCounterObj.SetActive(false);

            // Wire MoveCounterUI to MamieChallengeManager
            mamieSO = new SerializedObject(mamieManager);
            var moveCounterProp = mamieSO.FindProperty("_moveCounterUIObject");
            if (moveCounterProp != null) moveCounterProp.objectReferenceValue = moveCounterObj;
            mamieSO.ApplyModifiedPropertiesWithoutUndo();

            // Set section inactive by default
            section.SetActive(false);

            Debug.Log("[LevelPlay] MamieSection created (inactive, 6x7 grid, banner, move counter)");
        }

        // =============================================
        // UI Canvas (overlay, sort order 10)
        // =============================================

        /// <summary>
        /// Configures UICanvas contents (Canvas, CanvasScaler, GraphicRaycaster).
        /// Called only when UICanvas was just created.
        /// </summary>
        private static void SetupUICanvasContents(GameObject obj)
        {
            var canvas = EnsureComponent<Canvas>(obj);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10; // Above game canvases

            var scaler = EnsureComponent<CanvasScaler>(obj);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            EnsureComponent<GraphicRaycaster>(obj);

            Debug.Log("[LevelPlay] UICanvas created (sort order 10)");
        }

        /// <summary>
        /// Ensures an EventSystem exists in the scene.
        /// </summary>
        private static void SetupEventSystem()
        {
            if (Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var eventSystemObj = new GameObject("EventSystem");
                eventSystemObj.AddComponent<UnityEngine.EventSystems.EventSystem>();

#if ENABLE_INPUT_SYSTEM
                eventSystemObj.AddComponent<InputSystemUIInputModule>();
                Debug.Log("[LevelPlay] Using InputSystemUIInputModule");
#else
                eventSystemObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
                Debug.LogWarning("[LevelPlay] Using legacy StandaloneInputModule");
#endif
            }
        }

        // =============================================
        // Intro Screen
        // =============================================

        private static void SetupIntroScreen(GameObject uiCanvas, GameObject screen)
        {
            screen.transform.SetParent(uiCanvas.transform, false);
            screen.SetActive(false); // Hidden by default

            // Background
            var bgImage = screen.AddComponent<Image>();
            bgImage.color = new Color(0, 0, 0, 0.9f);
            var rectTransform = screen.GetComponent<RectTransform>();
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.sizeDelta = Vector2.zero;

            var introUI = screen.AddComponent<LevelIntroUI>();

            // Dish Name Text
            var dishNameObj = new GameObject("DishNameText");
            dishNameObj.transform.SetParent(screen.transform, false);
            var dishNameText = dishNameObj.AddComponent<TextMeshProUGUI>();
            dishNameText.text = "Garba";
            dishNameText.fontSize = 56;
            dishNameText.fontStyle = FontStyles.Bold;
            dishNameText.alignment = TextAlignmentOptions.Center;
            dishNameText.color = new Color(1f, 0.843f, 0f); // Gold
            var dishNameRect = dishNameObj.GetComponent<RectTransform>();
            dishNameRect.anchorMin = new Vector2(0, 1);
            dishNameRect.anchorMax = new Vector2(1, 1);
            dishNameRect.pivot = new Vector2(0.5f, 1);
            dishNameRect.anchoredPosition = new Vector2(0, -100);
            dishNameRect.sizeDelta = new Vector2(0, 80);

            // City Name Text
            var cityNameObj = new GameObject("CityNameText");
            cityNameObj.transform.SetParent(screen.transform, false);
            var cityNameText = cityNameObj.AddComponent<TextMeshProUGUI>();
            cityNameText.text = "Abidjan";
            cityNameText.fontSize = 32;
            cityNameText.alignment = TextAlignmentOptions.Center;
            cityNameText.color = Color.white;
            var cityNameRect = cityNameObj.GetComponent<RectTransform>();
            cityNameRect.anchorMin = new Vector2(0, 1);
            cityNameRect.anchorMax = new Vector2(1, 1);
            cityNameRect.pivot = new Vector2(0.5f, 1);
            cityNameRect.anchoredPosition = new Vector2(0, -190);
            cityNameRect.sizeDelta = new Vector2(0, 50);

            // Budget Text
            var budgetObj = new GameObject("BudgetText");
            budgetObj.transform.SetParent(screen.transform, false);
            var budgetText = budgetObj.AddComponent<TextMeshProUGUI>();
            budgetText.text = "Budget: 100 Cauris";
            budgetText.fontSize = 28;
            budgetText.alignment = TextAlignmentOptions.Center;
            budgetText.color = Color.yellow;
            var budgetRect = budgetObj.GetComponent<RectTransform>();
            budgetRect.anchorMin = new Vector2(0, 1);
            budgetRect.anchorMax = new Vector2(1, 1);
            budgetRect.pivot = new Vector2(0.5f, 1);
            budgetRect.anchoredPosition = new Vector2(0, -250);
            budgetRect.sizeDelta = new Vector2(0, 40);

            // Ingredients Container
            var ingredientsContainerObj = new GameObject("IngredientsContainer");
            ingredientsContainerObj.transform.SetParent(screen.transform, false);
            var ingredientsContainerRect = ingredientsContainerObj.AddComponent<RectTransform>();
            ingredientsContainerRect.anchorMin = new Vector2(0.15f, 0.45f);
            ingredientsContainerRect.anchorMax = new Vector2(0.85f, 0.65f);
            ingredientsContainerRect.sizeDelta = Vector2.zero;

            // 3 Ingredient displays
            string[] ingredientNames = { "Tomate", "Oignon", "Ail" };
            Color[] ingredientColors = {
                TileTypeHelper.GetColorForType(TileType.Tomate),
                TileTypeHelper.GetColorForType(TileType.Oignon),
                TileTypeHelper.GetColorForType(TileType.Ail)
            };

            Image[] introIcons = new Image[3];
            TextMeshProUGUI[] introLabels = new TextMeshProUGUI[3];
            for (int i = 0; i < 3; i++)
            {
                var ingredientObj = new GameObject($"Ingredient{i + 1}");
                ingredientObj.transform.SetParent(ingredientsContainerObj.transform, false);

                // Icon
                var iconImage = ingredientObj.AddComponent<Image>();
                iconImage.color = ingredientColors[i];
                var iconRect = ingredientObj.GetComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(i * 0.33f + 0.05f, 0.4f);
                iconRect.anchorMax = new Vector2(i * 0.33f + 0.05f, 0.4f);
                iconRect.pivot = new Vector2(0.5f, 0.5f);
                iconRect.anchoredPosition = Vector2.zero;
                iconRect.sizeDelta = new Vector2(80, 80);
                introIcons[i] = iconImage;

                // Label
                var labelObj = new GameObject("Label");
                labelObj.transform.SetParent(ingredientObj.transform, false);
                var labelText = labelObj.AddComponent<TextMeshProUGUI>();
                labelText.text = ingredientNames[i];
                labelText.fontSize = 20;
                labelText.alignment = TextAlignmentOptions.Center;
                labelText.color = Color.white;
                var labelRect = labelObj.GetComponent<RectTransform>();
                labelRect.anchorMin = new Vector2(0.5f, 0);
                labelRect.anchorMax = new Vector2(0.5f, 0);
                labelRect.pivot = new Vector2(0.5f, 1);
                labelRect.anchoredPosition = new Vector2(0, -10);
                labelRect.sizeDelta = new Vector2(120, 30);
                introLabels[i] = labelText;
            }

            // Commencer Button
            var buttonObj = new GameObject("CommencerButton");
            buttonObj.transform.SetParent(screen.transform, false);
            var button = buttonObj.AddComponent<Button>();
            var buttonImage = buttonObj.AddComponent<Image>();
            buttonImage.color = new Color(0.2f, 0.7f, 0.2f);
            var buttonRect = buttonObj.GetComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0.25f, 0.1f);
            buttonRect.anchorMax = new Vector2(0.75f, 0.2f);
            buttonRect.sizeDelta = Vector2.zero;

            var buttonTextObj = new GameObject("Text");
            buttonTextObj.transform.SetParent(buttonObj.transform, false);
            var buttonText = buttonTextObj.AddComponent<TextMeshProUGUI>();
            buttonText.text = "COMMENCER";
            buttonText.fontSize = 36;
            buttonText.fontStyle = FontStyles.Bold;
            buttonText.alignment = TextAlignmentOptions.Center;
            buttonText.color = Color.white;
            buttonText.raycastTarget = false;
            var buttonTextRect = buttonTextObj.GetComponent<RectTransform>();
            buttonTextRect.anchorMin = Vector2.zero;
            buttonTextRect.anchorMax = Vector2.one;
            buttonTextRect.sizeDelta = Vector2.zero;

            // Wire LevelIntroUI
            SerializedObject so = new SerializedObject(introUI);
            var dishNameProp = so.FindProperty("_dishNameText");
            if (dishNameProp != null) dishNameProp.objectReferenceValue = dishNameText;

            var cityNameProp = so.FindProperty("_cityNameText");
            if (cityNameProp != null) cityNameProp.objectReferenceValue = cityNameText;

            var budgetProp = so.FindProperty("_budgetText");
            if (budgetProp != null) budgetProp.objectReferenceValue = budgetText;

            var iconsProp = so.FindProperty("_ingredientIcons");
            if (iconsProp != null && iconsProp.isArray)
            {
                iconsProp.arraySize = 3;
                for (int i = 0; i < 3; i++)
                {
                    iconsProp.GetArrayElementAtIndex(i).objectReferenceValue = introIcons[i];
                }
            }

            var labelsProp = so.FindProperty("_ingredientLabels");
            if (labelsProp != null && labelsProp.isArray)
            {
                labelsProp.arraySize = 3;
                for (int i = 0; i < 3; i++)
                {
                    labelsProp.GetArrayElementAtIndex(i).objectReferenceValue = introLabels[i];
                }
            }

            var buttonProp = so.FindProperty("_commencerButton");
            if (buttonProp != null) buttonProp.objectReferenceValue = button;

            // Wire TileSpriteConfig to LevelIntroUI
            var introSpriteConfig = AssetDatabase.LoadAssetAtPath<SO_TileSpriteConfig>(
                "Assets/_Project/ScriptableObjects/TileSpriteConfig.asset");
            var introSpriteConfigProp = so.FindProperty("_tileSpriteConfig");
            if (introSpriteConfigProp != null && introSpriteConfig != null)
                introSpriteConfigProp.objectReferenceValue = introSpriteConfig;

            so.ApplyModifiedPropertiesWithoutUndo();

            Debug.Log("[LevelPlay] IntroScreen created (inactive)");
        }

        // =============================================
        // Victory Screen
        // =============================================

        private static void SetupVictoryScreen(GameObject uiCanvas, GameObject screen)
        {
            screen.transform.SetParent(uiCanvas.transform, false);
            screen.SetActive(false); // Hidden by default

            // Background
            var bgImage = screen.AddComponent<Image>();
            bgImage.color = new Color(0, 0.3f, 0, 0.95f); // Dark green
            var rectTransform = screen.GetComponent<RectTransform>();
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.sizeDelta = Vector2.zero;

            var victoryUI = screen.AddComponent<VictoryScreenUI>();

            // Title Text
            var titleObj = new GameObject("TitleText");
            titleObj.transform.SetParent(screen.transform, false);
            var titleText = titleObj.AddComponent<TextMeshProUGUI>();
            titleText.text = "Bravo!";
            titleText.fontSize = 72;
            titleText.fontStyle = FontStyles.Bold;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.color = new Color(1f, 0.843f, 0f); // Gold
            var titleRect = titleObj.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0, 1);
            titleRect.anchorMax = new Vector2(1, 1);
            titleRect.pivot = new Vector2(0.5f, 1);
            titleRect.anchoredPosition = new Vector2(0, -80);
            titleRect.sizeDelta = new Vector2(0, 100);

            // Dish Name Text
            var dishNameObj = new GameObject("DishNameText");
            dishNameObj.transform.SetParent(screen.transform, false);
            var dishNameText = dishNameObj.AddComponent<TextMeshProUGUI>();
            dishNameText.text = "Garba réussi!";
            dishNameText.fontSize = 40;
            dishNameText.alignment = TextAlignmentOptions.Center;
            dishNameText.color = Color.white;
            var dishNameRect = dishNameObj.GetComponent<RectTransform>();
            dishNameRect.anchorMin = new Vector2(0, 1);
            dishNameRect.anchorMax = new Vector2(1, 1);
            dishNameRect.pivot = new Vector2(0.5f, 1);
            dishNameRect.anchoredPosition = new Vector2(0, -190);
            dishNameRect.sizeDelta = new Vector2(0, 60);

            // Score Text
            var scoreObj = new GameObject("ScoreText");
            scoreObj.transform.SetParent(screen.transform, false);
            var scoreText = scoreObj.AddComponent<TextMeshProUGUI>();
            scoreText.text = "Score: 1250";
            scoreText.fontSize = 36;
            scoreText.alignment = TextAlignmentOptions.Center;
            scoreText.color = Color.yellow;
            var scoreRect = scoreObj.GetComponent<RectTransform>();
            scoreRect.anchorMin = new Vector2(0, 1);
            scoreRect.anchorMax = new Vector2(1, 1);
            scoreRect.pivot = new Vector2(0.5f, 1);
            scoreRect.anchoredPosition = new Vector2(0, -270);
            scoreRect.sizeDelta = new Vector2(0, 50);

            // Stars Container (3 stars)
            var starsContainerObj = new GameObject("StarsContainer");
            starsContainerObj.transform.SetParent(screen.transform, false);
            var starsContainerRect = starsContainerObj.AddComponent<RectTransform>();
            starsContainerRect.anchorMin = new Vector2(0.3f, 0.5f);
            starsContainerRect.anchorMax = new Vector2(0.7f, 0.6f);
            starsContainerRect.sizeDelta = Vector2.zero;

            GameObject[] starObjects = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                var starObj = new GameObject($"Star{i + 1}");
                starObj.transform.SetParent(starsContainerObj.transform, false);
                var starImage = starObj.AddComponent<Image>();
                starImage.color = Color.yellow;
                var starRect = starObj.GetComponent<RectTransform>();
                starRect.anchorMin = new Vector2(i * 0.33f + 0.05f, 0.5f);
                starRect.anchorMax = new Vector2(i * 0.33f + 0.05f, 0.5f);
                starRect.pivot = new Vector2(0.5f, 0.5f);
                starRect.anchoredPosition = Vector2.zero;
                starRect.sizeDelta = new Vector2(80, 80);
                starObjects[i] = starObj;
            }

            // Cauris Text
            var caurisObj = new GameObject("CaurisText");
            caurisObj.transform.SetParent(screen.transform, false);
            var caurisText = caurisObj.AddComponent<TextMeshProUGUI>();
            caurisText.text = "+50 Cauris";
            caurisText.fontSize = 32;
            caurisText.alignment = TextAlignmentOptions.Center;
            caurisText.color = new Color(1f, 0.843f, 0f); // Gold
            var caurisRect = caurisObj.GetComponent<RectTransform>();
            caurisRect.anchorMin = new Vector2(0, 0.35f);
            caurisRect.anchorMax = new Vector2(1, 0.45f);
            caurisRect.sizeDelta = Vector2.zero;

            // Continue Button
            var buttonObj = new GameObject("ContinueButton");
            buttonObj.transform.SetParent(screen.transform, false);
            var button = buttonObj.AddComponent<Button>();
            var buttonImage = buttonObj.AddComponent<Image>();
            buttonImage.color = new Color(0.2f, 0.7f, 0.2f);
            var buttonRect = buttonObj.GetComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0.25f, 0.1f);
            buttonRect.anchorMax = new Vector2(0.75f, 0.2f);
            buttonRect.sizeDelta = Vector2.zero;

            var buttonTextObj = new GameObject("Text");
            buttonTextObj.transform.SetParent(buttonObj.transform, false);
            var buttonText = buttonTextObj.AddComponent<TextMeshProUGUI>();
            buttonText.text = "CONTINUER";
            buttonText.fontSize = 36;
            buttonText.fontStyle = FontStyles.Bold;
            buttonText.alignment = TextAlignmentOptions.Center;
            buttonText.color = Color.white;
            buttonText.raycastTarget = false;
            var buttonTextRect = buttonTextObj.GetComponent<RectTransform>();
            buttonTextRect.anchorMin = Vector2.zero;
            buttonTextRect.anchorMax = Vector2.one;
            buttonTextRect.sizeDelta = Vector2.zero;

            // Wire VictoryScreenUI
            SerializedObject so = new SerializedObject(victoryUI);
            var titleProp = so.FindProperty("_titleText");
            if (titleProp != null) titleProp.objectReferenceValue = titleText;

            var dishNameProp = so.FindProperty("_dishNameText");
            if (dishNameProp != null) dishNameProp.objectReferenceValue = dishNameText;

            var scoreProp = so.FindProperty("_scoreText");
            if (scoreProp != null) scoreProp.objectReferenceValue = scoreText;

            var caurisProp = so.FindProperty("_caurisText");
            if (caurisProp != null) caurisProp.objectReferenceValue = caurisText;

            var starIconsProp = so.FindProperty("_starIcons");
            if (starIconsProp != null && starIconsProp.isArray)
            {
                starIconsProp.arraySize = 3;
                for (int i = 0; i < 3; i++)
                {
                    starIconsProp.GetArrayElementAtIndex(i).objectReferenceValue = starObjects[i];
                }
            }

            var buttonProp = so.FindProperty("_continueButton");
            if (buttonProp != null) buttonProp.objectReferenceValue = button;

            so.ApplyModifiedPropertiesWithoutUndo();

            Debug.Log("[LevelPlay] VictoryScreen created (inactive)");
        }

        // =============================================
        // Defeat Screen
        // =============================================

        private static void SetupDefeatScreen(GameObject uiCanvas, GameObject screen)
        {
            screen.transform.SetParent(uiCanvas.transform, false);
            screen.SetActive(false); // Hidden by default

            // Background
            var bgImage = screen.AddComponent<Image>();
            bgImage.color = new Color(0.3f, 0, 0, 0.95f); // Dark red
            var rectTransform = screen.GetComponent<RectTransform>();
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.sizeDelta = Vector2.zero;

            var defeatUI = screen.AddComponent<DefeatScreenUI>();

            // Message Text
            var messageObj = new GameObject("MessageText");
            messageObj.transform.SetParent(screen.transform, false);
            var messageText = messageObj.AddComponent<TextMeshProUGUI>();
            messageText.text = "Échec...";
            messageText.fontSize = 64;
            messageText.fontStyle = FontStyles.Bold;
            messageText.alignment = TextAlignmentOptions.Center;
            messageText.color = Color.white;
            var messageRect = messageObj.GetComponent<RectTransform>();
            messageRect.anchorMin = new Vector2(0, 1);
            messageRect.anchorMax = new Vector2(1, 1);
            messageRect.pivot = new Vector2(0.5f, 1);
            messageRect.anchoredPosition = new Vector2(0, -100);
            messageRect.sizeDelta = new Vector2(0, 90);

            // Score Text
            var scoreObj = new GameObject("ScoreText");
            scoreObj.transform.SetParent(screen.transform, false);
            var scoreText = scoreObj.AddComponent<TextMeshProUGUI>();
            scoreText.text = "Score: 450";
            scoreText.fontSize = 32;
            scoreText.alignment = TextAlignmentOptions.Center;
            scoreText.color = Color.yellow;
            var scoreRect = scoreObj.GetComponent<RectTransform>();
            scoreRect.anchorMin = new Vector2(0, 1);
            scoreRect.anchorMax = new Vector2(1, 1);
            scoreRect.pivot = new Vector2(0.5f, 1);
            scoreRect.anchoredPosition = new Vector2(0, -210);
            scoreRect.sizeDelta = new Vector2(0, 50);

            // Retry Kitchen Button
            var retryKitchenObj = new GameObject("RetryKitchenButton");
            retryKitchenObj.transform.SetParent(screen.transform, false);
            var retryKitchenButton = retryKitchenObj.AddComponent<Button>();
            var retryKitchenImage = retryKitchenObj.AddComponent<Image>();
            retryKitchenImage.color = new Color(0.8f, 0.5f, 0.2f);
            var retryKitchenRect = retryKitchenObj.GetComponent<RectTransform>();
            retryKitchenRect.anchorMin = new Vector2(0.1f, 0.5f);
            retryKitchenRect.anchorMax = new Vector2(0.9f, 0.6f);
            retryKitchenRect.sizeDelta = Vector2.zero;

            var retryKitchenTextObj = new GameObject("Text");
            retryKitchenTextObj.transform.SetParent(retryKitchenObj.transform, false);
            var retryKitchenText = retryKitchenTextObj.AddComponent<TextMeshProUGUI>();
            retryKitchenText.text = "Recommencer la Cuisine";
            retryKitchenText.fontSize = 30;
            retryKitchenText.fontStyle = FontStyles.Bold;
            retryKitchenText.alignment = TextAlignmentOptions.Center;
            retryKitchenText.color = Color.white;
            retryKitchenText.raycastTarget = false;
            var retryKitchenTextRect = retryKitchenTextObj.GetComponent<RectTransform>();
            retryKitchenTextRect.anchorMin = Vector2.zero;
            retryKitchenTextRect.anchorMax = Vector2.one;
            retryKitchenTextRect.sizeDelta = Vector2.zero;

            // Retry Market Button
            var retryMarketObj = new GameObject("RetryMarketButton");
            retryMarketObj.transform.SetParent(screen.transform, false);
            var retryMarketButton = retryMarketObj.AddComponent<Button>();
            var retryMarketImage = retryMarketObj.AddComponent<Image>();
            retryMarketImage.color = new Color(0.6f, 0.4f, 0.2f);
            var retryMarketRect = retryMarketObj.GetComponent<RectTransform>();
            retryMarketRect.anchorMin = new Vector2(0.1f, 0.35f);
            retryMarketRect.anchorMax = new Vector2(0.9f, 0.45f);
            retryMarketRect.sizeDelta = Vector2.zero;

            var retryMarketTextObj = new GameObject("Text");
            retryMarketTextObj.transform.SetParent(retryMarketObj.transform, false);
            var retryMarketText = retryMarketTextObj.AddComponent<TextMeshProUGUI>();
            retryMarketText.text = "Recommencer le Marché";
            retryMarketText.fontSize = 30;
            retryMarketText.fontStyle = FontStyles.Bold;
            retryMarketText.alignment = TextAlignmentOptions.Center;
            retryMarketText.color = Color.white;
            retryMarketText.raycastTarget = false;
            var retryMarketTextRect = retryMarketTextObj.GetComponent<RectTransform>();
            retryMarketTextRect.anchorMin = Vector2.zero;
            retryMarketTextRect.anchorMax = Vector2.one;
            retryMarketTextRect.sizeDelta = Vector2.zero;

            // Return to Map Button
            var returnMapObj = new GameObject("ReturnToMapButton");
            returnMapObj.transform.SetParent(screen.transform, false);
            var returnMapButton = returnMapObj.AddComponent<Button>();
            var returnMapImage = returnMapObj.AddComponent<Image>();
            returnMapImage.color = new Color(0.3f, 0.3f, 0.3f);
            var returnMapRect = returnMapObj.GetComponent<RectTransform>();
            returnMapRect.anchorMin = new Vector2(0.1f, 0.2f);
            returnMapRect.anchorMax = new Vector2(0.9f, 0.3f);
            returnMapRect.sizeDelta = Vector2.zero;

            var returnMapTextObj = new GameObject("Text");
            returnMapTextObj.transform.SetParent(returnMapObj.transform, false);
            var returnMapText = returnMapTextObj.AddComponent<TextMeshProUGUI>();
            returnMapText.text = "Retour à la carte";
            returnMapText.fontSize = 30;
            returnMapText.fontStyle = FontStyles.Bold;
            returnMapText.alignment = TextAlignmentOptions.Center;
            returnMapText.color = Color.white;
            returnMapText.raycastTarget = false;
            var returnMapTextRect = returnMapTextObj.GetComponent<RectTransform>();
            returnMapTextRect.anchorMin = Vector2.zero;
            returnMapTextRect.anchorMax = Vector2.one;
            returnMapTextRect.sizeDelta = Vector2.zero;

            // Wire DefeatScreenUI
            SerializedObject so = new SerializedObject(defeatUI);
            var messageProp = so.FindProperty("_messageText");
            if (messageProp != null) messageProp.objectReferenceValue = messageText;

            var scoreProp = so.FindProperty("_scoreText");
            if (scoreProp != null) scoreProp.objectReferenceValue = scoreText;

            var retryKitchenProp = so.FindProperty("_retryKitchenButton");
            if (retryKitchenProp != null) retryKitchenProp.objectReferenceValue = retryKitchenButton;

            var retryMarketProp = so.FindProperty("_retryMarketButton");
            if (retryMarketProp != null) retryMarketProp.objectReferenceValue = retryMarketButton;

            var returnMapProp = so.FindProperty("_returnToMapButton");
            if (returnMapProp != null) returnMapProp.objectReferenceValue = returnMapButton;

            so.ApplyModifiedPropertiesWithoutUndo();

            Debug.Log("[LevelPlay] DefeatScreen created (inactive)");
        }

        // =============================================
        // Wire LevelFlowManager
        // =============================================

        private static void WireLevelFlowManager(
            GameObject levelFlowManager,
            GameObject marketSection,
            GameObject kitchenSection,
            GameObject marketGameManager,
            GameObject kitchenGameManager,
            GameObject introScreen,
            GameObject resultsSection,
            GameObject victoryScreen,
            GameObject defeatScreen,
            GameObject mamieSection = null,
            GameObject mamieGameManager = null,
            GameObject mamieDialogueUI = null)
        {
            var manager = levelFlowManager.GetComponent<LevelFlowManager>();
            SerializedObject so = new SerializedObject(manager);

            var introSectionProp = so.FindProperty("_introSection");
            if (introSectionProp != null) introSectionProp.objectReferenceValue = introScreen;

            var marketSectionProp = so.FindProperty("_marketSection");
            if (marketSectionProp != null) marketSectionProp.objectReferenceValue = marketSection;

            var kitchenSectionProp = so.FindProperty("_kitchenSection");
            if (kitchenSectionProp != null) kitchenSectionProp.objectReferenceValue = kitchenSection;

            var resultsSectionProp = so.FindProperty("_resultsSection");
            if (resultsSectionProp != null) resultsSectionProp.objectReferenceValue = resultsSection;

            var victoryScreenProp = so.FindProperty("_victoryScreen");
            if (victoryScreenProp != null) victoryScreenProp.objectReferenceValue = victoryScreen;

            var defeatScreenProp = so.FindProperty("_defeatScreen");
            if (defeatScreenProp != null) defeatScreenProp.objectReferenceValue = defeatScreen;

            var marketManagerProp = so.FindProperty("_marketManager");
            if (marketManagerProp != null) marketManagerProp.objectReferenceValue = marketGameManager?.GetComponent<MarketGameManager>();

            var kitchenManagerProp = so.FindProperty("_kitchenManager");
            if (kitchenManagerProp != null) kitchenManagerProp.objectReferenceValue = kitchenGameManager?.GetComponent<KitchenGameManager>();

            // Wire Mamie Challenge references
            if (mamieSection != null)
            {
                var mamieSectionProp = so.FindProperty("_mamieSection");
                if (mamieSectionProp != null) mamieSectionProp.objectReferenceValue = mamieSection;
            }

            if (mamieGameManager != null)
            {
                var mamieManagerProp = so.FindProperty("_mamieManager");
                if (mamieManagerProp != null) mamieManagerProp.objectReferenceValue = mamieGameManager.GetComponent<MamieChallengeManager>();
            }

            if (mamieDialogueUI != null)
            {
                var mamieDialogueProp = so.FindProperty("_mamieDialogueUIObject");
                if (mamieDialogueProp != null) mamieDialogueProp.objectReferenceValue = mamieDialogueUI;
            }

            // Assign Level 1 as fallback config (LevelFlowManager resolves dynamically from LevelManager at runtime)
            var levelConfigProp = so.FindProperty("_levelConfig");
            if (levelConfigProp != null)
            {
                SO_LevelConfig levelConfig = AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(
                    "Assets/_Project/ScriptableObjects/Levels/Level_01_Alloco.asset");

                if (levelConfig != null)
                {
                    levelConfigProp.objectReferenceValue = levelConfig;
                    Debug.Log("[LevelPlay] Level_01_Alloco assigned as fallback. Runtime level is resolved from LevelManager.");
                }
                else
                {
                    Debug.LogWarning("[LevelPlay] No level config found. Run Sprint setup scripts first.");
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();

            Debug.Log("[LevelPlay] LevelFlowManager wired with all sections and UI screens");
        }

        // =============================================
        // Core Managers Setup
        // =============================================

        /// <summary>
        /// Ensures GameManager and LevelManager exist in the scene.
        /// LevelManager is populated with all SO_LevelConfig assets found in the project.
        /// </summary>
        private static void SetupCoreManagers()
        {
            // GameManager
            var (gmObj, gmCreated) = FindOrCreate("[GameManager]");
            EnsureComponent<GameManager>(gmObj);
            if (gmCreated)
                Debug.Log("[LevelPlay] Created [GameManager]");

            // LevelManager
            var (lmObj, lmCreated) = FindOrCreate("[LevelManager]");
            var levelManager = EnsureComponent<LevelManager>(lmObj);

            // Populate _allLevels with all SO_LevelConfig assets
            string[] guids = AssetDatabase.FindAssets("t:SO_LevelConfig", new[] { "Assets/_Project/ScriptableObjects/Levels" });
            if (guids.Length > 0)
            {
                var configs = new SO_LevelConfig[guids.Length];
                for (int i = 0; i < guids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    configs[i] = AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(path);
                }

                // Sort by levelNumber for clarity
                System.Array.Sort(configs, (a, b) =>
                {
                    int numA = a != null ? a.levelNumber : 0;
                    int numB = b != null ? b.levelNumber : 0;
                    return numA.CompareTo(numB);
                });

                SerializedObject lmSo = new SerializedObject(levelManager);
                var allLevelsProp = lmSo.FindProperty("_allLevels");
                allLevelsProp.arraySize = configs.Length;
                for (int i = 0; i < configs.Length; i++)
                {
                    allLevelsProp.GetArrayElementAtIndex(i).objectReferenceValue = configs[i];
                }
                lmSo.ApplyModifiedPropertiesWithoutUndo();

                Debug.Log($"[LevelPlay] LevelManager populated with {configs.Length} level configs.");
            }
            else
            {
                Debug.LogWarning("[LevelPlay] No SO_LevelConfig assets found in Assets/_Project/ScriptableObjects/Levels/");
            }

            // SceneLoader
            var (slObj, slCreated) = FindOrCreate("[SceneLoader]");
            EnsureComponent<SceneLoader>(slObj);
            if (slCreated)
                Debug.Log("[LevelPlay] Created [SceneLoader]");
        }

        // =============================================
        // Wire Existing Scene (re-wire LevelFlowManager)
        // =============================================

        [MenuItem("Mamie Cuisine/Wire LevelPlay Scene")]
        public static void WireExistingScene()
        {
            // Find LevelFlowManager in the current scene
            var flowManager = Object.FindFirstObjectByType<LevelFlowManager>();
            if (flowManager == null)
            {
                EditorUtility.DisplayDialog("Wire LevelPlay",
                    "LevelFlowManager not found in the current scene.\n" +
                    "Open the LevelPlay scene first, or run 'Setup LevelPlay Scene' to create it.",
                    "OK");
                return;
            }

            int wiredCount = 0;
            SerializedObject so = new SerializedObject(flowManager);

            // Find sections by name in the scene hierarchy
            wiredCount += WirePropertyByName(so, "_introSection", "IntroScreen");
            wiredCount += WirePropertyByName(so, "_marketSection", "MarketSection");
            wiredCount += WirePropertyByName(so, "_kitchenSection", "KitchenSection");
            wiredCount += WirePropertyByName(so, "_resultsSection", "ResultsSection");
            wiredCount += WirePropertyByName(so, "_victoryScreen", "VictoryScreen");
            wiredCount += WirePropertyByName(so, "_defeatScreen", "DefeatScreen");
            wiredCount += WirePropertyByName(so, "_mamieSection", "MamieSection");
            wiredCount += WirePropertyByName(so, "_powerUpSelectionSection", "PowerUpSelectionSection");
            wiredCount += WirePropertyByName(so, "_noLivesPopup", "NoLivesPopup");
            wiredCount += WirePropertyByName(so, "_creditMamiePopup", "CreditMamiePopup");
            wiredCount += WirePropertyByName(so, "_tutorialOverlay", "TutorialOverlay");
            wiredCount += WirePropertyByName(so, "_mamieDialogueUIObject", "MamieDialogueUI");
            wiredCount += WirePropertyByName(so, "_mamieHostessUIObject", "MamieHostessUI");

            // Wire component references
            var marketManager = Object.FindFirstObjectByType<MarketGameManager>();
            if (marketManager != null)
            {
                var prop = so.FindProperty("_marketManager");
                if (prop != null && prop.objectReferenceValue == null)
                {
                    prop.objectReferenceValue = marketManager;
                    wiredCount++;
                }
            }

            var kitchenManager = Object.FindFirstObjectByType<KitchenGameManager>();
            if (kitchenManager != null)
            {
                var prop = so.FindProperty("_kitchenManager");
                if (prop != null && prop.objectReferenceValue == null)
                {
                    prop.objectReferenceValue = kitchenManager;
                    wiredCount++;
                }
            }

            var mamieManager = Object.FindFirstObjectByType<MamieChallengeManager>();
            if (mamieManager != null)
            {
                var prop = so.FindProperty("_mamieManager");
                if (prop != null && prop.objectReferenceValue == null)
                {
                    prop.objectReferenceValue = mamieManager;
                    wiredCount++;
                }
            }

            var tutorialManager = Object.FindFirstObjectByType<TutorialManager>();
            if (tutorialManager != null)
            {
                var prop = so.FindProperty("_tutorialManager");
                if (prop != null && prop.objectReferenceValue == null)
                {
                    prop.objectReferenceValue = tutorialManager;
                    wiredCount++;
                }
            }

            var voiceManager = Object.FindFirstObjectByType<VoiceManager>();
            if (voiceManager != null)
            {
                var prop = so.FindProperty("_voiceManager");
                if (prop != null && prop.objectReferenceValue == null)
                {
                    prop.objectReferenceValue = voiceManager;
                    wiredCount++;
                }
            }

            // Wire TileSpriteConfig and isKitchenMode on MamieGrid's GridController
            var mamieGrid = Object.FindFirstObjectByType<MamieChallengeManager>();
            if (mamieGrid != null)
            {
                var mamieGridController = mamieGrid.GetComponentInChildren<GridController>();
                if (mamieGridController != null)
                {
                    SerializedObject mamieGridSO = new SerializedObject(mamieGridController);
                    var mamieSpriteProp = mamieGridSO.FindProperty("_tileSpriteConfig");
                    var mamieKitchenProp = mamieGridSO.FindProperty("_isKitchenMode");

                    var spriteConfig = AssetDatabase.LoadAssetAtPath<SO_TileSpriteConfig>(
                        "Assets/_Project/ScriptableObjects/TileSpriteConfig.asset");

                    if (mamieSpriteProp != null && spriteConfig != null && mamieSpriteProp.objectReferenceValue == null)
                    {
                        mamieSpriteProp.objectReferenceValue = spriteConfig;
                        wiredCount++;
                    }
                    if (mamieKitchenProp != null && !mamieKitchenProp.boolValue)
                    {
                        mamieKitchenProp.boolValue = true;
                        wiredCount++;
                    }

                    mamieGridSO.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(mamieGridController);
                }
            }

            // Assign Level 1 as fallback if missing (runtime resolves from LevelManager)
            var levelConfigProp = so.FindProperty("_levelConfig");
            if (levelConfigProp != null && levelConfigProp.objectReferenceValue == null)
            {
                SO_LevelConfig levelConfig = AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(
                    "Assets/_Project/ScriptableObjects/Levels/Level_01_Alloco.asset");
                if (levelConfig != null)
                {
                    levelConfigProp.objectReferenceValue = levelConfig;
                    wiredCount++;
                    Debug.Log("[WireLevelPlay] Level_01_Alloco assigned as fallback. Runtime level resolved from LevelManager.");
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(flowManager);

            Debug.Log($"[WireLevelPlay] Wired {wiredCount} reference(s) on LevelFlowManager.");
            EditorUtility.DisplayDialog("Wire LevelPlay",
                $"Wired {wiredCount} reference(s) on LevelFlowManager.\n\n" +
                "Save the scene (Ctrl+S) to persist changes.",
                "OK");
        }

        /// <summary>
        /// Finds a GameObject by name in the scene and assigns it to a SerializedProperty.
        /// Only assigns if the property is currently null.
        /// </summary>
        private static int WirePropertyByName(SerializedObject so, string propertyName, string gameObjectName)
        {
            var prop = so.FindProperty(propertyName);
            if (prop == null) return 0;
            if (prop.objectReferenceValue != null) return 0;

            // Search all root objects in the scene
            var allObjects = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
            foreach (var t in allObjects)
            {
                if (t.name == gameObjectName)
                {
                    prop.objectReferenceValue = t.gameObject;
                    Debug.Log($"[WireLevelPlay] {propertyName} -> {gameObjectName}");
                    return 1;
                }
            }

            Debug.LogWarning($"[WireLevelPlay] '{gameObjectName}' not found for {propertyName}");
            return 0;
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

        /// <summary>
        /// Finds an existing child GameObject by name under a parent, or creates a new one.
        /// If parent is null, searches scene root objects.
        /// </summary>
        private static (GameObject go, bool created) FindOrCreate(string name, Transform parent = null)
        {
            if (parent != null)
            {
                var existing = parent.Find(name);
                if (existing != null)
                    return (existing.gameObject, false);
            }
            else
            {
                var roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
                foreach (var root in roots)
                {
                    if (root.name == name)
                        return (root, false);
                }
            }

            var go = new GameObject(name);
            if (parent != null)
                go.transform.SetParent(parent, false);
            return (go, true);
        }

        /// <summary>
        /// Ensures a component of type T exists on the given GameObject.
        /// Returns the existing or newly added component.
        /// </summary>
        private static T EnsureComponent<T>(GameObject go) where T : Component
        {
            var comp = go.GetComponent<T>();
            if (comp == null)
                comp = go.AddComponent<T>();
            return comp;
        }
    }
}

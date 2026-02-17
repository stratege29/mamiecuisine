using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.UI;

/// <summary>
/// Editor tool for Sprint 11: Creates all UI canvases and components for the game.
/// Sets up MainMenu, HUDs (Market/Kitchen), Pause Menu, Settings, Popups, and Transitions.
///
/// NOW WITH SERIALIZEDFIELD WIRING - all components are fully wired after creation.
///
/// Menu: Mamie Cuisine > Sprint 11 > Setup UI
/// </summary>
public class Sprint11UISetup : EditorWindow
{
    private const float REFERENCE_WIDTH = 1080f;
    private const float REFERENCE_HEIGHT = 1920f;
    private const float MATCH_VALUE = 0.5f;
    private const int POPUP_SORT_ORDER = 50;
    private const int TRANSITION_SORT_ORDER = 100;

    [MenuItem("Mamie Cuisine/Sprint 11/Setup UI")]
    public static void ShowWindow()
    {
        GetWindow<Sprint11UISetup>("Sprint 11 UI Setup");
    }

    private Vector2 _scrollPosition;

    private void OnGUI()
    {
        GUILayout.Label("Sprint 11: UI Complete Setup", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        EditorGUILayout.HelpBox(
            "Creates UI canvases and components for Sprint 11.\n" +
            "Each button creates a Canvas with the appropriate components.\n" +
            "All canvases use ScaleWithScreenSize (1080x1920, match 0.5).\n" +
            "NOW INCLUDES SerializedField wiring for all components.",
            MessageType.Info);

        EditorGUILayout.Space();

        _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);

        GUILayout.Label("Screen Canvases", EditorStyles.boldLabel);

        if (GUILayout.Button("Create MainMenu Canvas"))
        {
            CreateMainMenuCanvas();
        }

        if (GUILayout.Button("Create HUD Market Canvas"))
        {
            CreateMarketHudCanvas();
        }

        if (GUILayout.Button("Create HUD Kitchen Canvas"))
        {
            CreateKitchenHudCanvas();
        }

        EditorGUILayout.Space();
        GUILayout.Label("Overlay Canvases", EditorStyles.boldLabel);

        if (GUILayout.Button("Create Pause Menu"))
        {
            CreatePauseMenuCanvas();
        }

        if (GUILayout.Button("Create Settings Screen"))
        {
            CreateSettingsCanvas();
        }

        if (GUILayout.Button("Create Popup Canvas"))
        {
            CreatePopupCanvas();
        }

        if (GUILayout.Button("Create Transition Canvas"))
        {
            CreateTransitionCanvas();
        }

        EditorGUILayout.Space();
        GUILayout.Label("Utilities", EditorStyles.boldLabel);

        if (GUILayout.Button("Apply SafeAreaHandler to All Canvases"))
        {
            ApplySafeAreaToAll();
        }

        if (GUILayout.Button("List All UI Canvases in Scene"))
        {
            ListAllCanvases();
        }

        if (GUILayout.Button("Wire All Existing UI in Scene"))
        {
            WireAllExistingUI();
        }

        EditorGUILayout.EndScrollView();
    }

    #region Canvas Creation

    private void CreateMainMenuCanvas()
    {
        var root = CreateBaseCanvas("MainMenu_Canvas", 0);
        var safeArea = CreateSafeAreaPanel(root.transform, "SafeArea");

        // Header
        var header = CreatePanel(safeArea.transform, "Header", new Vector2(0, 1), new Vector2(1, 1),
            new Vector2(0, -80), new Vector2(0, 0));
        var caurisText = CreateText(header.transform, "CaurisText", "500", TextAnchor.MiddleLeft,
            new Vector2(0, 0), new Vector2(0.3f, 1));
        var livesText = CreateText(header.transform, "LivesText", "5/5", TextAnchor.MiddleRight,
            new Vector2(0.7f, 0), new Vector2(1, 1));

        // Title
        var titleText = CreateText(safeArea.transform, "TitleText", "MAMIE CUISINE", TextAnchor.MiddleCenter,
            new Vector2(0.1f, 0.6f), new Vector2(0.9f, 0.85f), 60);

        // Buttons
        var buttonArea = CreatePanel(safeArea.transform, "ButtonArea",
            new Vector2(0.2f, 0.15f), new Vector2(0.8f, 0.55f));
        var playButton = CreateButton(buttonArea.transform, "PlayButton", "JOUER");
        var settingsButton = CreateButton(buttonArea.transform, "SettingsButton", "Parametres");
        var recipeBookButton = CreateButton(buttonArea.transform, "RecipeBookButton", "Cahier de Recettes");
        var shopButton = CreateButton(buttonArea.transform, "ShopButton", "Boutique");

        // Add vertical layout to button area
        var layout = buttonArea.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 20;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        // Player profile
        var playerNameText = CreateText(safeArea.transform, "PlayerName", "Joueur", TextAnchor.MiddleLeft,
            new Vector2(0, 0), new Vector2(0.4f, 0.08f));

        // Add MainMenuUI component and wire fields
        var mainMenuUI = root.AddComponent<MainMenuUI>();

        SerializedObject so = new SerializedObject(mainMenuUI);
        so.FindProperty("_titleText").objectReferenceValue = titleText;
        so.FindProperty("_playButton").objectReferenceValue = playButton;
        so.FindProperty("_settingsButton").objectReferenceValue = settingsButton;
        so.FindProperty("_recipeBookButton").objectReferenceValue = recipeBookButton;
        so.FindProperty("_shopButton").objectReferenceValue = shopButton;
        so.FindProperty("_caurisDisplay").objectReferenceValue = caurisText.gameObject;
        so.FindProperty("_livesDisplay").objectReferenceValue = livesText.gameObject;
        so.FindProperty("_playerNameText").objectReferenceValue = playerNameText;
        so.ApplyModifiedPropertiesWithoutUndo();

        root.SetActive(false); // Start hidden - shown by MainMenuUI on GameState.MainMenu

        Undo.RegisterCreatedObjectUndo(root, "Create MainMenu Canvas");
        Selection.activeGameObject = root;
        Debug.Log("[Sprint11UISetup] MainMenu Canvas created (inactive by default) with wired fields.");
    }

    private void CreateMarketHudCanvas()
    {
        var root = CreateBaseCanvas("MarketHud_Canvas", 10);
        var safeArea = CreateSafeAreaPanel(root.transform, "SafeArea");

        // Budget display (top left)
        var budgetText = CreateText(safeArea.transform, "BudgetText", "150", TextAnchor.MiddleLeft,
            new Vector2(0, 0.92f), new Vector2(0.3f, 1f), 36);

        // Basket area (right)
        var basketArea = CreatePanel(safeArea.transform, "BasketArea",
            new Vector2(0.78f, 0.15f), new Vector2(1f, 0.85f));

        // Power-up zone (bottom)
        var powerUpZone = CreatePanel(safeArea.transform, "PowerUpZone",
            new Vector2(0.1f, 0), new Vector2(0.7f, 0.12f));

        // Pause button (top right)
        var pauseButton = CreateButton(safeArea.transform, "PauseButton", "||",
            new Vector2(0.85f, 0.92f), new Vector2(1f, 1f));

        var marketHudUI = root.AddComponent<MarketHudUI>();

        SerializedObject so = new SerializedObject(marketHudUI);
        so.FindProperty("_budgetText").objectReferenceValue = budgetText;
        so.FindProperty("_pauseButton").objectReferenceValue = pauseButton;
        so.ApplyModifiedPropertiesWithoutUndo();

        Undo.RegisterCreatedObjectUndo(root, "Create Market HUD Canvas");
        Selection.activeGameObject = root;
        Debug.Log("[Sprint11UISetup] Market HUD Canvas created with wired fields.");
    }

    private void CreateKitchenHudCanvas()
    {
        var root = CreateBaseCanvas("KitchenHud_Canvas", 10);
        var safeArea = CreateSafeAreaPanel(root.transform, "SafeArea");

        // Recipe reminder (top) - placeholder for now
        CreatePanel(safeArea.transform, "RecipePanel",
            new Vector2(0, 0.92f), new Vector2(0.7f, 1f));

        // Score (top right)
        var scoreText = CreateText(safeArea.transform, "ScoreText", "0", TextAnchor.MiddleRight,
            new Vector2(0.6f, 0.92f), new Vector2(0.98f, 1f), 36);
        var multiplierText = CreateText(safeArea.transform, "MultiplierText", "x1", TextAnchor.MiddleRight,
            new Vector2(0.85f, 0.87f), new Vector2(0.98f, 0.92f), 24);

        // Pause button
        var pauseButton = CreateButton(safeArea.transform, "PauseButton", "||",
            new Vector2(0.85f, 0.92f), new Vector2(1f, 1f));

        // Create RecipeTrackerUI sub-component
        var recipeTrackerGO = new GameObject("RecipeTracker");
        recipeTrackerGO.transform.SetParent(safeArea.transform, false);
        var recipeRect = recipeTrackerGO.AddComponent<RectTransform>();
        recipeRect.anchorMin = new Vector2(0, 0.92f);
        recipeRect.anchorMax = new Vector2(0.7f, 1f);
        recipeRect.offsetMin = Vector2.zero;
        recipeRect.offsetMax = Vector2.zero;

        var ingredientIcon0 = CreateImage(recipeTrackerGO.transform, "IngredientIcon0", Color.white, false);
        var icon0Rect = ingredientIcon0.GetComponent<RectTransform>();
        icon0Rect.anchorMin = new Vector2(0.05f, 0.2f);
        icon0Rect.anchorMax = new Vector2(0.25f, 0.8f);
        icon0Rect.offsetMin = Vector2.zero;
        icon0Rect.offsetMax = Vector2.zero;

        var ingredientIcon1 = CreateImage(recipeTrackerGO.transform, "IngredientIcon1", Color.white, false);
        var icon1Rect = ingredientIcon1.GetComponent<RectTransform>();
        icon1Rect.anchorMin = new Vector2(0.3f, 0.2f);
        icon1Rect.anchorMax = new Vector2(0.5f, 0.8f);
        icon1Rect.offsetMin = Vector2.zero;
        icon1Rect.offsetMax = Vector2.zero;

        var ingredientIcon2 = CreateImage(recipeTrackerGO.transform, "IngredientIcon2", Color.white, false);
        var icon2Rect = ingredientIcon2.GetComponent<RectTransform>();
        icon2Rect.anchorMin = new Vector2(0.55f, 0.2f);
        icon2Rect.anchorMax = new Vector2(0.75f, 0.8f);
        icon2Rect.offsetMin = Vector2.zero;
        icon2Rect.offsetMax = Vector2.zero;

        var dishCounterText = CreateText(recipeTrackerGO.transform, "DishCounterText", "0/3",
            TextAnchor.MiddleCenter, new Vector2(0.78f, 0), new Vector2(0.95f, 1), 24);
        var dishNameText = CreateText(recipeTrackerGO.transform, "DishNameText", "Alloco",
            TextAnchor.MiddleLeft, new Vector2(0, 0), new Vector2(1, 0.3f), 18);

        var recipeTrackerUI = recipeTrackerGO.AddComponent<RecipeTrackerUI>();
        SerializedObject recipeTrackerSO = new SerializedObject(recipeTrackerUI);
        recipeTrackerSO.FindProperty("_ingredientIcon0").objectReferenceValue = ingredientIcon0.GetComponent<Image>();
        recipeTrackerSO.FindProperty("_ingredientIcon1").objectReferenceValue = ingredientIcon1.GetComponent<Image>();
        recipeTrackerSO.FindProperty("_ingredientIcon2").objectReferenceValue = ingredientIcon2.GetComponent<Image>();
        recipeTrackerSO.FindProperty("_dishCounterText").objectReferenceValue = dishCounterText;
        recipeTrackerSO.FindProperty("_dishNameText").objectReferenceValue = dishNameText;
        recipeTrackerSO.ApplyModifiedPropertiesWithoutUndo();

        // Create FireGaugeUI sub-component
        var fireGaugeGO = new GameObject("FireGauge");
        fireGaugeGO.transform.SetParent(safeArea.transform, false);
        var fireRect = fireGaugeGO.AddComponent<RectTransform>();
        fireRect.anchorMin = new Vector2(0, 0.15f);
        fireRect.anchorMax = new Vector2(0.08f, 0.85f);
        fireRect.offsetMin = Vector2.zero;
        fireRect.offsetMax = Vector2.zero;

        var barBackground = CreateImage(fireGaugeGO.transform, "BarBackground", new Color(0.3f, 0.3f, 0.3f), false);
        SetFullStretch(barBackground.GetComponent<RectTransform>());

        var fillImage = CreateImage(fireGaugeGO.transform, "FillImage", new Color(1f, 0.5f, 0f), false);
        var fillRect = fillImage.GetComponent<RectTransform>();
        fillRect.anchorMin = new Vector2(0.1f, 0.1f);
        fillRect.anchorMax = new Vector2(0.9f, 0.5f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        var fillImageComp = fillImage.GetComponent<Image>();
        fillImageComp.type = Image.Type.Filled;
        fillImageComp.fillMethod = Image.FillMethod.Vertical;

        var dangerOverlay = CreateImage(fireGaugeGO.transform, "DangerOverlay", new Color(1f, 0f, 0f, 0.3f), false);
        SetFullStretch(dangerOverlay.GetComponent<RectTransform>());
        dangerOverlay.SetActive(false);

        var fireMultiplierText = CreateText(fireGaugeGO.transform, "MultiplierText", "x1",
            TextAnchor.MiddleCenter, new Vector2(0, 0.9f), new Vector2(1, 1f), 18);
        var percentText = CreateText(fireGaugeGO.transform, "PercentText", "50%",
            TextAnchor.MiddleCenter, new Vector2(0, 0), new Vector2(1, 0.1f), 14);

        var fireGaugeUI = fireGaugeGO.AddComponent<FireGaugeUI>();
        SerializedObject fireGaugeSO = new SerializedObject(fireGaugeUI);
        fireGaugeSO.FindProperty("_fillImage").objectReferenceValue = fillImageComp;
        fireGaugeSO.FindProperty("_backgroundImage").objectReferenceValue = barBackground.GetComponent<Image>();
        fireGaugeSO.FindProperty("_dangerOverlay").objectReferenceValue = dangerOverlay.GetComponent<Image>();
        fireGaugeSO.FindProperty("_multiplierText").objectReferenceValue = fireMultiplierText;
        fireGaugeSO.FindProperty("_percentText").objectReferenceValue = percentText;
        fireGaugeSO.ApplyModifiedPropertiesWithoutUndo();

        // Create ActiveBonusUI sub-component
        var activeBonusGO = new GameObject("ActiveBonus");
        activeBonusGO.transform.SetParent(safeArea.transform, false);
        var bonusRect = activeBonusGO.AddComponent<RectTransform>();
        bonusRect.anchorMin = new Vector2(0.1f, 0.85f);
        bonusRect.anchorMax = new Vector2(0.5f, 0.92f);
        bonusRect.offsetMin = Vector2.zero;
        bonusRect.offsetMax = Vector2.zero;

        var maggiBadge = CreatePanel(activeBonusGO.transform, "MaggiBadge",
            new Vector2(0, 0), new Vector2(0.45f, 1));
        maggiBadge.SetActive(false);
        var maggiLabel = CreateText(maggiBadge.transform, "MaggiLabel", "MAGGI",
            TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, 16);

        var pimentBadge = CreatePanel(activeBonusGO.transform, "PimentBadge",
            new Vector2(0.55f, 0), new Vector2(1f, 1));
        pimentBadge.SetActive(false);
        var pimentLabel = CreateText(pimentBadge.transform, "PimentLabel", "PIMENT",
            TextAnchor.MiddleCenter, new Vector2(0, 0.6f), new Vector2(1, 1), 16);
        var timerText = CreateText(pimentBadge.transform, "TimerText", "10s",
            TextAnchor.MiddleCenter, new Vector2(0, 0.3f), new Vector2(1, 0.6f), 14);
        var fillBar = CreateImage(pimentBadge.transform, "FillBar", new Color(1f, 0.5f, 0f), false);
        var fillBarRect = fillBar.GetComponent<RectTransform>();
        fillBarRect.anchorMin = new Vector2(0.1f, 0);
        fillBarRect.anchorMax = new Vector2(0.9f, 0.2f);
        fillBarRect.offsetMin = Vector2.zero;
        fillBarRect.offsetMax = Vector2.zero;

        var activeBonusUI = activeBonusGO.AddComponent<ActiveBonusUI>();
        SerializedObject activeBonusSO = new SerializedObject(activeBonusUI);
        activeBonusSO.FindProperty("_maggiBadge").objectReferenceValue = maggiBadge;
        activeBonusSO.FindProperty("_maggiLabel").objectReferenceValue = maggiLabel;
        activeBonusSO.FindProperty("_pimentBadge").objectReferenceValue = pimentBadge;
        activeBonusSO.FindProperty("_pimentLabel").objectReferenceValue = pimentLabel;
        activeBonusSO.FindProperty("_pimentTimerText").objectReferenceValue = timerText;
        activeBonusSO.FindProperty("_pimentFillBar").objectReferenceValue = fillBar.GetComponent<Image>();
        activeBonusSO.ApplyModifiedPropertiesWithoutUndo();

        // Power-up zone (bottom)
        CreatePanel(safeArea.transform, "PowerUpZone",
            new Vector2(0.1f, 0), new Vector2(0.9f, 0.12f));

        var kitchenHudUI = root.AddComponent<KitchenHudUI>();

        SerializedObject so = new SerializedObject(kitchenHudUI);
        so.FindProperty("_scoreText").objectReferenceValue = scoreText;
        so.FindProperty("_multiplierText").objectReferenceValue = multiplierText;
        so.FindProperty("_pauseButton").objectReferenceValue = pauseButton;
        so.FindProperty("_recipeTrackerUI").objectReferenceValue = recipeTrackerUI;
        so.FindProperty("_fireGaugeUI").objectReferenceValue = fireGaugeUI;
        so.FindProperty("_activeBonusUI").objectReferenceValue = activeBonusUI;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Keep active — KitchenHudUI uses CanvasGroup (alpha=0) for hiding.
        // SetActive(false) would prevent OnEnable from firing, blocking event subscriptions.

        Undo.RegisterCreatedObjectUndo(root, "Create Kitchen HUD Canvas");
        Selection.activeGameObject = root;
        Debug.Log("[Sprint11UISetup] Kitchen HUD Canvas created with wired sub-components.");
    }

    private void CreatePauseMenuCanvas()
    {
        var root = CreateBaseCanvas("PauseMenu_Canvas", POPUP_SORT_ORDER);

        // Dark overlay
        var darkOverlay = CreateImage(root.transform, "DarkOverlay",
            new Color(0, 0, 0, 0.7f), true);

        // Central panel
        var centralPanel = CreatePanel(root.transform, "CentralPanel",
            new Vector2(0.1f, 0.2f), new Vector2(0.9f, 0.8f));
        var panelImg = centralPanel.AddComponent<Image>();
        panelImg.color = new Color(0.95f, 0.9f, 0.8f, 1f);

        // Buttons
        var resumeButton = CreateButton(centralPanel.transform, "ResumeButton", "Reprendre");
        var restartButton = CreateButton(centralPanel.transform, "RestartButton", "Recommencer");
        var quitButton = CreateButton(centralPanel.transform, "QuitButton", "Quitter");

        // Sound slider
        var soundSliderGO = new GameObject("SoundSlider");
        soundSliderGO.transform.SetParent(centralPanel.transform, false);
        var soundSliderRect = soundSliderGO.AddComponent<RectTransform>();
        soundSliderRect.sizeDelta = new Vector2(400, 40);
        var soundSlider = soundSliderGO.AddComponent<Slider>();
        soundSlider.minValue = 0;
        soundSlider.maxValue = 1;
        soundSlider.value = 0.8f;

        var soundLabel = CreateText(centralPanel.transform, "SoundLabel", "Son",
            TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, 24);

        // Music slider
        var musicSliderGO = new GameObject("MusicSlider");
        musicSliderGO.transform.SetParent(centralPanel.transform, false);
        var musicSliderRect = musicSliderGO.AddComponent<RectTransform>();
        musicSliderRect.sizeDelta = new Vector2(400, 40);
        var musicSlider = musicSliderGO.AddComponent<Slider>();
        musicSlider.minValue = 0;
        musicSlider.maxValue = 1;
        musicSlider.value = 0.8f;

        var musicLabel = CreateText(centralPanel.transform, "MusicLabel", "Musique",
            TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, 24);

        // Vibrations toggle
        var vibrationsToggleGO = new GameObject("VibrationsToggle");
        vibrationsToggleGO.transform.SetParent(centralPanel.transform, false);
        var vibrationsToggleRect = vibrationsToggleGO.AddComponent<RectTransform>();
        vibrationsToggleRect.sizeDelta = new Vector2(60, 40);
        var vibrationsToggle = vibrationsToggleGO.AddComponent<Toggle>();

        var layout = centralPanel.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 15;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.padding = new RectOffset(40, 40, 40, 40);
        layout.childControlWidth = true;
        layout.childControlHeight = true;

        // Countdown text
        var countdown = CreateText(root.transform, "CountdownText", "3",
            TextAnchor.MiddleCenter, new Vector2(0.3f, 0.35f), new Vector2(0.7f, 0.65f), 120);
        countdown.gameObject.SetActive(false);

        // Confirmation popup
        var confirmationPopupGO = new GameObject("ConfirmationPopup");
        confirmationPopupGO.transform.SetParent(root.transform, false);
        SetFullStretch(confirmationPopupGO.AddComponent<RectTransform>());
        var confirmationPopup = confirmationPopupGO.AddComponent<GenericPopupUI>();
        WireGenericPopupUI(confirmationPopupGO, confirmationPopup);
        confirmationPopupGO.SetActive(false);

        var pauseMenuUI = root.AddComponent<PauseMenuUI>();

        SerializedObject so = new SerializedObject(pauseMenuUI);
        so.FindProperty("_darkOverlay").objectReferenceValue = darkOverlay.GetComponent<Image>();
        so.FindProperty("_centralPanel").objectReferenceValue = centralPanel.GetComponent<RectTransform>();
        so.FindProperty("_resumeButton").objectReferenceValue = resumeButton;
        so.FindProperty("_restartButton").objectReferenceValue = restartButton;
        so.FindProperty("_quitButton").objectReferenceValue = quitButton;
        so.FindProperty("_soundSlider").objectReferenceValue = soundSlider;
        so.FindProperty("_musicSlider").objectReferenceValue = musicSlider;
        so.FindProperty("_soundLabel").objectReferenceValue = soundLabel;
        so.FindProperty("_musicLabel").objectReferenceValue = musicLabel;
        so.FindProperty("_vibrationsToggle").objectReferenceValue = vibrationsToggle;
        so.FindProperty("_countdownText").objectReferenceValue = countdown;
        so.FindProperty("_confirmationPopup").objectReferenceValue = confirmationPopup;
        so.ApplyModifiedPropertiesWithoutUndo();

        root.SetActive(false); // Start hidden

        Undo.RegisterCreatedObjectUndo(root, "Create Pause Menu Canvas");
        Selection.activeGameObject = root;
        Debug.Log("[Sprint11UISetup] Pause Menu Canvas created with wired fields.");
    }

    private void CreateSettingsCanvas()
    {
        var root = CreateBaseCanvas("Settings_Canvas", POPUP_SORT_ORDER);
        var safeArea = CreateSafeAreaPanel(root.transform, "SafeArea");

        // Title
        CreateText(safeArea.transform, "TitleText", "Parametres", TextAnchor.MiddleCenter,
            new Vector2(0.1f, 0.9f), new Vector2(0.9f, 1f), 40);

        // Content area with scroll
        var content = CreatePanel(safeArea.transform, "ContentArea",
            new Vector2(0.05f, 0.1f), new Vector2(0.95f, 0.88f));

        // Music volume slider
        var musicVolumeSliderGO = new GameObject("MusicVolumeSlider");
        musicVolumeSliderGO.transform.SetParent(content.transform, false);
        var musicSliderRect = musicVolumeSliderGO.AddComponent<RectTransform>();
        musicSliderRect.sizeDelta = new Vector2(500, 40);
        var musicVolumeSlider = musicVolumeSliderGO.AddComponent<Slider>();
        musicVolumeSlider.minValue = 0;
        musicVolumeSlider.maxValue = 1;
        musicVolumeSlider.value = 0.8f;

        var musicVolumeLabel = CreateText(content.transform, "MusicVolumeLabel", "Musique",
            TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, 24);

        // SFX volume slider
        var sfxVolumeSliderGO = new GameObject("SFXVolumeSlider");
        sfxVolumeSliderGO.transform.SetParent(content.transform, false);
        var sfxSliderRect = sfxVolumeSliderGO.AddComponent<RectTransform>();
        sfxSliderRect.sizeDelta = new Vector2(500, 40);
        var sfxVolumeSlider = sfxVolumeSliderGO.AddComponent<Slider>();
        sfxVolumeSlider.minValue = 0;
        sfxVolumeSlider.maxValue = 1;
        sfxVolumeSlider.value = 0.8f;

        var sfxVolumeLabel = CreateText(content.transform, "SFXVolumeLabel", "Sons",
            TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, 24);

        // Voice volume slider
        var voiceVolumeSliderGO = new GameObject("VoiceVolumeSlider");
        voiceVolumeSliderGO.transform.SetParent(content.transform, false);
        var voiceSliderRect = voiceVolumeSliderGO.AddComponent<RectTransform>();
        voiceSliderRect.sizeDelta = new Vector2(500, 40);
        var voiceVolumeSlider = voiceVolumeSliderGO.AddComponent<Slider>();
        voiceVolumeSlider.minValue = 0;
        voiceVolumeSlider.maxValue = 1;
        voiceVolumeSlider.value = 0.8f;

        var voiceVolumeLabel = CreateText(content.transform, "VoiceVolumeLabel", "Voix",
            TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, 24);

        // Vibrations toggle
        var vibrationsToggleGO = new GameObject("VibrationsToggle");
        vibrationsToggleGO.transform.SetParent(content.transform, false);
        var vibrationsToggleRect = vibrationsToggleGO.AddComponent<RectTransform>();
        vibrationsToggleRect.sizeDelta = new Vector2(60, 40);
        var vibrationsToggle = vibrationsToggleGO.AddComponent<Toggle>();

        // Language buttons
        var frenchButton = CreateButton(content.transform, "FrenchButton", "Français");
        var englishButton = CreateButton(content.transform, "EnglishButton", "English");

        var frenchHighlight = CreateImage(frenchButton.gameObject.transform, "FrenchHighlight",
            new Color(1f, 0.8f, 0f, 0.5f), true);
        frenchHighlight.SetActive(true);

        var englishHighlight = CreateImage(englishButton.gameObject.transform, "EnglishHighlight",
            new Color(1f, 0.8f, 0f, 0.5f), true);
        englishHighlight.SetActive(false);

        // Notifications toggle
        var notificationsToggleGO = new GameObject("NotificationsToggle");
        notificationsToggleGO.transform.SetParent(content.transform, false);
        var notificationsToggleRect = notificationsToggleGO.AddComponent<RectTransform>();
        notificationsToggleRect.sizeDelta = new Vector2(60, 40);
        var notificationsToggle = notificationsToggleGO.AddComponent<Toggle>();

        // Credits button
        var creditsButton = CreateButton(content.transform, "CreditsButton", "Credits");

        // Version text
        var versionText = CreateText(content.transform, "VersionText", "v1.0.0",
            TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, 18);

        // Back button
        var backButton = CreateButton(safeArea.transform, "BackButton", "Retour",
            new Vector2(0.3f, 0.02f), new Vector2(0.7f, 0.08f));

        // Add vertical layout to content area
        var layout = content.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 20;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.padding = new RectOffset(20, 20, 20, 20);
        layout.childControlWidth = true;
        layout.childControlHeight = false;

        var settingsScreenUI = root.AddComponent<SettingsScreenUI>();

        SerializedObject so = new SerializedObject(settingsScreenUI);
        so.FindProperty("_musicVolumeSlider").objectReferenceValue = musicVolumeSlider;
        so.FindProperty("_musicVolumeLabel").objectReferenceValue = musicVolumeLabel;
        so.FindProperty("_sfxVolumeSlider").objectReferenceValue = sfxVolumeSlider;
        so.FindProperty("_sfxVolumeLabel").objectReferenceValue = sfxVolumeLabel;
        so.FindProperty("_voiceVolumeSlider").objectReferenceValue = voiceVolumeSlider;
        so.FindProperty("_voiceVolumeLabel").objectReferenceValue = voiceVolumeLabel;
        so.FindProperty("_vibrationsToggle").objectReferenceValue = vibrationsToggle;
        so.FindProperty("_frenchButton").objectReferenceValue = frenchButton;
        so.FindProperty("_englishButton").objectReferenceValue = englishButton;
        so.FindProperty("_frenchHighlight").objectReferenceValue = frenchHighlight.GetComponent<Image>();
        so.FindProperty("_englishHighlight").objectReferenceValue = englishHighlight.GetComponent<Image>();
        so.FindProperty("_notificationsToggle").objectReferenceValue = notificationsToggle;
        so.FindProperty("_creditsButton").objectReferenceValue = creditsButton;
        so.FindProperty("_backButton").objectReferenceValue = backButton;
        so.FindProperty("_versionText").objectReferenceValue = versionText;
        so.ApplyModifiedPropertiesWithoutUndo();

        root.SetActive(false);

        Undo.RegisterCreatedObjectUndo(root, "Create Settings Canvas");
        Selection.activeGameObject = root;
        Debug.Log("[Sprint11UISetup] Settings Canvas created with wired fields.");
    }

    private void CreatePopupCanvas()
    {
        var root = CreateBaseCanvas("Popup_Canvas", POPUP_SORT_ORDER + 10);

        // Generic popup
        var genericPopup = new GameObject("GenericPopup");
        genericPopup.transform.SetParent(root.transform, false);
        SetFullStretch(genericPopup.AddComponent<RectTransform>());
        var genericPopupUI = genericPopup.AddComponent<GenericPopupUI>();
        WireGenericPopupUI(genericPopup, genericPopupUI);
        genericPopup.SetActive(false);

        // Level unlocked popup
        var levelUnlocked = new GameObject("LevelUnlockedPopup");
        levelUnlocked.transform.SetParent(root.transform, false);
        SetFullStretch(levelUnlocked.AddComponent<RectTransform>());
        levelUnlocked.AddComponent<LevelUnlockedPopupUI>();
        levelUnlocked.SetActive(false);

        // New record popup
        var newRecord = new GameObject("NewRecordPopup");
        newRecord.transform.SetParent(root.transform, false);
        SetFullStretch(newRecord.AddComponent<RectTransform>());
        newRecord.AddComponent<NewRecordPopupUI>();
        newRecord.SetActive(false);

        root.SetActive(false); // Start hidden - popups activate themselves when needed

        Undo.RegisterCreatedObjectUndo(root, "Create Popup Canvas");
        Selection.activeGameObject = root;
        Debug.Log("[Sprint11UISetup] Popup Canvas created (inactive by default) with wired GenericPopupUI.");
    }

    private void WireGenericPopupUI(GameObject popupGO, GenericPopupUI genericPopupUI)
    {
        // Create internal hierarchy
        var darkOverlay = CreateImage(popupGO.transform, "DarkOverlay",
            new Color(0, 0, 0, 0.7f), true);

        var popupPanel = CreatePanel(popupGO.transform, "PopupPanel",
            new Vector2(0.1f, 0.3f), new Vector2(0.9f, 0.7f));
        var panelImg = popupPanel.AddComponent<Image>();
        panelImg.color = new Color(0.95f, 0.9f, 0.8f, 1f);

        var titleText = CreateText(popupPanel.transform, "TitleText", "Titre",
            TextAnchor.MiddleCenter, new Vector2(0.1f, 0.75f), new Vector2(0.9f, 0.95f), 32);

        var messageText = CreateText(popupPanel.transform, "MessageText", "Message",
            TextAnchor.MiddleCenter, new Vector2(0.1f, 0.4f), new Vector2(0.9f, 0.7f), 24);

        var buttonContainer = CreatePanel(popupPanel.transform, "ButtonContainer",
            new Vector2(0.1f, 0.05f), new Vector2(0.9f, 0.35f));
        var hLayout = buttonContainer.AddComponent<HorizontalLayoutGroup>();
        hLayout.spacing = 20;
        hLayout.childAlignment = TextAnchor.MiddleCenter;
        hLayout.childControlWidth = true;
        hLayout.childControlHeight = true;
        hLayout.padding = new RectOffset(10, 10, 10, 10);

        var confirmButton = CreateButton(buttonContainer.transform, "ConfirmButton", "Oui");
        var confirmButtonText = confirmButton.GetComponentInChildren<Text>();

        var cancelButton = CreateButton(buttonContainer.transform, "CancelButton", "Non");
        var cancelButtonText = cancelButton.GetComponentInChildren<Text>();

        // Wire the GenericPopupUI
        SerializedObject so = new SerializedObject(genericPopupUI);
        so.FindProperty("_darkOverlay").objectReferenceValue = darkOverlay.GetComponent<Image>();
        so.FindProperty("_popupPanel").objectReferenceValue = popupPanel.GetComponent<RectTransform>();
        so.FindProperty("_titleText").objectReferenceValue = titleText;
        so.FindProperty("_messageText").objectReferenceValue = messageText;
        so.FindProperty("_confirmButton").objectReferenceValue = confirmButton;
        so.FindProperty("_cancelButton").objectReferenceValue = cancelButton;
        so.FindProperty("_confirmButtonText").objectReferenceValue = confirmButtonText;
        so.FindProperty("_cancelButtonText").objectReferenceValue = cancelButtonText;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private void CreateTransitionCanvas()
    {
        var root = CreateBaseCanvas("Transition_Canvas", TRANSITION_SORT_ORDER);

        // Fade overlay
        var fadeOverlay = CreateImage(root.transform, "FadeOverlay",
            new Color(0, 0, 0, 0), true);

        // Add CanvasGroup for efficient fading
        var fadeCanvasGroup = fadeOverlay.AddComponent<CanvasGroup>();
        fadeCanvasGroup.alpha = 0;
        fadeCanvasGroup.blocksRaycasts = false;

        // Wipe panel (starts off-screen)
        var wipePanel = new GameObject("WipePanel");
        wipePanel.transform.SetParent(root.transform, false);
        var wipeRect = wipePanel.AddComponent<RectTransform>();
        wipeRect.anchorMin = new Vector2(-1, 0);
        wipeRect.anchorMax = new Vector2(0, 1);
        wipeRect.offsetMin = Vector2.zero;
        wipeRect.offsetMax = Vector2.zero;
        var wipeImg = wipePanel.AddComponent<Image>();
        wipeImg.color = new Color(0.2f, 0.15f, 0.1f, 1f);

        // Loading screen
        var loadingScreen = new GameObject("LoadingScreen");
        loadingScreen.transform.SetParent(root.transform, false);
        SetFullStretch(loadingScreen.AddComponent<RectTransform>());

        var loadingScreenUI = loadingScreen.AddComponent<LoadingScreenUI>();

        // Create loading screen elements
        var progressBarGO = new GameObject("ProgressBar");
        progressBarGO.transform.SetParent(loadingScreen.transform, false);
        var progressBarRect = progressBarGO.AddComponent<RectTransform>();
        progressBarRect.anchorMin = new Vector2(0.1f, 0.4f);
        progressBarRect.anchorMax = new Vector2(0.9f, 0.45f);
        progressBarRect.offsetMin = Vector2.zero;
        progressBarRect.offsetMax = Vector2.zero;
        var progressBar = progressBarGO.AddComponent<Slider>();
        progressBar.minValue = 0;
        progressBar.maxValue = 1;
        progressBar.value = 0;

        var loadingText = CreateText(loadingScreen.transform, "LoadingText", "Chargement...",
            TextAnchor.MiddleCenter, new Vector2(0.2f, 0.5f), new Vector2(0.8f, 0.6f), 32);

        var tipText = CreateText(loadingScreen.transform, "TipText", "Conseil du jour",
            TextAnchor.MiddleCenter, new Vector2(0.1f, 0.2f), new Vector2(0.9f, 0.35f), 24);

        var mamieImage = CreateImage(loadingScreen.transform, "MamieImage", Color.white, false);
        var mamieRect = mamieImage.GetComponent<RectTransform>();
        mamieRect.anchorMin = new Vector2(0.35f, 0.65f);
        mamieRect.anchorMax = new Vector2(0.65f, 0.85f);
        mamieRect.offsetMin = Vector2.zero;
        mamieRect.offsetMax = Vector2.zero;

        // Wire LoadingScreenUI
        SerializedObject loadingSO = new SerializedObject(loadingScreenUI);
        loadingSO.FindProperty("_progressBar").objectReferenceValue = progressBar;
        loadingSO.FindProperty("_loadingText").objectReferenceValue = loadingText;
        loadingSO.FindProperty("_tipText").objectReferenceValue = tipText;
        loadingSO.FindProperty("_mamieImage").objectReferenceValue = mamieImage.GetComponent<Image>();
        loadingSO.ApplyModifiedPropertiesWithoutUndo();

        loadingScreen.SetActive(false);

        // Score text for kitchen->result transition
        var scoreText = CreateText(root.transform, "TransitionScoreText", "",
            TextAnchor.MiddleCenter, new Vector2(0.2f, 0.4f), new Vector2(0.8f, 0.6f), 72);
        scoreText.gameObject.SetActive(false);

        var transitionManagerUI = root.AddComponent<TransitionManagerUI>();

        SerializedObject so = new SerializedObject(transitionManagerUI);
        so.FindProperty("_fadeOverlay").objectReferenceValue = fadeOverlay.GetComponent<Image>();
        so.FindProperty("_fadeCanvasGroup").objectReferenceValue = fadeCanvasGroup;
        so.FindProperty("_wipePanel").objectReferenceValue = wipeRect;
        so.FindProperty("_loadingScreen").objectReferenceValue = loadingScreenUI;
        so.FindProperty("_transitionScoreText").objectReferenceValue = scoreText;
        so.ApplyModifiedPropertiesWithoutUndo();

        root.SetActive(false); // Start hidden - shown by TransitionManagerUI on TransitionRequestedEvent

        Undo.RegisterCreatedObjectUndo(root, "Create Transition Canvas");
        Selection.activeGameObject = root;
        Debug.Log("[Sprint11UISetup] Transition Canvas created (inactive by default) with wired fields.");
    }

    #endregion

    #region SafeArea Utility

    private void ApplySafeAreaToAll()
    {
        var canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        int count = 0;

        foreach (var canvas in canvases)
        {
            // Look for first child panel
            if (canvas.transform.childCount > 0)
            {
                var firstChild = canvas.transform.GetChild(0);
                if (firstChild.GetComponent<SafeAreaHandler>() == null)
                {
                    Undo.AddComponent<SafeAreaHandler>(firstChild.gameObject);
                    count++;
                }
            }
        }

        Debug.Log($"[Sprint11UISetup] Added SafeAreaHandler to {count} canvas children.");
        EditorUtility.DisplayDialog("Sprint 11 Setup",
            $"Added SafeAreaHandler to {count} canvas(es).", "OK");
    }

    private void ListAllCanvases()
    {
        var canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        Debug.Log($"[Sprint11UISetup] Found {canvases.Length} canvases in scene:");

        foreach (var canvas in canvases)
        {
            var scaler = canvas.GetComponent<CanvasScaler>();
            string scalerInfo = scaler != null ?
                $"ScaleMode={scaler.uiScaleMode}, Ref={scaler.referenceResolution}" : "No scaler";
            Debug.Log($"  {canvas.gameObject.name}: SortOrder={canvas.sortingOrder}, {scalerInfo}");
        }
    }

    private void WireAllExistingUI()
    {
        int totalWired = 0;

        // Wire MainMenuUI
        var mainMenuUIs = FindObjectsByType<MainMenuUI>(FindObjectsSortMode.None);
        foreach (var mainMenuUI in mainMenuUIs)
        {
            var root = mainMenuUI.transform;
            SerializedObject so = new SerializedObject(mainMenuUI);

            WireFieldByName(so, "_titleText", root, "TitleText", typeof(Text));
            WireFieldByName(so, "_playButton", root, "PlayButton", typeof(Button));
            WireFieldByName(so, "_settingsButton", root, "SettingsButton", typeof(Button));
            WireFieldByName(so, "_recipeBookButton", root, "RecipeBookButton", typeof(Button));
            WireFieldByName(so, "_shopButton", root, "ShopButton", typeof(Button));
            WireGameObjectByName(so, "_caurisDisplay", root, "CaurisText");
            WireGameObjectByName(so, "_livesDisplay", root, "LivesText");
            WireFieldByName(so, "_playerNameText", root, "PlayerName", typeof(Text));

            so.ApplyModifiedPropertiesWithoutUndo();
            totalWired++;
        }

        // Wire MarketHudUI
        var marketHudUIs = FindObjectsByType<MarketHudUI>(FindObjectsSortMode.None);
        foreach (var marketHudUI in marketHudUIs)
        {
            var root = marketHudUI.transform;
            SerializedObject so = new SerializedObject(marketHudUI);

            WireFieldByName(so, "_budgetText", root, "BudgetText", typeof(Text));
            WireFieldByName(so, "_pauseButton", root, "PauseButton", typeof(Button));

            so.ApplyModifiedPropertiesWithoutUndo();
            totalWired++;
        }

        // Wire KitchenHudUI
        var kitchenHudUIs = FindObjectsByType<KitchenHudUI>(FindObjectsSortMode.None);
        foreach (var kitchenHudUI in kitchenHudUIs)
        {
            var root = kitchenHudUI.transform;
            SerializedObject so = new SerializedObject(kitchenHudUI);

            WireFieldByName(so, "_scoreText", root, "ScoreText", typeof(Text));
            WireFieldByName(so, "_multiplierText", root, "MultiplierText", typeof(Text));
            WireFieldByName(so, "_pauseButton", root, "PauseButton", typeof(Button));
            WireFieldByName(so, "_recipeTrackerUI", root, "RecipeTracker", typeof(RecipeTrackerUI));
            WireFieldByName(so, "_fireGaugeUI", root, "FireGauge", typeof(FireGaugeUI));
            WireFieldByName(so, "_activeBonusUI", root, "ActiveBonus", typeof(ActiveBonusUI));

            so.ApplyModifiedPropertiesWithoutUndo();
            totalWired++;
        }

        // Wire PauseMenuUI
        var pauseMenuUIs = FindObjectsByType<PauseMenuUI>(FindObjectsSortMode.None);
        foreach (var pauseMenuUI in pauseMenuUIs)
        {
            var root = pauseMenuUI.transform;
            SerializedObject so = new SerializedObject(pauseMenuUI);

            WireFieldByName(so, "_darkOverlay", root, "DarkOverlay", typeof(Image));
            WireFieldByName(so, "_centralPanel", root, "CentralPanel", typeof(RectTransform));
            WireFieldByName(so, "_resumeButton", root, "ResumeButton", typeof(Button));
            WireFieldByName(so, "_restartButton", root, "RestartButton", typeof(Button));
            WireFieldByName(so, "_quitButton", root, "QuitButton", typeof(Button));
            WireFieldByName(so, "_soundSlider", root, "SoundSlider", typeof(Slider));
            WireFieldByName(so, "_musicSlider", root, "MusicSlider", typeof(Slider));
            WireFieldByName(so, "_soundLabel", root, "SoundLabel", typeof(Text));
            WireFieldByName(so, "_musicLabel", root, "MusicLabel", typeof(Text));
            WireFieldByName(so, "_vibrationsToggle", root, "VibrationsToggle", typeof(Toggle));
            WireFieldByName(so, "_countdownText", root, "CountdownText", typeof(Text));
            WireFieldByName(so, "_confirmationPopup", root, "ConfirmationPopup", typeof(GenericPopupUI));

            so.ApplyModifiedPropertiesWithoutUndo();
            totalWired++;
        }

        // Wire SettingsScreenUI
        var settingsScreenUIs = FindObjectsByType<SettingsScreenUI>(FindObjectsSortMode.None);
        foreach (var settingsScreenUI in settingsScreenUIs)
        {
            var root = settingsScreenUI.transform;
            SerializedObject so = new SerializedObject(settingsScreenUI);

            WireFieldByName(so, "_musicVolumeSlider", root, "MusicVolumeSlider", typeof(Slider));
            WireFieldByName(so, "_musicVolumeLabel", root, "MusicVolumeLabel", typeof(Text));
            WireFieldByName(so, "_sfxVolumeSlider", root, "SFXVolumeSlider", typeof(Slider));
            WireFieldByName(so, "_sfxVolumeLabel", root, "SFXVolumeLabel", typeof(Text));
            WireFieldByName(so, "_voiceVolumeSlider", root, "VoiceVolumeSlider", typeof(Slider));
            WireFieldByName(so, "_voiceVolumeLabel", root, "VoiceVolumeLabel", typeof(Text));
            WireFieldByName(so, "_vibrationsToggle", root, "VibrationsToggle", typeof(Toggle));
            WireFieldByName(so, "_frenchButton", root, "FrenchButton", typeof(Button));
            WireFieldByName(so, "_englishButton", root, "EnglishButton", typeof(Button));
            WireFieldByName(so, "_frenchHighlight", root, "FrenchHighlight", typeof(Image));
            WireFieldByName(so, "_englishHighlight", root, "EnglishHighlight", typeof(Image));
            WireFieldByName(so, "_notificationsToggle", root, "NotificationsToggle", typeof(Toggle));
            WireFieldByName(so, "_creditsButton", root, "CreditsButton", typeof(Button));
            WireFieldByName(so, "_backButton", root, "BackButton", typeof(Button));
            WireFieldByName(so, "_versionText", root, "VersionText", typeof(Text));

            so.ApplyModifiedPropertiesWithoutUndo();
            totalWired++;
        }

        // Wire TransitionManagerUI
        var transitionManagerUIs = FindObjectsByType<TransitionManagerUI>(FindObjectsSortMode.None);
        foreach (var transitionManagerUI in transitionManagerUIs)
        {
            var root = transitionManagerUI.transform;
            SerializedObject so = new SerializedObject(transitionManagerUI);

            WireFieldByName(so, "_fadeOverlay", root, "FadeOverlay", typeof(Image));
            WireFieldByName(so, "_fadeCanvasGroup", root, "FadeOverlay", typeof(CanvasGroup));
            WireFieldByName(so, "_wipePanel", root, "WipePanel", typeof(RectTransform));
            WireFieldByName(so, "_loadingScreen", root, "LoadingScreen", typeof(LoadingScreenUI));
            WireFieldByName(so, "_transitionScoreText", root, "TransitionScoreText", typeof(Text));

            so.ApplyModifiedPropertiesWithoutUndo();
            totalWired++;
        }

        // Wire LoadingScreenUI
        var loadingScreenUIs = FindObjectsByType<LoadingScreenUI>(FindObjectsSortMode.None);
        foreach (var loadingScreenUI in loadingScreenUIs)
        {
            var root = loadingScreenUI.transform;
            SerializedObject so = new SerializedObject(loadingScreenUI);

            WireFieldByName(so, "_progressBar", root, "ProgressBar", typeof(Slider));
            WireFieldByName(so, "_loadingText", root, "LoadingText", typeof(Text));
            WireFieldByName(so, "_tipText", root, "TipText", typeof(Text));
            WireFieldByName(so, "_mamieImage", root, "MamieImage", typeof(Image));

            so.ApplyModifiedPropertiesWithoutUndo();
            totalWired++;
        }

        Debug.Log($"[Sprint11UISetup] Wired {totalWired} existing UI components in scene.");
        EditorUtility.DisplayDialog("Sprint 11 Setup",
            $"Wired {totalWired} existing UI component(s).", "OK");
    }

    private void WireFieldByName(SerializedObject so, string fieldName, Transform root, string childName, System.Type componentType)
    {
        var prop = so.FindProperty(fieldName);
        if (prop == null) return;

        var child = root.Find(childName);
        if (child == null)
        {
            // Try recursive search
            child = FindChildRecursive(root, childName);
        }

        if (child != null)
        {
            var component = child.GetComponent(componentType);
            if (component != null)
            {
                prop.objectReferenceValue = component;
            }
        }
    }

    private void WireGameObjectByName(SerializedObject so, string fieldName, Transform root, string childName)
    {
        var prop = so.FindProperty(fieldName);
        if (prop == null) return;

        var child = root.Find(childName);
        if (child == null)
        {
            // Try recursive search
            child = FindChildRecursive(root, childName);
        }

        if (child != null)
        {
            prop.objectReferenceValue = child.gameObject;
        }
    }

    private Transform FindChildRecursive(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name) return child;

            var result = FindChildRecursive(child, name);
            if (result != null) return result;
        }
        return null;
    }

    #endregion

    #region Helpers

    private GameObject CreateBaseCanvas(string name, int sortOrder)
    {
        var go = new GameObject(name);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortOrder;

        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(REFERENCE_WIDTH, REFERENCE_HEIGHT);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = MATCH_VALUE;

        go.AddComponent<GraphicRaycaster>();

        return go;
    }

    private GameObject CreateSafeAreaPanel(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rect = go.AddComponent<RectTransform>();
        SetFullStretch(rect);
        go.AddComponent<SafeAreaHandler>();
        return go;
    }

    private GameObject CreatePanel(Transform parent, string name,
        Vector2 anchorMin, Vector2 anchorMax,
        Vector2 offsetMin = default, Vector2 offsetMax = default)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rect = go.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        return go;
    }

    private Text CreateText(Transform parent, string name, string text,
        TextAnchor alignment, Vector2 anchorMin, Vector2 anchorMax, int fontSize = 28)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rect = go.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var textComp = go.AddComponent<Text>();
        textComp.text = text;
        textComp.alignment = alignment;
        textComp.fontSize = fontSize;
        textComp.color = Color.black;
        textComp.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        return textComp;
    }

    private Button CreateButton(Transform parent, string name, string label,
        Vector2 anchorMin = default, Vector2 anchorMax = default)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rect = go.AddComponent<RectTransform>();

        if (anchorMin != default || anchorMax != default)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
        else
        {
            rect.sizeDelta = new Vector2(400, 80);
        }

        var img = go.AddComponent<Image>();
        img.color = new Color(0.9f, 0.7f, 0.3f, 1f);

        var button = go.AddComponent<Button>();
        button.targetGraphic = img;

        // Label text
        var textGo = new GameObject("Label");
        textGo.transform.SetParent(go.transform, false);
        var textRect = textGo.AddComponent<RectTransform>();
        SetFullStretch(textRect);
        var textComp = textGo.AddComponent<Text>();
        textComp.text = label;
        textComp.alignment = TextAnchor.MiddleCenter;
        textComp.fontSize = 28;
        textComp.color = Color.white;
        textComp.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        return button;
    }

    private GameObject CreateImage(Transform parent, string name, Color color, bool fullStretch)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rect = go.AddComponent<RectTransform>();
        if (fullStretch) SetFullStretch(rect);

        var img = go.AddComponent<Image>();
        img.color = color;

        return go;
    }

    private void SetFullStretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    #endregion
}

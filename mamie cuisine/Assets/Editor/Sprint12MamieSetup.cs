using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using System.IO;
using System.Collections.Generic;

/// <summary>
/// Sprint 12 editor setup tool: auto-creates scene GameObjects, wires serialized fields,
/// populates SO_MamieData assets with voice phrases, hostess dialogues, gallery info,
/// and validates Sprint 12 deliverables.
///
/// Menu: Mamie Cuisine > Sprint 12 > Setup Complet (Scene + Data)
/// Menu: Mamie Cuisine > Sprint 12 > Setup Scene Objects Only
/// Menu: Mamie Cuisine > Sprint 12 > Setup Data Only
/// Menu: Mamie Cuisine > Sprint 12 > Validate Deliverables
/// </summary>
public class Sprint12MamieSetup : EditorWindow
{
    #region Menu Items

    [MenuItem("Mamie Cuisine/Sprint 12/Setup Complet (Scene + Data)")]
    public static void SetupAll()
    {
        SetupSceneObjects();
        PopulateMamieVoicePhrases();
        PopulateMamieHostessDialogues();
        PopulateMamieGalleryInfo();
        AssignMamiesToLevels();

        Debug.Log("[Sprint12] Setup complet termine !");
        EditorUtility.DisplayDialog("Sprint 12",
            "Setup complet termine !\n\n" +
            "- Scene objects crees et cables\n" +
            "- Voice phrases populees\n" +
            "- Hostess dialogues populees\n" +
            "- Gallery info populee\n" +
            "- Mamies assignees aux levels",
            "OK");
    }

    [MenuItem("Mamie Cuisine/Sprint 12/Setup Scene Objects Only")]
    public static void SetupSceneObjectsMenu()
    {
        SetupSceneObjects();

        EditorUtility.DisplayDialog("Sprint 12",
            "Scene objects crees et cables.\nVoir Console pour details.",
            "OK");
    }

    [MenuItem("Mamie Cuisine/Sprint 12/Setup Data Only")]
    public static void SetupDataOnly()
    {
        PopulateMamieVoicePhrases();
        PopulateMamieHostessDialogues();
        PopulateMamieGalleryInfo();

        EditorUtility.DisplayDialog("Sprint 12",
            "Mamie data populee pour les 6 Mamies.",
            "OK");
    }

    [MenuItem("Mamie Cuisine/Sprint 12/Validate Deliverables")]
    public static void ValidateDeliverables()
    {
        int issues = 0;
        string report = "=== Sprint 12 Validation Report ===\n\n";

        // Check Mamie data assets
        string mamiesPath = "Assets/_Project/ScriptableObjects/Mamies";
        string[] mamieGuids = AssetDatabase.FindAssets("t:SO_MamieData", new[] { mamiesPath });

        report += $"[Mamie Assets] Found {mamieGuids.Length}/6 Mamie data assets\n";
        if (mamieGuids.Length < 6)
        {
            issues++;
            report += "  WARNING: Expected 6 Mamie assets\n";
        }

        // Check scripts exist
        string[] requiredScripts = new string[]
        {
            "Assets/_Project/Scripts/Gameplay/VoiceManager.cs",
            "Assets/_Project/Scripts/UI/MamieHostessUI.cs",
            "Assets/_Project/Scripts/UI/SubtitleUI.cs",
            "Assets/_Project/Scripts/UI/MamieGalleryUI.cs",
            "Assets/_Project/Scripts/UI/MamieGalleryEntryUI.cs"
        };

        report += "\n[Sprint 12 Scripts]\n";
        foreach (string scriptPath in requiredScripts)
        {
            bool exists = File.Exists(Path.Combine(Application.dataPath, "..", scriptPath));
            string status = exists ? "OK" : "MISSING";
            report += $"  {scriptPath}: {status}\n";
            if (!exists) issues++;
        }

        // Validate voice phrases per Mamie
        report += "\n[Voice Phrases (Couche 1)]\n";
        foreach (string guid in mamieGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var mamie = AssetDatabase.LoadAssetAtPath<MamieCuisine.Data.SO_MamieData>(path);
            if (mamie == null) continue;

            int totalPhrases = mamie.bonCoupPhrases.Count + mamie.comboPhrases.Count +
                mamie.feuBaissePhrases.Count + mamie.platProduitPhrases.Count +
                mamie.echecPhrases.Count + mamie.inactivitePhrases.Count;

            int triggers = 0;
            if (mamie.bonCoupPhrases.Count >= 2) triggers++;
            if (mamie.comboPhrases.Count >= 2) triggers++;
            if (mamie.feuBaissePhrases.Count >= 2) triggers++;
            if (mamie.platProduitPhrases.Count >= 2) triggers++;
            if (mamie.echecPhrases.Count >= 2) triggers++;
            if (mamie.inactivitePhrases.Count >= 2) triggers++;

            report += $"  {mamie.mamieName}: {triggers}/6 triggers with 2+ phrases ({totalPhrases} total)\n";
            if (triggers < 6) { issues++; }
        }

        // Validate hostess dialogues
        report += "\n[Hostess Dialogues (Couche 2)]\n";
        foreach (string guid in mamieGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var mamie = AssetDatabase.LoadAssetAtPath<MamieCuisine.Data.SO_MamieData>(path);
            if (mamie == null) continue;

            int screenCount = (mamie.preMarketDialogues.Count > 0 ? 1 : 0) +
                (mamie.preKitchenDialogues.Count > 0 ? 1 : 0) +
                (mamie.basketGoodDialogues.Count > 0 ? 1 : 0) +
                (mamie.basketAverageDialogues.Count > 0 ? 1 : 0) +
                (mamie.basketPoorDialogues.Count > 0 ? 1 : 0);

            report += $"  {mamie.mamieName}: {screenCount}/5 hostess screens configured\n";
            if (screenCount < 5) issues++;
        }

        // Validate gallery info
        report += "\n[Gallery Info (Couche 4)]\n";
        foreach (string guid in mamieGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var mamie = AssetDatabase.LoadAssetAtPath<MamieCuisine.Data.SO_MamieData>(path);
            if (mamie == null) continue;

            bool hasSpecialty = !string.IsNullOrEmpty(mamie.culinarySpecialty);
            bool hasBio = !string.IsNullOrEmpty(mamie.biography);

            report += $"  {mamie.mamieName}: specialty={hasSpecialty}, biography={hasBio}\n";
            if (!hasSpecialty || !hasBio) issues++;
        }

        // Check scene objects
        report += "\n[Scene Objects]\n";
        var voiceMgr = Object.FindFirstObjectByType<MamieCuisine.Gameplay.VoiceManager>();
        report += $"  VoiceManager: {(voiceMgr != null ? "FOUND" : "MISSING")}\n";
        if (voiceMgr == null) issues++;

        var subtitleUI = Object.FindFirstObjectByType<MamieCuisine.UI.SubtitleUI>();
        report += $"  SubtitleUI: {(subtitleUI != null ? "FOUND" : "MISSING")}\n";
        if (subtitleUI == null) issues++;

        var hostessUI = Object.FindFirstObjectByType<MamieCuisine.UI.MamieHostessUI>();
        report += $"  MamieHostessUI: {(hostessUI != null ? "FOUND" : "MISSING")}\n";
        if (hostessUI == null) issues++;

        var galleryUI = Object.FindFirstObjectByType<MamieCuisine.UI.MamieGalleryUI>();
        report += $"  MamieGalleryUI: {(galleryUI != null ? "FOUND" : "MISSING")}\n";
        if (galleryUI == null) issues++;

        // Check LevelFlowManager wiring
        var lfm = Object.FindFirstObjectByType<MamieCuisine.Gameplay.LevelFlowManager>();
        if (lfm != null)
        {
            var so = new SerializedObject(lfm);
            var voiceProp = so.FindProperty("_voiceManager");
            var hostessProp = so.FindProperty("_mamieHostessUIObject");

            report += $"  LevelFlowManager._voiceManager: {(voiceProp != null && voiceProp.objectReferenceValue != null ? "WIRED" : "NOT WIRED")}\n";
            report += $"  LevelFlowManager._mamieHostessUIObject: {(hostessProp != null && hostessProp.objectReferenceValue != null ? "WIRED" : "NOT WIRED")}\n";

            if (voiceProp == null || voiceProp.objectReferenceValue == null) issues++;
            if (hostessProp == null || hostessProp.objectReferenceValue == null) issues++;
        }
        else
        {
            report += "  LevelFlowManager: NOT FOUND IN SCENE\n";
            issues++;
        }

        report += $"\n=== {issues} issue(s) found ===";

        Debug.Log(report);
        EditorUtility.DisplayDialog("Sprint 12 Validation",
            $"{issues} issue(s) found.\n\nSee Console for full report.",
            "OK");
    }

    #endregion

    #region Scene Setup

    /// <summary>
    /// Creates all Sprint 12 GameObjects in the active scene and wires references.
    /// </summary>
    public static void SetupSceneObjects()
    {
        Undo.SetCurrentGroupName("Sprint 12 Scene Setup");

        // 1. Create VoiceManager
        var voiceManagerGO = CreateOrFind<MamieCuisine.Gameplay.VoiceManager>("VoiceManager");
        Debug.Log("[Sprint12] VoiceManager ready.");

        // 2. Create SubtitleUI
        var subtitleGO = CreateSubtitleUI();
        Debug.Log("[Sprint12] SubtitleUI ready.");

        // 3. Create MamieHostessUI
        var hostessGO = CreateMamieHostessUI();
        Debug.Log("[Sprint12] MamieHostessUI ready.");

        // 4. Create MamieGalleryUI
        var galleryGO = CreateMamieGalleryUI();
        Debug.Log("[Sprint12] MamieGalleryUI ready.");

        // 5. Wire LevelFlowManager references
        WireLevelFlowManager(voiceManagerGO, hostessGO);

        // 6. Wire SettingsScreenUI subtitle reference
        WireSettingsScreenUI(subtitleGO);

        // Mark scene dirty
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());

        Debug.Log("[Sprint12] Scene setup complete. Save the scene to persist changes.");
    }

    /// <summary>
    /// Creates a GameObject with component T if it doesn't already exist.
    /// </summary>
    private static GameObject CreateOrFind<T>(string name) where T : Component
    {
        var existing = Object.FindFirstObjectByType<T>();
        if (existing != null)
        {
            Debug.Log($"[Sprint12] {name} already exists, skipping creation.");
            return existing.gameObject;
        }

        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
        go.AddComponent<T>();
        return go;
    }

    /// <summary>
    /// Creates the SubtitleUI hierarchy:
    ///   Canvas_Subtitle
    ///     SubtitlePanel (Image background)
    ///       SubtitleText (Text)
    /// </summary>
    private static GameObject CreateSubtitleUI()
    {
        var existing = Object.FindFirstObjectByType<MamieCuisine.UI.SubtitleUI>();
        if (existing != null)
        {
            Debug.Log("[Sprint12] SubtitleUI already exists, skipping creation.");
            return existing.gameObject;
        }

        // Create Canvas
        var canvasGO = new GameObject("Canvas_Subtitle");
        Undo.RegisterCreatedObjectUndo(canvasGO, "Create Canvas_Subtitle");

        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        // SubtitlePanel
        var panelGO = new GameObject("SubtitlePanel");
        panelGO.transform.SetParent(canvasGO.transform, false);

        var panelRect = panelGO.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.05f, 0.02f);
        panelRect.anchorMax = new Vector2(0.95f, 0.12f);
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        var panelImage = panelGO.AddComponent<Image>();
        panelImage.color = new Color(0f, 0f, 0f, 0.7f);

        var canvasGroup = panelGO.AddComponent<CanvasGroup>();

        // SubtitleText
        var textGO = new GameObject("SubtitleText");
        textGO.transform.SetParent(panelGO.transform, false);

        var textRect = textGO.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(16, 8);
        textRect.offsetMax = new Vector2(-16, -8);

        var text = textGO.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 24;
        text.color = Color.white;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;

        // Add SubtitleUI component and wire fields
        var subtitleUI = canvasGO.AddComponent<MamieCuisine.UI.SubtitleUI>();
        var so = new SerializedObject(subtitleUI);
        SetProperty(so, "_subtitlePanel", panelGO);
        SetProperty(so, "_subtitleText", text);
        SetProperty(so, "_canvasGroup", canvasGroup);
        so.ApplyModifiedProperties();

        return canvasGO;
    }

    /// <summary>
    /// Creates the MamieHostessUI hierarchy:
    ///   Canvas_Hostess
    ///     HostessPanel (fullscreen)
    ///       BackgroundImage
    ///       MamiePortrait
    ///       DialoguePanel
    ///         DialogueText
    ///       TapPrompt
    ///         TapText
    /// </summary>
    private static GameObject CreateMamieHostessUI()
    {
        var existing = Object.FindFirstObjectByType<MamieCuisine.UI.MamieHostessUI>();
        if (existing != null)
        {
            Debug.Log("[Sprint12] MamieHostessUI already exists, skipping creation.");
            return existing.gameObject;
        }

        // Create Canvas
        var canvasGO = new GameObject("Canvas_Hostess");
        Undo.RegisterCreatedObjectUndo(canvasGO, "Create Canvas_Hostess");

        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        // HostessPanel (fullscreen)
        var panelGO = new GameObject("HostessPanel");
        panelGO.transform.SetParent(canvasGO.transform, false);

        var panelRect = panelGO.AddComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        var panelImage = panelGO.AddComponent<Image>();
        panelImage.color = new Color(0.1f, 0.08f, 0.05f, 0.95f);

        var panelCanvasGroup = panelGO.AddComponent<CanvasGroup>();

        // Background pattern
        var bgGO = new GameObject("BackgroundImage");
        bgGO.transform.SetParent(panelGO.transform, false);
        var bgRect = bgGO.AddComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        var bgImage = bgGO.AddComponent<Image>();
        bgImage.color = new Color(1f, 1f, 1f, 0.05f);

        // Mamie Portrait (upper half)
        var portraitGO = new GameObject("MamiePortrait");
        portraitGO.transform.SetParent(panelGO.transform, false);
        var portraitRect = portraitGO.AddComponent<RectTransform>();
        portraitRect.anchorMin = new Vector2(0.15f, 0.45f);
        portraitRect.anchorMax = new Vector2(0.85f, 0.90f);
        portraitRect.offsetMin = Vector2.zero;
        portraitRect.offsetMax = Vector2.zero;
        var portraitImage = portraitGO.AddComponent<Image>();
        portraitImage.color = Color.white;
        portraitImage.preserveAspect = true;

        // Mamie Name Text (above dialogue)
        var nameTextGO = new GameObject("MamieNameText");
        nameTextGO.transform.SetParent(panelGO.transform, false);
        var nameTextRect = nameTextGO.AddComponent<RectTransform>();
        nameTextRect.anchorMin = new Vector2(0.1f, 0.40f);
        nameTextRect.anchorMax = new Vector2(0.9f, 0.46f);
        nameTextRect.offsetMin = Vector2.zero;
        nameTextRect.offsetMax = Vector2.zero;
        var mamieNameText = nameTextGO.AddComponent<Text>();
        mamieNameText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        mamieNameText.fontSize = 32;
        mamieNameText.fontStyle = FontStyle.Bold;
        mamieNameText.color = new Color(1f, 0.85f, 0.4f);
        mamieNameText.alignment = TextAnchor.MiddleCenter;

        // Dialogue Panel (lower third)
        var dialoguePanelGO = new GameObject("DialoguePanel");
        dialoguePanelGO.transform.SetParent(panelGO.transform, false);
        var dialogueRect = dialoguePanelGO.AddComponent<RectTransform>();
        dialogueRect.anchorMin = new Vector2(0.05f, 0.08f);
        dialogueRect.anchorMax = new Vector2(0.95f, 0.40f);
        dialogueRect.offsetMin = Vector2.zero;
        dialogueRect.offsetMax = Vector2.zero;
        var dialogueBg = dialoguePanelGO.AddComponent<Image>();
        dialogueBg.color = new Color(0.95f, 0.9f, 0.8f, 0.95f);

        // Context Text (small, inside dialogue panel top)
        var contextTextGO = new GameObject("ContextText");
        contextTextGO.transform.SetParent(dialoguePanelGO.transform, false);
        var contextTextRect = contextTextGO.AddComponent<RectTransform>();
        contextTextRect.anchorMin = new Vector2(0, 0.85f);
        contextTextRect.anchorMax = new Vector2(1, 1f);
        contextTextRect.offsetMin = new Vector2(24, 0);
        contextTextRect.offsetMax = new Vector2(-24, -4);
        var contextText = contextTextGO.AddComponent<Text>();
        contextText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        contextText.fontSize = 18;
        contextText.color = new Color(0.5f, 0.4f, 0.3f);
        contextText.alignment = TextAnchor.MiddleRight;
        contextText.fontStyle = FontStyle.Italic;

        // Dialogue Text
        var dialogueTextGO = new GameObject("DialogueText");
        dialogueTextGO.transform.SetParent(dialoguePanelGO.transform, false);
        var dialogueTextRect = dialogueTextGO.AddComponent<RectTransform>();
        dialogueTextRect.anchorMin = Vector2.zero;
        dialogueTextRect.anchorMax = Vector2.one;
        dialogueTextRect.offsetMin = new Vector2(24, 16);
        dialogueTextRect.offsetMax = new Vector2(-24, -16);
        var dialogueText = dialogueTextGO.AddComponent<Text>();
        dialogueText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        dialogueText.fontSize = 28;
        dialogueText.color = new Color(0.2f, 0.15f, 0.1f);
        dialogueText.alignment = TextAnchor.UpperLeft;
        dialogueText.horizontalOverflow = HorizontalWrapMode.Wrap;
        dialogueText.verticalOverflow = VerticalWrapMode.Truncate;

        // Tap Prompt
        var tapGO = new GameObject("TapPrompt");
        tapGO.transform.SetParent(panelGO.transform, false);
        var tapRect = tapGO.AddComponent<RectTransform>();
        tapRect.anchorMin = new Vector2(0.3f, 0.02f);
        tapRect.anchorMax = new Vector2(0.7f, 0.07f);
        tapRect.offsetMin = Vector2.zero;
        tapRect.offsetMax = Vector2.zero;
        var tapText = tapGO.AddComponent<Text>();
        tapText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tapText.fontSize = 20;
        tapText.color = new Color(1f, 1f, 1f, 0.6f);
        tapText.alignment = TextAnchor.MiddleCenter;
        tapText.text = "Touche pour continuer...";

        // Tap button (covers whole panel)
        var tapButtonGO = new GameObject("TapButton");
        tapButtonGO.transform.SetParent(panelGO.transform, false);
        var tapBtnRect = tapButtonGO.AddComponent<RectTransform>();
        tapBtnRect.anchorMin = Vector2.zero;
        tapBtnRect.anchorMax = Vector2.one;
        tapBtnRect.offsetMin = Vector2.zero;
        tapBtnRect.offsetMax = Vector2.zero;
        var tapBtnImage = tapButtonGO.AddComponent<Image>();
        tapBtnImage.color = new Color(0, 0, 0, 0); // transparent
        var tapButton = tapButtonGO.AddComponent<Button>();
        tapButton.transition = Selectable.Transition.None;

        // Add MamieHostessUI component and wire fields
        var hostessUI = canvasGO.AddComponent<MamieCuisine.UI.MamieHostessUI>();
        var so = new SerializedObject(hostessUI);
        SetProperty(so, "_hostessPanel", panelGO);
        SetProperty(so, "_canvasGroup", panelCanvasGroup);
        SetProperty(so, "_mamiePortrait", portraitImage);
        SetProperty(so, "_mamieNameText", mamieNameText);
        SetProperty(so, "_dialogueText", dialogueText);
        SetProperty(so, "_contextText", contextText);
        SetProperty(so, "_tapToContinueIndicator", tapGO);
        SetProperty(so, "_screenButton", tapButton);
        so.ApplyModifiedProperties();

        return canvasGO;
    }

    /// <summary>
    /// Creates the MamieGalleryUI hierarchy:
    ///   Canvas_Gallery
    ///     GalleryPanel
    ///       TitleText
    ///       ScrollView
    ///         Viewport
    ///           Content
    ///       BackButton
    /// </summary>
    private static GameObject CreateMamieGalleryUI()
    {
        var existing = Object.FindFirstObjectByType<MamieCuisine.UI.MamieGalleryUI>();
        if (existing != null)
        {
            Debug.Log("[Sprint12] MamieGalleryUI already exists, skipping creation.");
            return existing.gameObject;
        }

        // Create Canvas
        var canvasGO = new GameObject("Canvas_Gallery");
        Undo.RegisterCreatedObjectUndo(canvasGO, "Create Canvas_Gallery");

        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        // GalleryPanel (fullscreen)
        var panelGO = new GameObject("GalleryPanel");
        panelGO.transform.SetParent(canvasGO.transform, false);
        var panelRect = panelGO.AddComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        var panelImage = panelGO.AddComponent<Image>();
        panelImage.color = new Color(0.95f, 0.9f, 0.8f, 1f);

        // Title
        var titleGO = new GameObject("TitleText");
        titleGO.transform.SetParent(panelGO.transform, false);
        var titleRect = titleGO.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.1f, 0.92f);
        titleRect.anchorMax = new Vector2(0.9f, 0.98f);
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;
        var titleText = titleGO.AddComponent<Text>();
        titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        titleText.fontSize = 36;
        titleText.color = new Color(0.3f, 0.2f, 0.1f);
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.text = "Galerie des Mamies";

        // ScrollView
        var scrollGO = new GameObject("ScrollView");
        scrollGO.transform.SetParent(panelGO.transform, false);
        var scrollRect = scrollGO.AddComponent<RectTransform>();
        scrollRect.anchorMin = new Vector2(0.02f, 0.08f);
        scrollRect.anchorMax = new Vector2(0.98f, 0.90f);
        scrollRect.offsetMin = Vector2.zero;
        scrollRect.offsetMax = Vector2.zero;
        var scrollView = scrollGO.AddComponent<ScrollRect>();
        scrollView.horizontal = false;
        scrollView.vertical = true;

        // Viewport
        var viewportGO = new GameObject("Viewport");
        viewportGO.transform.SetParent(scrollGO.transform, false);
        var viewportRect = viewportGO.AddComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = Vector2.zero;
        viewportRect.offsetMax = Vector2.zero;
        var viewportImage = viewportGO.AddComponent<Image>();
        viewportImage.color = Color.white;
        var mask = viewportGO.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        scrollView.viewport = viewportRect;

        // Content
        var contentGO = new GameObject("Content");
        contentGO.transform.SetParent(viewportGO.transform, false);
        var contentRect = contentGO.AddComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0, 1);
        contentRect.anchorMax = new Vector2(1, 1);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.sizeDelta = new Vector2(0, 1200);

        var vlg = contentGO.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 16;
        vlg.padding = new RectOffset(8, 8, 8, 8);
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;

        var csf = contentGO.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scrollView.content = contentRect;

        // Back Button
        var backGO = new GameObject("BackButton");
        backGO.transform.SetParent(panelGO.transform, false);
        var backRect = backGO.AddComponent<RectTransform>();
        backRect.anchorMin = new Vector2(0.05f, 0.01f);
        backRect.anchorMax = new Vector2(0.30f, 0.06f);
        backRect.offsetMin = Vector2.zero;
        backRect.offsetMax = Vector2.zero;
        var backImage = backGO.AddComponent<Image>();
        backImage.color = new Color(0.6f, 0.3f, 0.1f);
        var backButton = backGO.AddComponent<Button>();

        var backTextGO = new GameObject("Text");
        backTextGO.transform.SetParent(backGO.transform, false);
        var backTextRect = backTextGO.AddComponent<RectTransform>();
        backTextRect.anchorMin = Vector2.zero;
        backTextRect.anchorMax = Vector2.one;
        backTextRect.offsetMin = Vector2.zero;
        backTextRect.offsetMax = Vector2.zero;
        var backText = backTextGO.AddComponent<Text>();
        backText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        backText.fontSize = 24;
        backText.color = Color.white;
        backText.alignment = TextAnchor.MiddleCenter;
        backText.text = "Retour";

        // Create gallery entry prefab
        var entryPrefab = CreateMamieGalleryEntryPrefab();

        // Load all Mamie data assets
        var allMamies = LoadAllMamieData();

        // Add MamieGalleryUI component and wire fields
        var galleryUI = canvasGO.AddComponent<MamieCuisine.UI.MamieGalleryUI>();
        var so = new SerializedObject(galleryUI);
        SetProperty(so, "_galleryPanel", panelGO);
        SetProperty(so, "_scrollRect", scrollView);
        SetProperty(so, "_contentParent", contentGO.transform);
        SetProperty(so, "_backButton", backButton);
        SetProperty(so, "_titleText", titleText);

        // Set entry prefab
        var entryProp = so.FindProperty("_entryPrefab");
        if (entryProp != null && entryPrefab != null)
        {
            entryProp.objectReferenceValue = entryPrefab;
        }

        // Set allMamies array
        var mamiesProp = so.FindProperty("_allMamies");
        if (mamiesProp != null && allMamies != null)
        {
            mamiesProp.arraySize = allMamies.Length;
            for (int i = 0; i < allMamies.Length; i++)
            {
                mamiesProp.GetArrayElementAtIndex(i).objectReferenceValue = allMamies[i];
            }
        }

        so.ApplyModifiedProperties();

        return canvasGO;
    }

    /// <summary>
    /// Creates a MamieGalleryEntryUI prefab with proper UI hierarchy.
    /// Saved to Assets/_Project/Prefabs/UI/MamieGalleryEntry.prefab
    /// </summary>
    private static MamieCuisine.UI.MamieGalleryEntryUI CreateMamieGalleryEntryPrefab()
    {
        // Check if prefab already exists
        string prefabDir = "Assets/_Project/Prefabs/UI";
        string prefabPath = prefabDir + "/MamieGalleryEntry.prefab";

        var existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (existingPrefab != null)
        {
            var entryComp = existingPrefab.GetComponent<MamieCuisine.UI.MamieGalleryEntryUI>();
            if (entryComp != null)
            {
                Debug.Log("[Sprint12] MamieGalleryEntry prefab already exists.");
                return entryComp;
            }
        }

        // Ensure directory exists
        if (!AssetDatabase.IsValidFolder("Assets/_Project/Prefabs"))
            AssetDatabase.CreateFolder("Assets/_Project", "Prefabs");
        if (!AssetDatabase.IsValidFolder(prefabDir))
            AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "UI");

        // Create entry root
        var entryGO = new GameObject("MamieGalleryEntry");

        var entryRect = entryGO.AddComponent<RectTransform>();
        entryRect.sizeDelta = new Vector2(0, 200);

        var layoutElement = entryGO.AddComponent<LayoutElement>();
        layoutElement.preferredHeight = 200;

        var entryImage = entryGO.AddComponent<Image>();
        entryImage.color = new Color(1f, 0.98f, 0.93f, 1f);

        var entryButton = entryGO.AddComponent<Button>();
        entryButton.transition = Selectable.Transition.ColorTint;

        // Unlocked Panel
        var unlockedGO = new GameObject("UnlockedPanel");
        unlockedGO.transform.SetParent(entryGO.transform, false);
        var unlockedRect = unlockedGO.AddComponent<RectTransform>();
        unlockedRect.anchorMin = Vector2.zero;
        unlockedRect.anchorMax = Vector2.one;
        unlockedRect.offsetMin = new Vector2(8, 8);
        unlockedRect.offsetMax = new Vector2(-8, -8);

        // Portrait
        var portraitGO = new GameObject("Portrait");
        portraitGO.transform.SetParent(unlockedGO.transform, false);
        var portraitRect = portraitGO.AddComponent<RectTransform>();
        portraitRect.anchorMin = new Vector2(0, 0);
        portraitRect.anchorMax = new Vector2(0.3f, 1);
        portraitRect.offsetMin = Vector2.zero;
        portraitRect.offsetMax = Vector2.zero;
        var portraitImg = portraitGO.AddComponent<Image>();
        portraitImg.preserveAspect = true;

        // Name
        var nameGO = CreateTextChild(unlockedGO, "NameText",
            new Vector2(0.32f, 0.75f), new Vector2(0.98f, 0.95f), 28, TextAnchor.MiddleLeft);
        var nameText = nameGO.GetComponent<Text>();
        nameText.fontStyle = FontStyle.Bold;
        nameText.color = new Color(0.3f, 0.2f, 0.1f);

        // City
        var cityGO = CreateTextChild(unlockedGO, "CityText",
            new Vector2(0.32f, 0.55f), new Vector2(0.98f, 0.75f), 20, TextAnchor.MiddleLeft);

        // Personality
        var personalityGO = CreateTextChild(unlockedGO, "PersonalityText",
            new Vector2(0.32f, 0.35f), new Vector2(0.98f, 0.55f), 18, TextAnchor.MiddleLeft);

        // Specialty
        var specialtyGO = CreateTextChild(unlockedGO, "SpecialtyText",
            new Vector2(0.32f, 0.15f), new Vector2(0.98f, 0.35f), 18, TextAnchor.MiddleLeft);

        // Stats
        var statsGO = CreateTextChild(unlockedGO, "StatsText",
            new Vector2(0.32f, 0f), new Vector2(0.98f, 0.15f), 16, TextAnchor.MiddleLeft);

        // Locked Panel
        var lockedGO = new GameObject("LockedPanel");
        lockedGO.transform.SetParent(entryGO.transform, false);
        var lockedRect = lockedGO.AddComponent<RectTransform>();
        lockedRect.anchorMin = Vector2.zero;
        lockedRect.anchorMax = Vector2.one;
        lockedRect.offsetMin = Vector2.zero;
        lockedRect.offsetMax = Vector2.zero;

        // Silhouette
        var silhouetteGO = new GameObject("Silhouette");
        silhouetteGO.transform.SetParent(lockedGO.transform, false);
        var silRect = silhouetteGO.AddComponent<RectTransform>();
        silRect.anchorMin = new Vector2(0.2f, 0.1f);
        silRect.anchorMax = new Vector2(0.8f, 0.9f);
        silRect.offsetMin = Vector2.zero;
        silRect.offsetMax = Vector2.zero;
        var silImage = silhouetteGO.AddComponent<Image>();
        silImage.color = new Color(0.15f, 0.1f, 0.05f, 0.8f);

        // Locked text
        var lockedTextGO = CreateTextChild(lockedGO, "LockedText",
            new Vector2(0.3f, 0.3f), new Vector2(0.7f, 0.7f), 48, TextAnchor.MiddleCenter);
        var lockedText = lockedTextGO.GetComponent<Text>();
        lockedText.text = "?";
        lockedText.color = new Color(0.5f, 0.4f, 0.3f);

        // Detail Panel (expandable)
        var detailGO = new GameObject("DetailPanel");
        detailGO.transform.SetParent(entryGO.transform, false);
        var detailRect = detailGO.AddComponent<RectTransform>();
        detailRect.anchorMin = new Vector2(0, -0.5f);
        detailRect.anchorMax = new Vector2(1, 0);
        detailRect.offsetMin = Vector2.zero;
        detailRect.offsetMax = Vector2.zero;

        var biographyGO = CreateTextChild(detailGO, "BiographyText",
            Vector2.zero, Vector2.one, 18, TextAnchor.UpperLeft);

        // Reveal CanvasGroup
        var revealCG = entryGO.AddComponent<CanvasGroup>();

        // Add component and wire
        var entryUI = entryGO.AddComponent<MamieCuisine.UI.MamieGalleryEntryUI>();
        var so = new SerializedObject(entryUI);
        SetProperty(so, "_unlockedPanel", unlockedGO);
        SetProperty(so, "_portraitImage", portraitImg);
        SetProperty(so, "_nameText", nameText);
        SetProperty(so, "_cityText", cityGO.GetComponent<Text>());
        SetProperty(so, "_personalityText", personalityGO.GetComponent<Text>());
        SetProperty(so, "_specialtyText", specialtyGO.GetComponent<Text>());
        SetProperty(so, "_statsText", statsGO.GetComponent<Text>());
        SetProperty(so, "_lockedPanel", lockedGO);
        SetProperty(so, "_silhouetteImage", silImage);
        SetProperty(so, "_lockedText", lockedText);
        SetProperty(so, "_detailPanel", detailGO);
        SetProperty(so, "_entryButton", entryButton);
        SetProperty(so, "_revealCanvasGroup", revealCG);
        SetProperty(so, "_biographyText", biographyGO.GetComponent<Text>());
        so.ApplyModifiedProperties();

        // Save as prefab
        var prefab = PrefabUtility.SaveAsPrefabAsset(entryGO, prefabPath);
        Object.DestroyImmediate(entryGO);

        Debug.Log($"[Sprint12] Created gallery entry prefab: {prefabPath}");
        return prefab.GetComponent<MamieCuisine.UI.MamieGalleryEntryUI>();
    }

    /// <summary>
    /// Wires VoiceManager and MamieHostessUI references into LevelFlowManager.
    /// </summary>
    private static void WireLevelFlowManager(GameObject voiceManagerGO, GameObject hostessGO)
    {
        var lfm = Object.FindFirstObjectByType<MamieCuisine.Gameplay.LevelFlowManager>();
        if (lfm == null)
        {
            Debug.LogWarning("[Sprint12] LevelFlowManager not found in scene. Skipping wiring.");
            return;
        }

        var so = new SerializedObject(lfm);

        // Wire VoiceManager
        var voiceProp = so.FindProperty("_voiceManager");
        if (voiceProp != null && voiceManagerGO != null)
        {
            var vm = voiceManagerGO.GetComponent<MamieCuisine.Gameplay.VoiceManager>();
            if (vm != null)
            {
                voiceProp.objectReferenceValue = vm;
                Debug.Log("[Sprint12] Wired LevelFlowManager._voiceManager");
            }
        }

        // Wire MamieHostessUI GameObject
        var hostessProp = so.FindProperty("_mamieHostessUIObject");
        if (hostessProp != null && hostessGO != null)
        {
            hostessProp.objectReferenceValue = hostessGO;
            Debug.Log("[Sprint12] Wired LevelFlowManager._mamieHostessUIObject");
        }

        so.ApplyModifiedProperties();
    }

    /// <summary>
    /// Wires SubtitleUI reference into SettingsScreenUI.
    /// </summary>
    private static void WireSettingsScreenUI(GameObject subtitleGO)
    {
        var settingsUI = Object.FindFirstObjectByType<MamieCuisine.UI.SettingsScreenUI>();
        if (settingsUI == null)
        {
            Debug.LogWarning("[Sprint12] SettingsScreenUI not found in scene. Skipping subtitle wiring.");
            return;
        }

        var subtitleUI = subtitleGO != null
            ? subtitleGO.GetComponent<MamieCuisine.UI.SubtitleUI>()
            : null;

        if (subtitleUI == null)
        {
            Debug.LogWarning("[Sprint12] SubtitleUI component not found. Skipping wiring.");
            return;
        }

        var so = new SerializedObject(settingsUI);
        var prop = so.FindProperty("_subtitleUI");
        if (prop != null)
        {
            prop.objectReferenceValue = subtitleUI;
            so.ApplyModifiedProperties();
            Debug.Log("[Sprint12] Wired SettingsScreenUI._subtitleUI");
        }
    }

    #endregion

    #region Utility

    /// <summary>
    /// Sets a SerializedProperty to an Object reference by property name.
    /// </summary>
    private static void SetProperty(SerializedObject so, string name, Object value)
    {
        var prop = so.FindProperty(name);
        if (prop != null)
        {
            prop.objectReferenceValue = value;
        }
        else
        {
            Debug.LogWarning($"[Sprint12] Property '{name}' not found on {so.targetObject.GetType().Name}");
        }
    }

    /// <summary>
    /// Creates a child Text element with standard anchoring.
    /// </summary>
    private static GameObject CreateTextChild(GameObject parent, string name,
        Vector2 anchorMin, Vector2 anchorMax, int fontSize, TextAnchor alignment)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);

        var rect = go.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var text = go.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.color = new Color(0.3f, 0.2f, 0.1f);
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;

        return go;
    }

    /// <summary>
    /// Loads all SO_MamieData assets from the Mamies folder.
    /// </summary>
    private static MamieCuisine.Data.SO_MamieData[] LoadAllMamieData()
    {
        string mamiesPath = "Assets/_Project/ScriptableObjects/Mamies";
        string[] guids = AssetDatabase.FindAssets("t:SO_MamieData", new[] { mamiesPath });

        var result = new List<MamieCuisine.Data.SO_MamieData>();
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var mamie = AssetDatabase.LoadAssetAtPath<MamieCuisine.Data.SO_MamieData>(path);
            if (mamie != null)
            {
                result.Add(mamie);
            }
        }

        return result.ToArray();
    }

    #endregion

    #region Populate Methods

    private static void PopulateMamieVoicePhrases()
    {
        string mamiesPath = "Assets/_Project/ScriptableObjects/Mamies";
        string[] guids = AssetDatabase.FindAssets("t:SO_MamieData", new[] { mamiesPath });

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var mamie = AssetDatabase.LoadAssetAtPath<MamieCuisine.Data.SO_MamieData>(path);
            if (mamie == null) continue;

            if (mamie.bonCoupPhrases.Count == 0)
            {
                mamie.bonCoupPhrases.AddRange(GetDefaultBonCoup(mamie.mamieName));
                mamie.comboPhrases.AddRange(GetDefaultCombo(mamie.mamieName));
                mamie.feuBaissePhrases.AddRange(GetDefaultFeuBaisse(mamie.mamieName));
                mamie.platProduitPhrases.AddRange(GetDefaultPlatProduit(mamie.mamieName));
                mamie.echecPhrases.AddRange(GetDefaultEchec(mamie.mamieName));
                mamie.inactivitePhrases.AddRange(GetDefaultInactivite(mamie.mamieName));

                EditorUtility.SetDirty(mamie);
                Debug.Log($"[Sprint12] Voice phrases populated for {mamie.mamieName}");
            }
        }

        AssetDatabase.SaveAssets();
    }

    private static void PopulateMamieHostessDialogues()
    {
        string mamiesPath = "Assets/_Project/ScriptableObjects/Mamies";
        string[] guids = AssetDatabase.FindAssets("t:SO_MamieData", new[] { mamiesPath });

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var mamie = AssetDatabase.LoadAssetAtPath<MamieCuisine.Data.SO_MamieData>(path);
            if (mamie == null) continue;

            if (mamie.preMarketDialogues.Count == 0)
            {
                mamie.preMarketDialogues.AddRange(new[] {
                    "Allez, va me chercher de bons ingredients au marche !",
                    "Depechons-nous, les meilleurs produits partent vite !"
                });

                mamie.preKitchenDialogues.AddRange(new[] {
                    "Voyons voir ce que tu as ramene...",
                    "Bon, on va cuisiner avec ca !"
                });

                mamie.basketGoodDialogues.AddRange(new[] {
                    "Excellent ! Tu as trouve de tres bons ingredients !",
                    "Bravo, le panier est bien garni !"
                });

                mamie.basketAverageDialogues.AddRange(new[] {
                    "C'est correct, on peut travailler avec ca.",
                    "Ca ira, mais la prochaine fois fais mieux !"
                });

                mamie.basketPoorDialogues.AddRange(new[] {
                    "T'as pas beaucoup d'ingredients mais on va se debrouiller...",
                    "Hmm, c'est un peu juste, mais une bonne Mamie fait avec ce qu'elle a !"
                });

                EditorUtility.SetDirty(mamie);
                Debug.Log($"[Sprint12] Hostess dialogues populated for {mamie.mamieName}");
            }
        }

        AssetDatabase.SaveAssets();
    }

    private static void PopulateMamieGalleryInfo()
    {
        string mamiesPath = "Assets/_Project/ScriptableObjects/Mamies";
        string[] guids = AssetDatabase.FindAssets("t:SO_MamieData", new[] { mamiesPath });

        var specialties = new Dictionary<string, string>
        {
            { "Adjoua", "Alloco, Sauce Graine" },
            { "Affoue", "Attieke Poisson, Garba" },
            { "Lou", "Kedjenou, Foutou" },
            { "Awa", "Placali Sauce Graine, Sauce Aubergine" },
            { "Therese", "Garba geant, Poisson braise" },
            { "Kadi", "Riz sauce, Soupe de poisson" }
        };

        var bios = new Dictionary<string, string>
        {
            { "Adjoua", "Mamie Adjoua d'Abidjan est connue pour son alloco croustillant. Stricte mais juste, elle ne tolere pas le gaspillage." },
            { "Affoue", "Mamie Affoue de Bouake est la reine de l'attieke. Douce et patiente, elle encourage toujours ses eleves." },
            { "Lou", "Mamie Lou de Man est une experte du kedjenou. Energique et drole, elle cuisine en dansant." },
            { "Awa", "Mamie Awa de Yamoussoukro est celebre pour son placali. Sage et reflechie, chaque geste est precis." },
            { "Therese", "Mamie Therese de San Pedro est la championne du garba geant. Genereuse et chaleureuse, elle cuisine pour tout le quartier." },
            { "Kadi", "Mamie Kadi de Korhogo est maitresse du riz sauce. Exigeante et fiere, elle accepte seulement la perfection." }
        };

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var mamie = AssetDatabase.LoadAssetAtPath<MamieCuisine.Data.SO_MamieData>(path);
            if (mamie == null) continue;

            if (string.IsNullOrEmpty(mamie.culinarySpecialty))
            {
                if (specialties.TryGetValue(mamie.mamieName, out string specialty))
                    mamie.culinarySpecialty = specialty;
            }

            if (string.IsNullOrEmpty(mamie.biography))
            {
                if (bios.TryGetValue(mamie.mamieName, out string bio))
                    mamie.biography = bio;
            }

            EditorUtility.SetDirty(mamie);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[Sprint12] Gallery info populated for all Mamies.");
    }

    #endregion

    #region Default Voice Phrases

    private static string[] GetDefaultBonCoup(string mamie)
    {
        return new[] { "Ca c'est bien !", "Ah, tu commences a comprendre !", "Voila comment on fait !" };
    }

    private static string[] GetDefaultCombo(string mamie)
    {
        return new[] { "Djakouadjo ! Tu geres oh !", "Eh eh, tu es fort(e) !", "Continue comme ca !" };
    }

    private static string[] GetDefaultFeuBaisse(string mamie)
    {
        return new[] { "Attention ! Le feu va mourir !", "Souffle dessus !", "Le feu baisse, depechons !" };
    }

    private static string[] GetDefaultPlatProduit(string mamie)
    {
        return new[] { "Hmm, ca sent bon !", "C'est comme ca meme !", "Un plat de plus, bravo !" };
    }

    private static string[] GetDefaultEchec(string mamie)
    {
        return new[] { "C'est pas grave, recommence !", "Meme moi je rate parfois...", "On apprend de ses erreurs !" };
    }

    private static string[] GetDefaultInactivite(string mamie)
    {
        return new[] { "Tu dors la ?", "Bouge un peu !", "Le plat ne va pas se faire tout seul !" };
    }

    #endregion

    #region Assign Mamies to Levels

    /// <summary>
    /// Assigns each SO_MamieData to the corresponding SO_LevelConfig asset.
    /// Also sets skipMamieChallenge = false so hostess screens appear.
    /// </summary>
    private static void AssignMamiesToLevels()
    {
        // Mapping: level filename keyword → mamie name
        var levelToMamie = new Dictionary<string, string>
        {
            { "Alloco", "Adjoua" },
            { "Attieke", "Affoue" },
            { "Garba", "Therese" },
            { "Placali", "Awa" },
            { "Kedjenou", "Lou" },
            { "Foutou", "Kadi" }
        };

        // Load all mamies
        string mamiesPath = "Assets/_Project/ScriptableObjects/Mamies";
        string[] mamieGuids = AssetDatabase.FindAssets("t:SO_MamieData", new[] { mamiesPath });
        var mamiesByName = new Dictionary<string, MamieCuisine.Data.SO_MamieData>();
        foreach (string guid in mamieGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var mamie = AssetDatabase.LoadAssetAtPath<MamieCuisine.Data.SO_MamieData>(path);
            if (mamie != null && !string.IsNullOrEmpty(mamie.mamieName))
            {
                mamiesByName[mamie.mamieName] = mamie;
            }
        }

        // Load all level configs
        string levelsPath = "Assets/_Project/ScriptableObjects/Levels";
        string[] levelGuids = AssetDatabase.FindAssets("t:SO_LevelConfig", new[] { levelsPath });
        int assigned = 0;

        foreach (string guid in levelGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var levelConfig = AssetDatabase.LoadAssetAtPath<MamieCuisine.Data.SO_LevelConfig>(path);
            if (levelConfig == null) continue;

            // Find which mamie matches this level
            string fileName = System.IO.Path.GetFileNameWithoutExtension(path);
            foreach (var kvp in levelToMamie)
            {
                if (fileName.Contains(kvp.Key) && mamiesByName.TryGetValue(kvp.Value, out var mamie))
                {
                    var so = new SerializedObject(levelConfig);
                    var mamieProp = so.FindProperty("mamie");
                    var skipProp = so.FindProperty("skipMamieChallenge");

                    if (mamieProp != null)
                    {
                        mamieProp.objectReferenceValue = mamie;
                    }

                    if (skipProp != null)
                    {
                        skipProp.boolValue = false;
                    }

                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(levelConfig);
                    assigned++;
                    Debug.Log($"[Sprint12] Assigned {mamie.mamieName} to {fileName}, skipMamieChallenge=false");
                    break;
                }
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[Sprint12] Assigned Mamies to {assigned} level configs.");
    }

    #endregion
}

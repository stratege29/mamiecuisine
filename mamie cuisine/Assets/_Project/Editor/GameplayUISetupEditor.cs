using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor tool that creates and wires the Sprint 20-21 gameplay UI components:
    ///   - StarProgressUI (3 star images showing real-time star progress)
    ///   - FireGridOverlay (border overlay reflecting fire zone)
    ///   - RecipeHintOverlay (wired onto KitchenGameManager)
    ///
    /// All visual assets use placeholder sprites (colored squares/stars).
    /// Artists can later replace them via the "Update Sprites" menu without breaking wiring.
    ///
    /// Menu: Mamie Cuisine / Gameplay UI / ...
    /// </summary>
    public static class GameplayUISetupEditor
    {
        // ── Placeholder colors (match project palette) ──────────────────
        private static readonly Color COL_STAR_GOLD     = new(1.00f, 0.85f, 0.00f, 1.00f);
        private static readonly Color COL_STAR_GRAY     = new(0.40f, 0.40f, 0.40f, 0.50f);
        private static readonly Color COL_OVERLAY_FRAME = new(1.00f, 0.50f, 0.10f, 0.00f); // starts invisible
        private static readonly Color COL_TRANSPARENT   = new(0f, 0f, 0f, 0f);
        private static readonly Color COL_BUBBLE_BG    = new(0.95f, 0.92f, 0.85f, 0.95f);
        private static readonly Color COL_BUBBLE_TEXT  = new(0.20f, 0.12f, 0.05f, 1.00f);

        // ── Sprite asset paths ──────────────────────────────────────────
        private const string SPRITES_FOLDER = "Assets/_Project/Art/UI/GameplayOverlay";
        private const string STAR_SPRITE_PATH = SPRITES_FOLDER + "/star_placeholder.png";
        private const string BORDER_SPRITE_PATH = SPRITES_FOLDER + "/border_frame_placeholder.png";

        // ── TMP type (reflection to avoid assembly dep) ─────────────────
        private static Type _tmpType;
        private static Type TmpType => _tmpType ??= FindType("TextMeshProUGUI");

        // ================================================================
        //  MENU ENTRIES
        // ================================================================

        private static bool PlayModeGuard()
        {
            if (!Application.isPlaying) return false;
            EditorUtility.DisplayDialog("Erreur", "Quittez le Play Mode avant de lancer cette commande.", "OK");
            return true;
        }

        [MenuItem("Mamie Cuisine/Gameplay UI/Setup All Gameplay Overlays")]
        public static void SetupAll()
        {
            if (PlayModeGuard()) return;

            EnsureSpriteFolder();
            CreatePlaceholderSprites();

            int created = 0;
            created += SetupStarProgressUI();
            created += SetupFireGridOverlay();
            created += SetupRecipeHintOverlay();
            created += SetupMamieBubbleUI();
            created += SetupPauseMenuUI();

            WireKitchenHudReferences();

            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            EditorUtility.DisplayDialog("Gameplay UI Setup Complete",
                $"{created} composant(s) cree(s) ou mis a jour.\n\n" +
                "Composants wires:\n" +
                "  - StarProgressUI (3 etoiles dans KitchenHud)\n" +
                "  - FireGridOverlay (bordure feu dans KitchenHud)\n" +
                "  - RecipeHintOverlay (sur KitchenGameManager)\n" +
                "  - MamieBubbleUI (bulle de dialogue Mamie)\n" +
                "  - PauseMenuUI (menu pause avec sliders et boutons)\n\n" +
                "Les sprites sont des placeholders.\n" +
                "Utilisez 'Update Sprites' pour remplacer par les assets finaux.\n\n" +
                "Sauvegardez la scene (Ctrl+S).",
                "OK");
        }

        [MenuItem("Mamie Cuisine/Gameplay UI/Update Sprites (Keep Wiring)")]
        public static void UpdateSprites()
        {
            if (PlayModeGuard()) return;

            int updated = 0;

            // Update star sprites
            var starSprite = AssetDatabase.LoadAssetAtPath<Sprite>(STAR_SPRITE_PATH);
            if (starSprite != null)
            {
                var kitchenHud = FindInScene("KitchenHud_Canvas");
                if (kitchenHud != null)
                {
                    foreach (string starName in new[] { "Star1", "Star2", "Star3" })
                    {
                        var starT = FindChildRecursive(kitchenHud.transform, starName);
                        if (starT != null)
                        {
                            var img = starT.GetComponent<Image>();
                            if (img != null)
                            {
                                img.sprite = starSprite;
                                img.type = Image.Type.Simple;
                                img.preserveAspect = true;
                                EditorUtility.SetDirty(img);
                                updated++;
                            }
                        }
                    }
                }
            }

            // Update border sprite
            var borderSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BORDER_SPRITE_PATH);
            if (borderSprite != null)
            {
                var kitchenHud = FindInScene("KitchenHud_Canvas");
                if (kitchenHud != null)
                {
                    var overlayT = FindChildRecursive(kitchenHud.transform, "FireGridOverlay");
                    if (overlayT != null)
                    {
                        var borderT = FindChildRecursive(overlayT, "BorderImage");
                        if (borderT != null)
                        {
                            var img = borderT.GetComponent<Image>();
                            if (img != null)
                            {
                                img.sprite = borderSprite;
                                img.type = Image.Type.Sliced;
                                EditorUtility.SetDirty(img);
                                updated++;
                            }
                        }
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            EditorUtility.DisplayDialog("Sprites Updated",
                $"{updated} sprite(s) mis a jour.\n\n" +
                "Pour remplacer les placeholders:\n" +
                $"1. Placez vos sprites dans:\n   {SPRITES_FOLDER}/\n" +
                $"2. Nommez-les:\n   star_placeholder.png\n   border_frame_placeholder.png\n" +
                "3. Relancez cette commande.\n\n" +
                "Le wiring et les composants restent intacts.",
                "OK");
        }

        // ================================================================
        //  STAR PROGRESS UI
        // ================================================================

        private static int SetupStarProgressUI()
        {
            var kitchenHud = FindInScene("KitchenHud_Canvas");
            if (kitchenHud == null)
            {
                Debug.LogError("[GameplayUISetup] KitchenHud_Canvas not found. Run 'HUD > Build All HUD Canvases' first.");
                return 0;
            }

            // Remove existing if present
            var existingPanel = FindChildRecursive(kitchenHud.transform, "StarProgressPanel");
            if (existingPanel != null)
            {
                Undo.DestroyObjectImmediate(existingPanel.gameObject);
            }

            // Place stars in the HeaderBar, between CenterSection and PauseButton.
            // Anchored just left of the pause button so it reads as:
            //   [cauris]  [SAUCE DJOUMBLE 0/6]  [★★★]  [||]
            var headerBar = FindChildRecursive(kitchenHud.transform, "HeaderBar");
            Transform parent;
            if (headerBar != null)
            {
                parent = headerBar;
            }
            else
            {
                parent = FindChildRecursive(kitchenHud.transform, "SafeArea") ?? kitchenHud.transform;
                Debug.LogWarning("[GameplayUISetup] HeaderBar not found. Stars placed in SafeArea.");
            }

            var panelGO = new GameObject("StarProgressPanel");
            Undo.RegisterCreatedObjectUndo(panelGO, "Create StarProgressPanel");
            panelGO.transform.SetParent(parent, false);

            var panelRect = panelGO.AddComponent<RectTransform>();
            // Position between center text and pause button (right area of header)
            // PauseButton is at anchor (1, 0.5) offset (-40, 0)
            // Place stars just left of pause button
            panelRect.anchorMin = new Vector2(1f, 0.5f);
            panelRect.anchorMax = new Vector2(1f, 0.5f);
            panelRect.pivot = new Vector2(1f, 0.5f);
            panelRect.anchoredPosition = new Vector2(-75f, 0f); // left of pause button
            panelRect.sizeDelta = new Vector2(100f, 36f);

            // Add HorizontalLayoutGroup for even spacing
            var layout = panelGO.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 4f;
            layout.childAlignment = TextAnchor.MiddleRight;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            // Load star sprite (placeholder or artist-provided)
            var starSprite = AssetDatabase.LoadAssetAtPath<Sprite>(STAR_SPRITE_PATH);

            // Create 3 star images
            var star1 = CreateStarImage(panelGO.transform, "Star1", COL_STAR_GOLD, starSprite);
            var star2 = CreateStarImage(panelGO.transform, "Star2", COL_STAR_GRAY, starSprite);
            var star3 = CreateStarImage(panelGO.transform, "Star3", COL_STAR_GRAY, starSprite);

            // Add StarProgressUI component
            var starType = FindType("StarProgressUI");
            if (starType == null)
            {
                Debug.LogError("[GameplayUISetup] StarProgressUI script not found. Ensure it compiles.");
                return 0;
            }

            var starComp = panelGO.AddComponent(starType);
            var so = new SerializedObject(starComp);
            WireField(so, "_star1", star1.GetComponent<Image>());
            WireField(so, "_star2", star2.GetComponent<Image>());
            WireField(so, "_star3", star3.GetComponent<Image>());
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(starComp);

            Debug.Log("[GameplayUISetup] StarProgressPanel created with 3 star images + StarProgressUI wired.");
            return 1;
        }

        private static GameObject CreateStarImage(Transform parent, string name, Color color, Sprite sprite)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var rect = go.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(30f, 30f);

            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false; // display only
            img.preserveAspect = true;

            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Simple;
            }

            // Add LayoutElement for consistent sizing
            var le = go.AddComponent<LayoutElement>();
            le.preferredWidth = 30f;
            le.preferredHeight = 30f;

            return go;
        }

        // ================================================================
        //  FIRE GRID OVERLAY
        // ================================================================

        private static int SetupFireGridOverlay()
        {
            var kitchenHud = FindInScene("KitchenHud_Canvas");
            if (kitchenHud == null)
            {
                Debug.LogError("[GameplayUISetup] KitchenHud_Canvas not found.");
                return 0;
            }

            var parent = FindChildRecursive(kitchenHud.transform, "SafeArea") ?? kitchenHud.transform;

            // Remove existing if present
            var existing = FindChildRecursive(kitchenHud.transform, "FireGridOverlay");
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing.gameObject);
            }

            // Create overlay container — stretched to cover grid area
            var overlayGO = new GameObject("FireGridOverlay");
            Undo.RegisterCreatedObjectUndo(overlayGO, "Create FireGridOverlay");
            overlayGO.transform.SetParent(parent, false);

            var overlayRect = overlayGO.AddComponent<RectTransform>();
            // Match the actual grid area visible on screen:
            // - Left edge: slight margin (grid starts ~2% from left)
            // - Right edge: stops before fire gauge (~85% from left)
            // - Bottom: above power-up slots (~11% from bottom)
            // - Top: below recipe tracker panel (~78% from top of safe area)
            // These can be fine-tuned in the Inspector after creation.
            overlayRect.anchorMin = new Vector2(0.02f, 0.11f);
            overlayRect.anchorMax = new Vector2(0.86f, 0.78f);
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;

            // Ensure overlay is behind interactive elements (set as first sibling)
            overlayGO.transform.SetAsFirstSibling();

            // Create border image child (separate so the component can reference it)
            var borderGO = new GameObject("BorderImage");
            borderGO.transform.SetParent(overlayGO.transform, false);

            var borderRect = borderGO.AddComponent<RectTransform>();
            borderRect.anchorMin = Vector2.zero;
            borderRect.anchorMax = Vector2.one;
            borderRect.offsetMin = Vector2.zero;
            borderRect.offsetMax = Vector2.zero;

            var borderImg = borderGO.AddComponent<Image>();
            borderImg.color = COL_OVERLAY_FRAME;
            borderImg.raycastTarget = false; // must not block touch input

            // Apply border sprite if available
            var borderSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BORDER_SPRITE_PATH);
            if (borderSprite != null)
            {
                borderImg.sprite = borderSprite;
                borderImg.type = Image.Type.Sliced;
            }

            // Add CanvasGroup for optional global alpha control
            var canvasGroup = overlayGO.AddComponent<CanvasGroup>();
            canvasGroup.blocksRaycasts = false; // never block input
            canvasGroup.interactable = false;

            // Add FireGridOverlay component
            var overlayType = FindType("FireGridOverlay");
            if (overlayType == null)
            {
                Debug.LogError("[GameplayUISetup] FireGridOverlay script not found. Ensure it compiles.");
                return 0;
            }

            var overlayComp = overlayGO.AddComponent(overlayType);
            var so = new SerializedObject(overlayComp);
            WireField(so, "_borderImage", borderImg);
            WireField(so, "_canvasGroup", canvasGroup);
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(overlayComp);

            Debug.Log("[GameplayUISetup] FireGridOverlay created with border image + component wired.");
            return 1;
        }

        // ================================================================
        //  RECIPE HINT OVERLAY
        // ================================================================

        private static int SetupRecipeHintOverlay()
        {
            // RecipeHintOverlay lives on the KitchenGameManager's GameObject (or a child),
            // NOT on the HUD canvas — it's a gameplay component, not UI.
            var kitchenManagerType = FindType("KitchenGameManager");
            if (kitchenManagerType == null)
            {
                Debug.LogError("[GameplayUISetup] KitchenGameManager type not found.");
                return 0;
            }

            var managerObj = FindObjectOfType(kitchenManagerType);
            if (managerObj == null)
            {
                Debug.LogWarning("[GameplayUISetup] KitchenGameManager not found in scene. " +
                    "RecipeHintOverlay will be created when the scene has a KitchenGameManager.");
                return 0;
            }

            var managerGO = (managerObj as Component)?.gameObject;
            if (managerGO == null) return 0;

            // Check if already has RecipeHintOverlay
            var hintType = FindType("RecipeHintOverlay");
            if (hintType == null)
            {
                Debug.LogError("[GameplayUISetup] RecipeHintOverlay type not found. Ensure it compiles.");
                return 0;
            }

            var existingHint = managerGO.GetComponent(hintType);
            if (existingHint == null)
            {
                existingHint = Undo.AddComponent(managerGO, hintType);
                Debug.Log("[GameplayUISetup] RecipeHintOverlay added to KitchenGameManager.");
            }

            // Wire the RecipeHintOverlay reference on KitchenGameManager
            var so = new SerializedObject(managerObj as Component);
            WireField(so, "_recipeHintOverlay", existingHint);
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(managerObj as Component);

            Debug.Log("[GameplayUISetup] RecipeHintOverlay wired on KitchenGameManager.");
            return 1;
        }

        // ================================================================
        //  MAMIE BUBBLE UI
        // ================================================================

        private static int SetupMamieBubbleUI()
        {
            // Remove existing canvas if present
            var existingCanvas = FindInScene("MamieBubble_Canvas");
            if (existingCanvas != null)
            {
                Undo.DestroyObjectImmediate(existingCanvas);
            }
            // Also clean up old version that was parented to KitchenHud
            var kitchenHud = FindInScene("KitchenHud_Canvas");
            if (kitchenHud != null)
            {
                var oldBubble = FindChildRecursive(kitchenHud.transform, "MamieBubbleContainer");
                if (oldBubble != null)
                    Undo.DestroyObjectImmediate(oldBubble.gameObject);
            }

            // ── Dedicated Canvas (always active, independent of Market/Kitchen HUDs) ──
            var canvasGO = new GameObject("MamieBubble_Canvas");
            Undo.RegisterCreatedObjectUndo(canvasGO, "Create MamieBubble_Canvas");

            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 15; // Above HUDs (10-12), below popups (20+)

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGO.AddComponent<GraphicRaycaster>();

            // ── Container (child of canvas) ──
            var containerGO = new GameObject("MamieBubbleContainer");
            containerGO.transform.SetParent(canvasGO.transform, false);

            var containerRect = containerGO.AddComponent<RectTransform>();
            // Anchor bottom-left, positioned as if Mamie (bottom-left avatar) is speaking.
            // Tail points down-left toward her mouth.
            containerRect.anchorMin = new Vector2(0f, 0f);
            containerRect.anchorMax = new Vector2(0f, 0f);
            containerRect.pivot = new Vector2(0f, 0f);
            containerRect.anchoredPosition = new Vector2(100f, 200f); // right of Mamie, above power-ups
            containerRect.sizeDelta = new Vector2(500f, 90f);

            var canvasGroup = containerGO.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 0f; // start hidden — shown via DOTween fade
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;

            // ── Background (rounded rect placeholder) ──
            var bgGO = new GameObject("BubbleBackground");
            bgGO.transform.SetParent(containerGO.transform, false);

            var bgRect = bgGO.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;

            var bgImg = bgGO.AddComponent<Image>();
            bgImg.color = COL_BUBBLE_BG;
            bgImg.raycastTarget = false;

            // ── Text ──
            var textGO = new GameObject("BubbleText");
            textGO.transform.SetParent(bgGO.transform, false);

            var textRect = textGO.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            // Padding: 15px horizontal, 8px vertical
            textRect.offsetMin = new Vector2(15f, 8f);
            textRect.offsetMax = new Vector2(-15f, -8f);

            var text = textGO.AddComponent<Text>();
            text.text = "";
            text.color = COL_BUBBLE_TEXT;
            text.fontSize = 24;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 18;
            text.resizeTextMaxSize = 26;
            text.raycastTarget = false;
            // Use default font (Arial)
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null) text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            // ── Tail (triangle pointing down toward Mamie) ──
            var tailGO = new GameObject("BubbleTail");
            tailGO.transform.SetParent(containerGO.transform, false);

            var tailRect = tailGO.AddComponent<RectTransform>();
            // Bottom-left corner, pointing down-left toward Mamie avatar
            tailRect.anchorMin = new Vector2(0f, 0f);
            tailRect.anchorMax = new Vector2(0f, 0f);
            tailRect.pivot = new Vector2(0.5f, 1f);
            tailRect.anchoredPosition = new Vector2(30f, 0f); // slightly in from left edge
            tailRect.sizeDelta = new Vector2(30f, 20f);

            var tailImg = tailGO.AddComponent<Image>();
            tailImg.color = COL_BUBBLE_BG;
            tailImg.raycastTarget = false;

            // ── Add MamieBubbleUI component on the CANVAS (always active) ──
            // The script must stay on an always-active GameObject so OnEnable/OnDisable
            // event subscriptions persist. The container child is hidden via CanvasGroup alpha.
            var bubbleType = FindType("MamieBubbleUI");
            if (bubbleType == null)
            {
                Debug.LogError("[GameplayUISetup] MamieBubbleUI script not found. Ensure it compiles.");
                return 0;
            }

            var bubbleComp = canvasGO.AddComponent(bubbleType);
            var so = new SerializedObject(bubbleComp);
            WireField(so, "_bubbleGroup", canvasGroup);
            WireField(so, "_bubbleBackground", bgImg);
            WireField(so, "_bubbleTail", tailImg);
            WireField(so, "_bubbleText", text);
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(bubbleComp);

            Debug.Log("[GameplayUISetup] MamieBubbleUI created and wired (bulle de dialogue Mamie).");
            return 1;
        }

        // ================================================================
        //  PAUSE MENU UI
        // ================================================================

        [MenuItem("Mamie Cuisine/Gameplay UI/Setup Pause Menu")]
        public static void SetupPauseMenuOnly()
        {
            if (PlayModeGuard()) return;
            int created = SetupPauseMenuUI();
            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("Pause Menu Setup",
                $"{created} composant(s) cree(s) ou mis a jour.\n\n" +
                "PauseMenuUI wire avec:\n" +
                "  - Dark overlay + panel central\n" +
                "  - Boutons Resume, Restart, Quit\n" +
                "  - Sliders Son, Musique, Voix\n" +
                "  - Toggle Vibrations\n" +
                "  - Texte countdown 3-2-1\n" +
                "  - GenericPopupUI pour confirmations\n\n" +
                "Sauvegardez la scene (Ctrl+S).",
                "OK");
        }

        private static int SetupPauseMenuUI()
        {
            // Find or create PauseMenu canvas on the Overlay layer
            var existingCanvas = FindInScene("PauseMenu_Canvas");
            if (existingCanvas != null)
            {
                Undo.DestroyObjectImmediate(existingCanvas);
            }

            // ── Canvas ──
            var canvasGO = new GameObject("PauseMenu_Canvas");
            Undo.RegisterCreatedObjectUndo(canvasGO, "Create PauseMenu_Canvas");

            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 35; // Above HUDs (20), below Overlay (40)

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGO.AddComponent<GraphicRaycaster>();

            // CanvasGroup on root — PauseMenuUI uses this for visibility (GO stays active)
            var pauseCanvasGroup = canvasGO.AddComponent<CanvasGroup>();
            pauseCanvasGroup.alpha = 0f;
            pauseCanvasGroup.interactable = false;
            pauseCanvasGroup.blocksRaycasts = false;

            // ── Dark Overlay ──
            var overlayGO = new GameObject("DarkOverlay");
            overlayGO.transform.SetParent(canvasGO.transform, false);
            var overlayRect = overlayGO.AddComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            var overlayImg = overlayGO.AddComponent<Image>();
            overlayImg.color = new Color(0f, 0f, 0f, 0.7f);
            overlayImg.raycastTarget = true;

            // ── Central Panel ──
            var panelGO = new GameObject("CentralPanel");
            panelGO.transform.SetParent(canvasGO.transform, false);
            var panelRect = panelGO.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(800f, 900f);

            var panelImg = panelGO.AddComponent<Image>();
            panelImg.color = new Color(0.35f, 0.22f, 0.12f, 0.95f); // marron bois
            panelImg.raycastTarget = true;

            var panelLayout = panelGO.AddComponent<VerticalLayoutGroup>();
            panelLayout.spacing = 20f;
            panelLayout.padding = new RectOffset(40, 40, 40, 40);
            panelLayout.childAlignment = TextAnchor.UpperCenter;
            panelLayout.childControlWidth = true;
            panelLayout.childControlHeight = false;
            panelLayout.childForceExpandWidth = true;
            panelLayout.childForceExpandHeight = false;

            // ── Title ──
            var titleGO = CreateTextChild(panelGO.transform, "TitleText", "PAUSE", 48, TextAnchor.MiddleCenter, 60f);

            // ── Sound Slider ──
            var soundRow = CreateSliderRow(panelGO.transform, "SoundRow", "Son", 80f);
            // ── Music Slider ──
            var musicRow = CreateSliderRow(panelGO.transform, "MusicRow", "Musique", 80f);
            // ── Voice Slider ──
            var voiceRow = CreateSliderRow(panelGO.transform, "VoiceRow", "Voix", 80f);

            // ── Vibrations Toggle Row ──
            var vibRow = CreateToggleRow(panelGO.transform, "VibrationsRow", "Vibrations", 60f);

            // ── Spacer ──
            var spacer = new GameObject("Spacer");
            spacer.transform.SetParent(panelGO.transform, false);
            var spacerRect = spacer.AddComponent<RectTransform>();
            var spacerLE = spacer.AddComponent<LayoutElement>();
            spacerLE.preferredHeight = 20f;

            // ── Buttons ──
            var resumeBtn = CreateButton(panelGO.transform, "ResumeButton", "Reprendre",
                new Color(0.20f, 0.65f, 0.30f, 1f), 70f);
            var restartBtn = CreateButton(panelGO.transform, "RestartButton", "Recommencer",
                new Color(0.85f, 0.60f, 0.10f, 1f), 70f);
            var quitBtn = CreateButton(panelGO.transform, "QuitButton", "Quitter",
                new Color(0.75f, 0.20f, 0.20f, 1f), 70f);

            // ── Countdown Text (hidden by default, centered on canvas) ──
            var countdownGO = new GameObject("CountdownText");
            countdownGO.transform.SetParent(canvasGO.transform, false);
            var countdownRect = countdownGO.AddComponent<RectTransform>();
            countdownRect.anchorMin = new Vector2(0.5f, 0.5f);
            countdownRect.anchorMax = new Vector2(0.5f, 0.5f);
            countdownRect.sizeDelta = new Vector2(200f, 200f);
            var countdownText = countdownGO.AddComponent<Text>();
            countdownText.text = "3";
            countdownText.fontSize = 120;
            countdownText.alignment = TextAnchor.MiddleCenter;
            countdownText.color = Color.white;
            countdownText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (countdownText.font == null) countdownText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            countdownGO.SetActive(false);

            // ── Confirmation Popup (GenericPopupUI child) ──
            var popupGO = CreateGenericPopup(canvasGO.transform);

            // ── Add PauseMenuUI component and wire ──
            var pauseType = FindType("PauseMenuUI");
            if (pauseType == null)
            {
                Debug.LogError("[GameplayUISetup] PauseMenuUI script not found. Ensure it compiles.");
                return 0;
            }

            var pauseComp = canvasGO.AddComponent(pauseType);
            var so = new SerializedObject(pauseComp);
            WireField(so, "_canvasGroup", pauseCanvasGroup);
            WireField(so, "_darkOverlay", overlayImg);
            WireField(so, "_centralPanel", panelRect);
            WireField(so, "_resumeButton", resumeBtn.GetComponent<Button>());
            WireField(so, "_restartButton", restartBtn.GetComponent<Button>());
            WireField(so, "_quitButton", quitBtn.GetComponent<Button>());
            WireField(so, "_soundSlider", FindChildRecursive(soundRow.transform, "Slider")?.GetComponent<Slider>());
            WireField(so, "_musicSlider", FindChildRecursive(musicRow.transform, "Slider")?.GetComponent<Slider>());
            WireField(so, "_voiceSlider", FindChildRecursive(voiceRow.transform, "Slider")?.GetComponent<Slider>());
            WireField(so, "_soundLabel", FindChildRecursive(soundRow.transform, "ValueLabel")?.GetComponent<Text>());
            WireField(so, "_musicLabel", FindChildRecursive(musicRow.transform, "ValueLabel")?.GetComponent<Text>());
            WireField(so, "_voiceLabel", FindChildRecursive(voiceRow.transform, "ValueLabel")?.GetComponent<Text>());
            WireField(so, "_vibrationsToggle", FindChildRecursive(vibRow.transform, "Toggle")?.GetComponent<Toggle>());
            WireField(so, "_countdownText", countdownText);

            // Wire confirmation popup
            var popupType = FindType("GenericPopupUI");
            if (popupType != null)
            {
                var popupComp = popupGO.GetComponent(popupType);
                WireField(so, "_confirmationPopup", popupComp);
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(pauseComp);

            // GO stays active — PauseMenuUI.Awake() hides via CanvasGroup
            Debug.Log("[GameplayUISetup] PauseMenuUI created and wired.");
            return 1;
        }

        // ── Pause Menu helper: create a slider row (Label + Slider + ValueLabel) ──
        private static GameObject CreateSliderRow(Transform parent, string name, string label, float height)
        {
            var rowGO = new GameObject(name);
            rowGO.transform.SetParent(parent, false);
            var rowRect = rowGO.AddComponent<RectTransform>();

            var rowLE = rowGO.AddComponent<LayoutElement>();
            rowLE.preferredHeight = height;

            var rowLayout = rowGO.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 10f;
            rowLayout.childAlignment = TextAnchor.MiddleLeft;
            rowLayout.childControlWidth = false;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = true;

            // Label
            var labelGO = new GameObject("Label");
            labelGO.transform.SetParent(rowGO.transform, false);
            var labelText = labelGO.AddComponent<Text>();
            labelText.text = label;
            labelText.fontSize = 30;
            labelText.color = Color.white;
            labelText.alignment = TextAnchor.MiddleLeft;
            labelText.raycastTarget = false;
            labelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (labelText.font == null) labelText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            var labelLE = labelGO.AddComponent<LayoutElement>();
            labelLE.preferredWidth = 200f;

            // Slider
            var sliderGO = CreateSlider(rowGO.transform, "Slider");
            var sliderLE = sliderGO.AddComponent<LayoutElement>();
            sliderLE.preferredWidth = 380f;
            sliderLE.flexibleWidth = 1f;

            // Value Label
            var valueGO = new GameObject("ValueLabel");
            valueGO.transform.SetParent(rowGO.transform, false);
            var valueText = valueGO.AddComponent<Text>();
            valueText.text = "100%";
            valueText.fontSize = 28;
            valueText.color = Color.white;
            valueText.alignment = TextAnchor.MiddleRight;
            valueText.raycastTarget = false;
            valueText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (valueText.font == null) valueText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            var valueLE = valueGO.AddComponent<LayoutElement>();
            valueLE.preferredWidth = 100f;

            return rowGO;
        }

        private static GameObject CreateSlider(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();

            var slider = go.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;

            // Background
            var bgGO = new GameObject("Background");
            bgGO.transform.SetParent(go.transform, false);
            var bgRect = bgGO.AddComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0f, 0.4f);
            bgRect.anchorMax = new Vector2(1f, 0.6f);
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            var bgImg = bgGO.AddComponent<Image>();
            bgImg.color = new Color(0.2f, 0.2f, 0.2f, 0.8f);

            // Fill area
            var fillAreaGO = new GameObject("Fill Area");
            fillAreaGO.transform.SetParent(go.transform, false);
            var fillAreaRect = fillAreaGO.AddComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0f, 0.4f);
            fillAreaRect.anchorMax = new Vector2(1f, 0.6f);
            fillAreaRect.offsetMin = Vector2.zero;
            fillAreaRect.offsetMax = Vector2.zero;

            var fillGO = new GameObject("Fill");
            fillGO.transform.SetParent(fillAreaGO.transform, false);
            var fillRect = fillGO.AddComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            var fillImg = fillGO.AddComponent<Image>();
            fillImg.color = new Color(1f, 0.82f, 0.20f, 1f); // gold

            slider.fillRect = fillRect;

            // Handle area
            var handleAreaGO = new GameObject("Handle Slide Area");
            handleAreaGO.transform.SetParent(go.transform, false);
            var handleAreaRect = handleAreaGO.AddComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = Vector2.zero;
            handleAreaRect.offsetMax = Vector2.zero;

            var handleGO = new GameObject("Handle");
            handleGO.transform.SetParent(handleAreaGO.transform, false);
            var handleRect = handleGO.AddComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(30f, 30f);
            var handleImg = handleGO.AddComponent<Image>();
            handleImg.color = Color.white;

            slider.handleRect = handleRect;

            return go;
        }

        private static GameObject CreateToggleRow(Transform parent, string name, string label, float height)
        {
            var rowGO = new GameObject(name);
            rowGO.transform.SetParent(parent, false);

            var rowLE = rowGO.AddComponent<LayoutElement>();
            rowLE.preferredHeight = height;

            var rowLayout = rowGO.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 10f;
            rowLayout.childAlignment = TextAnchor.MiddleLeft;
            rowLayout.childControlWidth = false;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = true;

            // Label
            var labelGO = new GameObject("Label");
            labelGO.transform.SetParent(rowGO.transform, false);
            var labelText = labelGO.AddComponent<Text>();
            labelText.text = label;
            labelText.fontSize = 30;
            labelText.color = Color.white;
            labelText.alignment = TextAnchor.MiddleLeft;
            labelText.raycastTarget = false;
            labelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (labelText.font == null) labelText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            var labelLE = labelGO.AddComponent<LayoutElement>();
            labelLE.preferredWidth = 200f;

            // Toggle
            var toggleGO = new GameObject("Toggle");
            toggleGO.transform.SetParent(rowGO.transform, false);
            var toggle = toggleGO.AddComponent<Toggle>();
            toggle.isOn = true;

            // Toggle background
            var toggleBg = new GameObject("Background");
            toggleBg.transform.SetParent(toggleGO.transform, false);
            var toggleBgRect = toggleBg.AddComponent<RectTransform>();
            toggleBgRect.sizeDelta = new Vector2(50f, 50f);
            var toggleBgImg = toggleBg.AddComponent<Image>();
            toggleBgImg.color = new Color(0.3f, 0.3f, 0.3f, 0.8f);

            // Toggle checkmark
            var checkGO = new GameObject("Checkmark");
            checkGO.transform.SetParent(toggleBg.transform, false);
            var checkRect = checkGO.AddComponent<RectTransform>();
            checkRect.anchorMin = Vector2.zero;
            checkRect.anchorMax = Vector2.one;
            checkRect.offsetMin = new Vector2(5f, 5f);
            checkRect.offsetMax = new Vector2(-5f, -5f);
            var checkImg = checkGO.AddComponent<Image>();
            checkImg.color = new Color(1f, 0.82f, 0.20f, 1f);

            toggle.targetGraphic = toggleBgImg;
            toggle.graphic = checkImg;

            var toggleLE = toggleGO.AddComponent<LayoutElement>();
            toggleLE.preferredWidth = 50f;

            return rowGO;
        }

        private static GameObject CreateButton(Transform parent, string name, string label, Color color, float height)
        {
            var btnGO = new GameObject(name);
            btnGO.transform.SetParent(parent, false);

            var btnLE = btnGO.AddComponent<LayoutElement>();
            btnLE.preferredHeight = height;

            var btnImg = btnGO.AddComponent<Image>();
            btnImg.color = color;

            var btn = btnGO.AddComponent<Button>();
            btn.targetGraphic = btnImg;

            // Button text
            var textGO = new GameObject("Text");
            textGO.transform.SetParent(btnGO.transform, false);
            var textRect = textGO.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            var text = textGO.AddComponent<Text>();
            text.text = label;
            text.fontSize = 34;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null) text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            return btnGO;
        }

        private static GameObject CreateTextChild(Transform parent, string name, string content, int fontSize, TextAnchor alignment, float height)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height;

            var text = go.AddComponent<Text>();
            text.text = content;
            text.fontSize = fontSize;
            text.color = Color.white;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null) text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            return go;
        }

        private static GameObject CreateGenericPopup(Transform parent)
        {
            var popupGO = new GameObject("ConfirmationPopup");
            popupGO.transform.SetParent(parent, false);

            // Dark overlay
            var overlayGO = new GameObject("DarkOverlay");
            overlayGO.transform.SetParent(popupGO.transform, false);
            var overlayRect = overlayGO.AddComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            var overlayImg = overlayGO.AddComponent<Image>();
            overlayImg.color = new Color(0f, 0f, 0f, 0.5f);

            // Popup panel
            var panelGO = new GameObject("PopupPanel");
            panelGO.transform.SetParent(popupGO.transform, false);
            var panelRect = panelGO.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(600f, 350f);

            var panelImg = panelGO.AddComponent<Image>();
            panelImg.color = new Color(0.30f, 0.20f, 0.12f, 0.98f);

            var panelLayout = panelGO.AddComponent<VerticalLayoutGroup>();
            panelLayout.spacing = 15f;
            panelLayout.padding = new RectOffset(30, 30, 25, 25);
            panelLayout.childAlignment = TextAnchor.UpperCenter;
            panelLayout.childControlWidth = true;
            panelLayout.childControlHeight = false;
            panelLayout.childForceExpandWidth = true;
            panelLayout.childForceExpandHeight = false;

            // Title
            var titleGO = CreateTextChild(panelGO.transform, "TitleText", "Confirmer ?", 36, TextAnchor.MiddleCenter, 50f);
            // Message
            var msgGO = CreateTextChild(panelGO.transform, "MessageText", "", 28, TextAnchor.MiddleCenter, 80f);

            // Button container
            var btnContainer = new GameObject("ButtonContainer");
            btnContainer.transform.SetParent(panelGO.transform, false);
            var btnContainerLE = btnContainer.AddComponent<LayoutElement>();
            btnContainerLE.preferredHeight = 70f;
            var btnLayout = btnContainer.AddComponent<HorizontalLayoutGroup>();
            btnLayout.spacing = 20f;
            btnLayout.childAlignment = TextAnchor.MiddleCenter;
            btnLayout.childControlWidth = false;
            btnLayout.childControlHeight = true;
            btnLayout.childForceExpandWidth = false;
            btnLayout.childForceExpandHeight = true;

            // Confirm button
            var confirmGO = new GameObject("ConfirmButton");
            confirmGO.transform.SetParent(btnContainer.transform, false);
            var confirmImg = confirmGO.AddComponent<Image>();
            confirmImg.color = new Color(0.20f, 0.65f, 0.30f, 1f);
            var confirmBtn = confirmGO.AddComponent<Button>();
            confirmBtn.targetGraphic = confirmImg;
            var confirmLE = confirmGO.AddComponent<LayoutElement>();
            confirmLE.preferredWidth = 220f;

            var confirmTextGO = new GameObject("Text");
            confirmTextGO.transform.SetParent(confirmGO.transform, false);
            var confirmTextRect = confirmTextGO.AddComponent<RectTransform>();
            confirmTextRect.anchorMin = Vector2.zero;
            confirmTextRect.anchorMax = Vector2.one;
            confirmTextRect.offsetMin = Vector2.zero;
            confirmTextRect.offsetMax = Vector2.zero;
            var confirmText = confirmTextGO.AddComponent<Text>();
            confirmText.text = "Oui";
            confirmText.fontSize = 30;
            confirmText.color = Color.white;
            confirmText.alignment = TextAnchor.MiddleCenter;
            confirmText.raycastTarget = false;
            confirmText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (confirmText.font == null) confirmText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            // Cancel button
            var cancelGO = new GameObject("CancelButton");
            cancelGO.transform.SetParent(btnContainer.transform, false);
            var cancelImg = cancelGO.AddComponent<Image>();
            cancelImg.color = new Color(0.50f, 0.50f, 0.50f, 1f);
            var cancelBtn = cancelGO.AddComponent<Button>();
            cancelBtn.targetGraphic = cancelImg;
            var cancelLE = cancelGO.AddComponent<LayoutElement>();
            cancelLE.preferredWidth = 220f;

            var cancelTextGO = new GameObject("Text");
            cancelTextGO.transform.SetParent(cancelGO.transform, false);
            var cancelTextRect = cancelTextGO.AddComponent<RectTransform>();
            cancelTextRect.anchorMin = Vector2.zero;
            cancelTextRect.anchorMax = Vector2.one;
            cancelTextRect.offsetMin = Vector2.zero;
            cancelTextRect.offsetMax = Vector2.zero;
            var cancelText = cancelTextGO.AddComponent<Text>();
            cancelText.text = "Non";
            cancelText.fontSize = 30;
            cancelText.color = Color.white;
            cancelText.alignment = TextAnchor.MiddleCenter;
            cancelText.raycastTarget = false;
            cancelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (cancelText.font == null) cancelText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            // Wire GenericPopupUI
            var popupType = FindType("GenericPopupUI");
            if (popupType != null)
            {
                var popupComp = popupGO.AddComponent(popupType);
                var so = new SerializedObject(popupComp);
                WireField(so, "_darkOverlay", overlayImg);
                WireField(so, "_popupPanel", panelRect);
                WireField(so, "_titleText", titleGO.GetComponent<Text>());
                WireField(so, "_messageText", msgGO.GetComponent<Text>());
                WireField(so, "_confirmButton", confirmBtn);
                WireField(so, "_cancelButton", cancelBtn);
                WireField(so, "_confirmButtonText", confirmText);
                WireField(so, "_cancelButtonText", cancelText);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(popupComp);
            }

            // GO stays active — GenericPopupUI hides via panel scale=0

            return popupGO;
        }

        // ================================================================
        //  WIRE KITCHEN HUD REFERENCES
        // ================================================================

        /// <summary>
        /// Wires new component references on KitchenHudUI.
        /// Called after all components are created.
        /// </summary>
        private static void WireKitchenHudReferences()
        {
            var kitchenHud = FindInScene("KitchenHud_Canvas");
            if (kitchenHud == null) return;

            var hudType = FindType("KitchenHudUI");
            if (hudType == null) return;

            var hudComp = kitchenHud.GetComponent(hudType);
            if (hudComp == null) return;

            var so = new SerializedObject(hudComp);

            // Wire StarProgressUI
            var starPanel = FindChildRecursive(kitchenHud.transform, "StarProgressPanel");
            if (starPanel != null)
            {
                var starType = FindType("StarProgressUI");
                if (starType != null)
                {
                    var starComp = starPanel.GetComponent(starType);
                    WireField(so, "_starProgressUI", starComp);
                }
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(hudComp);

            Debug.Log("[GameplayUISetup] KitchenHudUI references wired.");
        }

        // ================================================================
        //  PLACEHOLDER SPRITE GENERATION
        // ================================================================

        private static void EnsureSpriteFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Art"))
                AssetDatabase.CreateFolder("Assets/_Project", "Art");
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Art/UI"))
                AssetDatabase.CreateFolder("Assets/_Project/Art", "UI");
            if (!AssetDatabase.IsValidFolder(SPRITES_FOLDER))
                AssetDatabase.CreateFolder("Assets/_Project/Art/UI", "GameplayOverlay");
        }

        /// <summary>
        /// Creates placeholder sprite textures if they don't already exist.
        /// Artists replace these files in-place — the wiring references the asset path,
        /// so swapping the file preserves all references.
        /// </summary>
        private static void CreatePlaceholderSprites()
        {
            // Star placeholder (5-point star shape)
            if (AssetDatabase.LoadAssetAtPath<Sprite>(STAR_SPRITE_PATH) == null)
            {
                var starTex = GenerateStarTexture(128, COL_STAR_GOLD);
                SaveTexture(starTex, STAR_SPRITE_PATH, isStar: true);
                Debug.Log($"[GameplayUISetup] Created placeholder star sprite: {STAR_SPRITE_PATH}");
            }

            // Border placeholder (hollow rectangle frame)
            if (AssetDatabase.LoadAssetAtPath<Sprite>(BORDER_SPRITE_PATH) == null)
            {
                var borderTex = GenerateBorderTexture(128, 8, Color.white);
                SaveTexture(borderTex, BORDER_SPRITE_PATH, isStar: false);
                Debug.Log($"[GameplayUISetup] Created placeholder border sprite: {BORDER_SPRITE_PATH}");
            }
        }

        /// <summary>
        /// Generates a 5-point star texture. The star shape ensures it's clearly
        /// identifiable as a placeholder (not just a colored square).
        /// </summary>
        private static Texture2D GenerateStarTexture(int size, Color color)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];

            // Clear to transparent
            var clear = new Color(0, 0, 0, 0);
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = clear;

            // Draw 5-point star using point-in-polygon test
            float cx = size / 2f;
            float cy = size / 2f;
            float outerR = size * 0.45f;
            float innerR = size * 0.18f;

            // Generate star polygon vertices (10 points: alternating outer/inner)
            var verts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float angle = Mathf.PI / 2f + i * Mathf.PI / 5f; // start from top
                float r = (i % 2 == 0) ? outerR : innerR;
                verts[i] = new Vector2(cx + r * Mathf.Cos(angle), cy + r * Mathf.Sin(angle));
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    if (PointInPolygon(new Vector2(x, y), verts))
                        pixels[y * size + x] = color;
                }
            }

            tex.SetPixels(pixels);
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply();
            return tex;
        }

        /// <summary>
        /// Generates a hollow rectangle border texture for 9-slice usage.
        /// Transparent center, colored border of given thickness.
        /// </summary>
        private static Texture2D GenerateBorderTexture(int size, int borderWidth, Color color)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];

            var clear = new Color(0, 0, 0, 0);
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = clear;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isBorder = x < borderWidth || x >= size - borderWidth
                                 || y < borderWidth || y >= size - borderWidth;
                    if (isBorder)
                        pixels[y * size + x] = color;
                }
            }

            tex.SetPixels(pixels);
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply();
            return tex;
        }

        private static bool PointInPolygon(Vector2 point, Vector2[] polygon)
        {
            bool inside = false;
            int j = polygon.Length - 1;
            for (int i = 0; i < polygon.Length; j = i++)
            {
                if ((polygon[i].y > point.y) != (polygon[j].y > point.y) &&
                    point.x < (polygon[j].x - polygon[i].x) * (point.y - polygon[i].y) /
                    (polygon[j].y - polygon[i].y) + polygon[i].x)
                {
                    inside = !inside;
                }
            }
            return inside;
        }

        private static void SaveTexture(Texture2D tex, string path, bool isStar)
        {
            var bytes = tex.EncodeToPNG();
            var fullPath = System.IO.Path.Combine(Application.dataPath, "..", path);
            System.IO.File.WriteAllBytes(fullPath, bytes);
            AssetDatabase.Refresh();

            // Configure import settings
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 128;

                // 9-slice border for frame sprite
                if (!isStar)
                {
                    importer.spriteBorder = new Vector4(10, 10, 10, 10);
                }

                importer.SaveAndReimport();
            }
        }

        // ================================================================
        //  UTILITY HELPERS (same patterns as HudPrefabWiringEditor)
        // ================================================================

        private static void WireField(SerializedObject so, string fieldName, UnityEngine.Object obj)
        {
            if (obj == null) return;
            var prop = so.FindProperty(fieldName);
            if (prop != null)
                prop.objectReferenceValue = obj;
            else
                Debug.LogWarning($"[GameplayUISetup] Field '{fieldName}' not found on {so.targetObject.GetType().Name}");
        }

        private static GameObject FindInScene(string goName)
        {
            var go = GameObject.Find(goName);
            if (go != null) return go;
            var all = Resources.FindObjectsOfTypeAll<GameObject>();
            return Array.Find(all, g => g.name == goName && g.scene.IsValid());
        }

        private static Transform FindChildRecursive(Transform parent, string childName)
        {
            if (parent == null) return null;
            var direct = parent.Find(childName);
            if (direct != null) return direct;
            for (int i = 0; i < parent.childCount; i++)
            {
                var found = FindChildRecursive(parent.GetChild(i), childName);
                if (found != null) return found;
            }
            return null;
        }

        private static Type FindType(string typeName) =>
            AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .FirstOrDefault(t => t.Name == typeName && typeof(Component).IsAssignableFrom(t));

        private static UnityEngine.Object FindObjectOfType(Type type)
        {
            if (type == null) return null;
            var all = Resources.FindObjectsOfTypeAll(type);
            foreach (var obj in all)
            {
                var comp = obj as Component;
                if (comp == null) continue;
                try { if (comp.gameObject.scene.IsValid()) return obj; } catch { continue; }
            }
            return null;
        }

        // ================================================================
        //  MID-GAME POWER-UP POPUP
        // ================================================================

        [MenuItem("Mamie Cuisine/Gameplay UI/Setup Mid-Game PowerUp Popup")]
        public static void SetupMidGamePowerUpPopup()
        {
            if (PlayModeGuard()) return;

            int created = 0;
            created += CreateMidGamePopupUnderCanvas("MarketHud");
            created += CreateMidGamePopupUnderCanvas("KitchenHud");

            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("Mid-Game PowerUp Popup",
                $"{created} popup(s) cree(s).\n\n" +
                "MidGamePowerUpPopup ajoute sous MarketHud et KitchenHud.\n" +
                "Les slots vides '+' ouvriront ce popup en jeu.\n\n" +
                "Sauvegardez la scene (Ctrl+S).",
                "OK");
        }

        private static int CreateMidGamePopupUnderCanvas(string canvasNameContains)
        {
            // Find the parent canvas
            var allCanvases = Resources.FindObjectsOfTypeAll<Canvas>();
            Canvas targetCanvas = null;
            foreach (var c in allCanvases)
            {
                if (!c.gameObject.scene.IsValid()) continue;
                if (c.name.Contains(canvasNameContains))
                {
                    targetCanvas = c;
                    break;
                }
            }

            if (targetCanvas == null)
            {
                Debug.LogWarning($"[GameplayUISetupEditor] Canvas containing '{canvasNameContains}' not found in scene.");
                return 0;
            }

            // Check if popup already exists
            var existingPopup = targetCanvas.transform.Find("MidGamePowerUpPopup");
            if (existingPopup != null)
            {
                Debug.Log($"[GameplayUISetupEditor] MidGamePowerUpPopup already exists under {canvasNameContains}. Skipping.");
                return 0;
            }

            // ── Root GO ──
            var popupGO = new GameObject("MidGamePowerUpPopup");
            popupGO.transform.SetParent(targetCanvas.transform, false);
            var popupRect = popupGO.AddComponent<RectTransform>();
            popupRect.anchorMin = Vector2.zero;
            popupRect.anchorMax = Vector2.one;
            popupRect.offsetMin = Vector2.zero;
            popupRect.offsetMax = Vector2.zero;

            // ── Dark overlay (blocks input, tap to close) ──
            var overlayGO = new GameObject("DarkOverlay");
            overlayGO.transform.SetParent(popupGO.transform, false);
            var overlayRect = overlayGO.AddComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            var overlayImg = overlayGO.AddComponent<Image>();
            overlayImg.color = new Color(0f, 0f, 0f, 0.7f);
            overlayImg.raycastTarget = true;
            var overlayBtn = overlayGO.AddComponent<Button>();
            overlayBtn.transition = Selectable.Transition.None;

            // ── Panel (bottom-anchored sheet style) ──
            var panelGO = new GameObject("Panel");
            panelGO.transform.SetParent(popupGO.transform, false);
            var panelRect = panelGO.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.04f, 0.08f);
            panelRect.anchorMax = new Vector2(0.96f, 0.92f);
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            var panelImg = panelGO.AddComponent<Image>();
            panelImg.color = new Color(0.12f, 0.08f, 0.04f, 0.97f);

            var panelLayout = panelGO.AddComponent<VerticalLayoutGroup>();
            panelLayout.padding = new RectOffset(20, 20, 16, 20);
            panelLayout.spacing = 10;
            panelLayout.childAlignment = TextAnchor.UpperCenter;
            panelLayout.childControlHeight = false;
            panelLayout.childControlWidth = true;
            panelLayout.childForceExpandWidth = true;
            panelLayout.childForceExpandHeight = false;

            // ── Header area ──
            var headerGO = new GameObject("Header");
            headerGO.transform.SetParent(panelGO.transform, false);
            headerGO.AddComponent<RectTransform>().sizeDelta = new Vector2(0, 70);
            headerGO.AddComponent<LayoutElement>().preferredHeight = 70;

            // Title (TMP)
            var titleGO = new GameObject("Title");
            titleGO.transform.SetParent(headerGO.transform, false);
            var titleRect = titleGO.AddComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.1f, 0.45f);
            titleRect.anchorMax = new Vector2(0.9f, 1f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;
            var titleTMP = titleGO.AddComponent<TextMeshProUGUI>();
            titleTMP.text = "ACHETER UN POUVOIR";
            titleTMP.fontSize = 32;
            titleTMP.fontStyle = FontStyles.Bold;
            titleTMP.color = new Color(1f, 0.88f, 0.4f);
            titleTMP.alignment = TextAlignmentOptions.Center;
            titleTMP.raycastTarget = false;

            // Cauris balance (TMP)
            var caurisGO = new GameObject("CaurisBalance");
            caurisGO.transform.SetParent(headerGO.transform, false);
            var caurisRect = caurisGO.AddComponent<RectTransform>();
            caurisRect.anchorMin = new Vector2(0.2f, 0f);
            caurisRect.anchorMax = new Vector2(0.8f, 0.45f);
            caurisRect.offsetMin = Vector2.zero;
            caurisRect.offsetMax = Vector2.zero;
            var caurisTMP = caurisGO.AddComponent<TextMeshProUGUI>();
            caurisTMP.text = "---c";
            caurisTMP.fontSize = 22;
            caurisTMP.color = new Color(1f, 0.9f, 0.5f);
            caurisTMP.alignment = TextAlignmentOptions.Center;
            caurisTMP.raycastTarget = false;

            // Close X button (top-right corner of panel)
            var closeGO = new GameObject("CloseButton");
            closeGO.transform.SetParent(headerGO.transform, false);
            var closeRect = closeGO.AddComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(1f, 1f);
            closeRect.anchorMax = new Vector2(1f, 1f);
            closeRect.pivot = new Vector2(1f, 1f);
            closeRect.sizeDelta = new Vector2(48, 48);
            closeRect.anchoredPosition = new Vector2(8, 8);
            var closeImg = closeGO.AddComponent<Image>();
            closeImg.color = new Color(0.5f, 0.15f, 0.12f, 0.95f);
            var closeBtn = closeGO.AddComponent<Button>();
            closeBtn.targetGraphic = closeImg;

            var closeLabelGO = new GameObject("Label");
            closeLabelGO.transform.SetParent(closeGO.transform, false);
            var closeLabelRect = closeLabelGO.AddComponent<RectTransform>();
            closeLabelRect.anchorMin = Vector2.zero;
            closeLabelRect.anchorMax = Vector2.one;
            closeLabelRect.offsetMin = Vector2.zero;
            closeLabelRect.offsetMax = Vector2.zero;
            var closeLabelTMP = closeLabelGO.AddComponent<TextMeshProUGUI>();
            closeLabelTMP.text = "X";
            closeLabelTMP.fontSize = 28;
            closeLabelTMP.fontStyle = FontStyles.Bold;
            closeLabelTMP.color = Color.white;
            closeLabelTMP.alignment = TextAlignmentOptions.Center;
            closeLabelTMP.raycastTarget = false;

            // ── Divider line ──
            var dividerGO = new GameObject("Divider");
            dividerGO.transform.SetParent(panelGO.transform, false);
            dividerGO.AddComponent<RectTransform>().sizeDelta = new Vector2(0, 2);
            dividerGO.AddComponent<LayoutElement>().preferredHeight = 2;
            var dividerImg = dividerGO.AddComponent<Image>();
            dividerImg.color = new Color(1f, 0.85f, 0.3f, 0.15f);
            dividerImg.raycastTarget = false;

            // ── ScrollView for item cards ──
            var scrollGO = new GameObject("ScrollView");
            scrollGO.transform.SetParent(panelGO.transform, false);
            scrollGO.AddComponent<RectTransform>().sizeDelta = new Vector2(0, 300);
            var scrollLE = scrollGO.AddComponent<LayoutElement>();
            scrollLE.flexibleHeight = 1;
            var scrollView = scrollGO.AddComponent<ScrollRect>();
            scrollView.horizontal = false;
            scrollView.vertical = true;
            scrollView.movementType = ScrollRect.MovementType.Elastic;
            scrollView.elasticity = 0.1f;
            scrollView.scrollSensitivity = 20f;
            var scrollImg = scrollGO.AddComponent<Image>();
            scrollImg.color = new Color(0, 0, 0, 0); // transparent mask
            scrollGO.AddComponent<Mask>().showMaskGraphic = false;

            // Viewport
            var viewportGO = new GameObject("Viewport");
            viewportGO.transform.SetParent(scrollGO.transform, false);
            var viewportRect = viewportGO.AddComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            var viewportImg = viewportGO.AddComponent<Image>();
            viewportImg.color = Color.white;
            viewportImg.raycastTarget = true;
            var viewportMask = viewportGO.AddComponent<Mask>();
            viewportMask.showMaskGraphic = false;

            // Content (item container)
            var containerGO = new GameObject("ItemContainer");
            containerGO.transform.SetParent(viewportGO.transform, false);
            var containerRect = containerGO.AddComponent<RectTransform>();
            containerRect.anchorMin = new Vector2(0, 1);
            containerRect.anchorMax = new Vector2(1, 1);
            containerRect.pivot = new Vector2(0.5f, 1f);
            containerRect.sizeDelta = new Vector2(0, 0);
            var containerLayout = containerGO.AddComponent<VerticalLayoutGroup>();
            containerLayout.spacing = 12;
            containerLayout.padding = new RectOffset(0, 0, 4, 4);
            containerLayout.childAlignment = TextAnchor.UpperCenter;
            containerLayout.childControlHeight = false;
            containerLayout.childControlWidth = true;
            containerLayout.childForceExpandWidth = true;
            containerLayout.childForceExpandHeight = false;
            var containerFitter = containerGO.AddComponent<ContentSizeFitter>();
            containerFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollView.content = containerRect;
            scrollView.viewport = viewportRect;

            // Item template (hidden by default)
            var templateGO = CreatePopupItemTemplate(containerGO.transform);
            templateGO.SetActive(false);

            // Wire the MidGamePowerUpPopupUI component
            var popupType = FindType("MidGamePowerUpPopupUI");
            if (popupType != null)
            {
                var comp = popupGO.AddComponent(popupType);
                var so = new SerializedObject(comp);
                so.FindProperty("_panel").objectReferenceValue = panelGO;
                so.FindProperty("_itemContainer").objectReferenceValue = containerGO.transform;
                so.FindProperty("_itemTemplate").objectReferenceValue = templateGO;
                so.FindProperty("_closeButton").objectReferenceValue = closeBtn;
                so.FindProperty("_overlayButton").objectReferenceValue = overlayBtn;
                so.FindProperty("_titleText").objectReferenceValue = titleTMP;
                so.FindProperty("_caurisBalanceText").objectReferenceValue = caurisTMP;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                Debug.LogWarning("[GameplayUISetupEditor] MidGamePowerUpPopupUI type not found. Add the script first.");
            }

            // Hide ENTIRE popup root
            popupGO.SetActive(false);

            Debug.Log($"[GameplayUISetupEditor] Created premium MidGamePowerUpPopup under {canvasNameContains}");
            return 1;
        }

        /// <summary>
        /// Creates a premium card template for power-up items.
        /// Layout: [RarityBar(5px)] [IconBg > Icon(72px)] [Name+Description(flex)] [BuyButton(90px)]
        /// </summary>
        private static GameObject CreatePopupItemTemplate(Transform parent)
        {
            // ── Card root ──
            var itemGO = new GameObject("ItemTemplate");
            itemGO.transform.SetParent(parent, false);
            var itemRect = itemGO.AddComponent<RectTransform>();
            itemRect.sizeDelta = new Vector2(0, 100);
            var itemLE = itemGO.AddComponent<LayoutElement>();
            itemLE.preferredHeight = 100;
            var itemImg = itemGO.AddComponent<Image>();
            itemImg.color = new Color(0.20f, 0.14f, 0.08f, 0.95f);

            var itemLayout = itemGO.AddComponent<HorizontalLayoutGroup>();
            itemLayout.padding = new RectOffset(8, 12, 8, 8);
            itemLayout.spacing = 10;
            itemLayout.childAlignment = TextAnchor.MiddleLeft;
            itemLayout.childControlHeight = false;
            itemLayout.childControlWidth = false;
            itemLayout.childForceExpandWidth = false;

            // ── Rarity accent bar (left edge) ──
            var barGO = new GameObject("RarityBar");
            barGO.transform.SetParent(itemGO.transform, false);
            barGO.AddComponent<RectTransform>().sizeDelta = new Vector2(5, 84);
            var barLE = barGO.AddComponent<LayoutElement>();
            barLE.preferredWidth = 5;
            barLE.preferredHeight = 84;
            var barImg = barGO.AddComponent<Image>();
            barImg.color = Color.gray;
            barImg.raycastTarget = false;

            // ── Icon container (circle background + icon) ──
            var iconBgGO = new GameObject("IconBg");
            iconBgGO.transform.SetParent(itemGO.transform, false);
            iconBgGO.AddComponent<RectTransform>().sizeDelta = new Vector2(76, 76);
            var iconBgLE = iconBgGO.AddComponent<LayoutElement>();
            iconBgLE.preferredWidth = 76;
            iconBgLE.preferredHeight = 76;
            var iconBgImg = iconBgGO.AddComponent<Image>();
            iconBgImg.color = new Color(0.30f, 0.22f, 0.12f, 1f);

            var iconGO = new GameObject("Icon");
            iconGO.transform.SetParent(iconBgGO.transform, false);
            var iconRect = iconGO.AddComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.08f, 0.08f);
            iconRect.anchorMax = new Vector2(0.92f, 0.92f);
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;
            var iconImg = iconGO.AddComponent<Image>();
            iconImg.color = Color.white;
            iconImg.raycastTarget = false;

            // ── Text column (Name + Description) ──
            var textColGO = new GameObject("TextColumn");
            textColGO.transform.SetParent(itemGO.transform, false);
            textColGO.AddComponent<RectTransform>().sizeDelta = new Vector2(120, 84);
            var textColLE = textColGO.AddComponent<LayoutElement>();
            textColLE.flexibleWidth = 1;
            textColLE.preferredHeight = 84;

            // Name
            var nameGO = new GameObject("Name");
            nameGO.transform.SetParent(textColGO.transform, false);
            var nameRect = nameGO.AddComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0, 0.5f);
            nameRect.anchorMax = new Vector2(1, 1f);
            nameRect.offsetMin = Vector2.zero;
            nameRect.offsetMax = Vector2.zero;
            var nameTMP = nameGO.AddComponent<TextMeshProUGUI>();
            nameTMP.text = "Power-Up";
            nameTMP.fontSize = 24;
            nameTMP.fontStyle = FontStyles.Bold;
            nameTMP.color = Color.white;
            nameTMP.alignment = TextAlignmentOptions.Left;
            nameTMP.enableWordWrapping = true;
            nameTMP.overflowMode = TextOverflowModes.Ellipsis;
            nameTMP.raycastTarget = false;

            // Description
            var descGO = new GameObject("Description");
            descGO.transform.SetParent(textColGO.transform, false);
            var descRect = descGO.AddComponent<RectTransform>();
            descRect.anchorMin = new Vector2(0, 0f);
            descRect.anchorMax = new Vector2(1, 0.5f);
            descRect.offsetMin = Vector2.zero;
            descRect.offsetMax = Vector2.zero;
            var descTMP = descGO.AddComponent<TextMeshProUGUI>();
            descTMP.text = "Description de l'effet";
            descTMP.fontSize = 18;
            descTMP.fontStyle = FontStyles.Italic;
            descTMP.color = new Color(0.75f, 0.70f, 0.60f);
            descTMP.alignment = TextAlignmentOptions.Left;
            descTMP.enableWordWrapping = true;
            descTMP.overflowMode = TextOverflowModes.Ellipsis;
            descTMP.maxVisibleLines = 2;
            descTMP.raycastTarget = false;

            // ── Buy button ──
            var buyGO = new GameObject("BuyButton");
            buyGO.transform.SetParent(itemGO.transform, false);
            buyGO.AddComponent<RectTransform>().sizeDelta = new Vector2(90, 50);
            var buyLE = buyGO.AddComponent<LayoutElement>();
            buyLE.preferredWidth = 90;
            buyLE.preferredHeight = 50;
            var buyImg = buyGO.AddComponent<Image>();
            buyImg.color = new Color(0.2f, 0.65f, 0.15f, 1f);
            var buyBtn = buyGO.AddComponent<Button>();
            buyBtn.targetGraphic = buyImg;

            var buyLabelGO = new GameObject("Label");
            buyLabelGO.transform.SetParent(buyGO.transform, false);
            var buyLabelRect = buyLabelGO.AddComponent<RectTransform>();
            buyLabelRect.anchorMin = Vector2.zero;
            buyLabelRect.anchorMax = Vector2.one;
            buyLabelRect.offsetMin = Vector2.zero;
            buyLabelRect.offsetMax = Vector2.zero;
            var buyLabelTMP = buyLabelGO.AddComponent<TextMeshProUGUI>();
            buyLabelTMP.text = "50c";
            buyLabelTMP.fontSize = 22;
            buyLabelTMP.fontStyle = FontStyles.Bold;
            buyLabelTMP.color = Color.white;
            buyLabelTMP.alignment = TextAlignmentOptions.Center;
            buyLabelTMP.raycastTarget = false;

            // ── Legacy Cost text (hidden, for code compat) ──
            var costGO = new GameObject("Cost");
            costGO.transform.SetParent(itemGO.transform, false);
            costGO.AddComponent<RectTransform>().sizeDelta = new Vector2(0, 0);
            var costLE = costGO.AddComponent<LayoutElement>();
            costLE.ignoreLayout = true;
            var costTMP = costGO.AddComponent<TextMeshProUGUI>();
            costTMP.text = "50c";
            costTMP.fontSize = 1;
            costTMP.color = new Color(1f, 0.85f, 0f);
            costTMP.raycastTarget = false;
            costGO.SetActive(false);

            return itemGO;
        }

    }
}

using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor tool that builds the splash screen UI hierarchy in the active scene.
    ///
    /// Creates Canvas_Splash with the phase-based node tree matching SplashScreenUI:
    ///   Canvas_Splash          (SplashScreenUI + CanvasGroup)
    ///   ├── PhaseStudio        (phase 1 root)
    ///   │   └── StudioLogo     (Image + CanvasGroup)
    ///   ├── PhaseTitle         (phase 2 root)
    ///   │   ├── TitleBackground (full-screen Image)
    ///   │   ├── MamiePortrait  (Image, circular placeholder)
    ///   │   ├── TitleText      (TMP label)
    ///   │   ├── SubtitleText   (TMP label + CanvasGroup)
    ///   │   ├── DecoLeft       (Image placeholder)
    ///   │   └── DecoRight      (Image placeholder)
    ///   ├── PhaseContinue      (phase 3 root)
    ///   │   └── ContinueText   (TMP label + CanvasGroup)
    ///   └── VersionText        (TMP label, bottom-right)
    ///
    /// Menu: Mamie Cuisine / UI / Setup Splash Screen
    /// </summary>
    public static class SplashScreenSetupEditor
    {
        // ── Palette (Ivorian warmth) ─────────────────────────────────────
        private static readonly Color COL_TERRACOTTA = HexColor("#C75B39");
        private static readonly Color COL_GOLD       = HexColor("#FFD700");
        private static readonly Color COL_AMBER      = HexColor("#E8A317");
        private static readonly Color COL_VERSION    = new(1f, 1f, 1f, 0.50f);

        // ── TMP type (reflection to avoid hard assembly dependency) ──────
        private static Type _tmpType;
        private static Type TmpType => _tmpType ??= FindType("TextMeshProUGUI");

        // ── Canvas sorting order ─────────────────────────────────────────
        private const int SPLASH_SORTING_ORDER = 50;

        // ================================================================
        //  MENU ENTRY
        // ================================================================

        [MenuItem("Mamie Cuisine/UI/Setup Splash Screen")]
        public static void SetupSplashScreen()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Erreur",
                    "Quittez le Play Mode avant de lancer cette commande.", "OK");
                return;
            }

            // ── Remove existing canvas to allow clean rebuild ────────────
            var existing = FindInScene("Canvas_Splash");
            if (existing != null)
            {
                bool confirm = EditorUtility.DisplayDialog(
                    "Canvas_Splash existe deja",
                    "Un Canvas_Splash existe dans la scene.\n\nVoulez-vous le remplacer ?",
                    "Remplacer", "Annuler");
                if (!confirm) return;
                Undo.DestroyObjectImmediate(existing);
            }

            // ── Build hierarchy ──────────────────────────────────────────
            var canvasGO = BuildRootCanvas();
            var canvasCG = canvasGO.GetComponent<CanvasGroup>();

            // Global background — always visible, behind all phases
            var globalBg = BuildGlobalBackground(canvasGO.transform);

            // Phase 1 — Studio Logo
            var phaseStudioGO = BuildPhaseStudio(canvasGO.transform,
                out var studioLogoImg, out var studioLogoCG);

            // Phase 2 — Title Screen
            var phaseTitleGO = BuildPhaseTitle(canvasGO.transform,
                out var titleLabelGO, out var titleRT,
                out var subtitleLabelGO, out var subtitleRT, out var subtitleCG,
                out var portraitImg, out var decoLeftImg, out var decoRightImg,
                out var ingredientImages);

            // Phase 3 — Continue Prompt
            var phaseContinueGO = BuildPhaseContinue(canvasGO.transform,
                out var continueLabelGO, out var continueCG);

            // Version text (decorative, not wired to SplashScreenUI)
            BuildVersionText(canvasGO.transform);

            // ── Add SplashScreenUI component ─────────────────────────────
            var splashType = FindType("SplashScreenUI");
            if (splashType == null)
            {
                Debug.LogError("[SplashScreenSetup] SplashScreenUI script not found. " +
                    "Ensure Assets/_Project/Scripts/UI/SplashScreenUI.cs compiles.");
                EditorSceneManager.MarkSceneDirty(
                    UnityEngine.SceneManagement.SceneManager.GetActiveScene());
                return;
            }

            var splashComp = canvasGO.AddComponent(splashType);
            var so = new SerializedObject(splashComp);

            // ── Wire all SerializeField references ───────────────────────
            // Master
            WireField(so, "_masterCG", canvasCG);

            // Phase 1
            WireField(so, "_phaseStudioRoot", phaseStudioGO);
            WireField(so, "_studioLogoImage", studioLogoImg);
            WireField(so, "_studioLogoCG", studioLogoCG);

            // Phase 2
            WireField(so, "_phaseTitleRoot", phaseTitleGO);
            WireField(so, "_titleLabel", GetTmpOrText(titleLabelGO));
            WireField(so, "_titleRT", titleRT);
            WireField(so, "_subtitleLabel", GetTmpOrText(subtitleLabelGO));
            WireField(so, "_subtitleRT", subtitleRT);
            WireField(so, "_subtitleCG", subtitleCG);
            WireField(so, "_mamiePortraitImage", portraitImg);
            WireField(so, "_decoLeftImage", decoLeftImg);
            WireField(so, "_decoRightImage", decoRightImg);

            // Ingredients array
            var ingredientProp = so.FindProperty("_ingredientImages");
            if (ingredientProp != null)
            {
                ingredientProp.arraySize = ingredientImages.Length;
                for (int i = 0; i < ingredientImages.Length; i++)
                {
                    ingredientProp.GetArrayElementAtIndex(i).objectReferenceValue = ingredientImages[i];
                }
            }

            // Phase 3
            WireField(so, "_phaseContinueRoot", phaseContinueGO);
            WireField(so, "_continueLabel", GetTmpOrText(continueLabelGO));
            WireField(so, "_continueCG", continueCG);

            // Callback — find MainMenuSceneController (primary) or LevelFlowManager (fallback)
            GameObject callbackGO = null;
            foreach (var mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string typeName = mb.GetType().Name;
                if (typeName == "MainMenuSceneController")
                {
                    callbackGO = mb.gameObject;
                    break;
                }
                if (typeName == "LevelFlowManager" && callbackGO == null)
                {
                    callbackGO = mb.gameObject;
                }
            }

            if (callbackGO != null)
            {
                WireField(so, "_callbackTarget", callbackGO);
                Debug.Log($"[SplashScreenSetup] Callback target wired to {callbackGO.name}.");

                // Also wire MainMenuSceneController._splashScreenObject → Canvas_Splash
                var mmsType = FindType("MainMenuSceneController");
                if (mmsType != null)
                {
                    var mmsComp = callbackGO.GetComponent(mmsType);
                    if (mmsComp != null)
                    {
                        var mmsSO = new SerializedObject(mmsComp);
                        var splashProp = mmsSO.FindProperty("_splashScreenObject");
                        if (splashProp != null)
                        {
                            splashProp.objectReferenceValue = canvasGO;
                            mmsSO.ApplyModifiedProperties();
                            Debug.Log("[SplashScreenSetup] MainMenuSceneController._splashScreenObject wired.");
                        }
                    }
                }
            }
            else
            {
                Debug.LogWarning("[SplashScreenSetup] Neither MainMenuSceneController nor LevelFlowManager " +
                    "found in scene. Wire _callbackTarget manually on SplashScreenUI.");
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(splashComp);

            // ── Mark scene dirty ─────────────────────────────────────────
            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            EditorUtility.DisplayDialog("Splash Screen Setup Complete",
                "Canvas_Splash cree avec la hierarchie complete :\n\n" +
                "  Canvas_Splash\n" +
                "  +-- PhaseStudio\n" +
                "  |   +-- StudioLogo\n" +
                "  +-- PhaseTitle\n" +
                "  |   +-- TitleBackground\n" +
                "  |   +-- MamiePortrait\n" +
                "  |   +-- TitleText\n" +
                "  |   +-- SubtitleText\n" +
                "  |   +-- DecoLeft\n" +
                "  |   +-- DecoRight\n" +
                "  |   +-- Ingredient_* (x8)\n" +
                "  +-- PhaseContinue\n" +
                "  |   +-- ContinueText\n" +
                "  +-- VersionText\n\n" +
                "SplashScreenUI wire avec tous les champs.\n" +
                "Sauvegardez la scene (Ctrl+S).",
                "OK");
        }

        // ================================================================
        //  ROOT CANVAS
        // ================================================================

        private static GameObject BuildRootCanvas()
        {
            var go = new GameObject("Canvas_Splash");
            Undo.RegisterCreatedObjectUndo(go, "Create Canvas_Splash");

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SPLASH_SORTING_ORDER;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();

            var cg = go.AddComponent<CanvasGroup>();
            cg.alpha = 0f;

            return go;
        }

        // ================================================================
        //  GLOBAL BACKGROUND (always visible, behind all phases)
        // ================================================================

        private static GameObject BuildGlobalBackground(Transform parent)
        {
            var go = MakeFullScreenRect("Background", parent);
            var img = go.AddComponent<Image>();
            img.color = COL_TERRACOTTA;
            img.raycastTarget = false;
            return go;
        }

        // ================================================================
        //  PHASE 1 — STUDIO LOGO
        // ================================================================

        private static GameObject BuildPhaseStudio(Transform parent,
            out Image logoImage, out CanvasGroup logoCG)
        {
            // Phase root
            var phaseGO = new GameObject("PhaseStudio");
            phaseGO.transform.SetParent(parent, false);
            var phaseRect = phaseGO.AddComponent<RectTransform>();
            StretchFull(phaseRect);

            // Studio logo (centered, with CanvasGroup for fade)
            var logoGO = new GameObject("StudioLogo");
            logoGO.transform.SetParent(phaseGO.transform, false);

            var logoRect = logoGO.AddComponent<RectTransform>();
            logoRect.anchorMin = new Vector2(0.5f, 0.5f);
            logoRect.anchorMax = new Vector2(0.5f, 0.5f);
            logoRect.pivot = new Vector2(0.5f, 0.5f);
            logoRect.anchoredPosition = Vector2.zero;
            logoRect.sizeDelta = new Vector2(300f, 300f);

            logoImage = logoGO.AddComponent<Image>();
            logoImage.color = Color.white;
            logoImage.raycastTarget = false;
            logoImage.preserveAspect = true;

            // Auto-assign StudioLogo sprite — force Sprite import if needed
            const string logoPath = "Assets/_Project/Sprites/UI/StudioLogo.png";
            var logoImporter = AssetImporter.GetAtPath(logoPath) as TextureImporter;
            if (logoImporter != null && logoImporter.textureType != TextureImporterType.Sprite)
            {
                logoImporter.textureType = TextureImporterType.Sprite;
                logoImporter.spriteImportMode = SpriteImportMode.Single;
                logoImporter.alphaIsTransparency = true;
                logoImporter.SaveAndReimport();
            }

            var logoSprite = AssetDatabase.LoadAssetAtPath<Sprite>(logoPath);
            if (logoSprite != null)
            {
                logoImage.sprite = logoSprite;
                Debug.Log("[SplashScreenSetup] StudioLogo sprite assigned automatically.");
            }
            else
            {
                Debug.LogWarning("[SplashScreenSetup] StudioLogo.png not found at " +
                    logoPath + " — assign manually.");
            }

            logoCG = logoGO.AddComponent<CanvasGroup>();
            logoCG.alpha = 0f;
            logoCG.blocksRaycasts = false;

            return phaseGO;
        }

        // ================================================================
        //  PHASE 2 — TITLE SCREEN
        // ================================================================

        private static GameObject BuildPhaseTitle(Transform parent,
            out GameObject titleLabelGO, out RectTransform titleRT,
            out GameObject subtitleLabelGO, out RectTransform subtitleRT, out CanvasGroup subtitleCG,
            out Image portraitImage, out Image decoLeftImage, out Image decoRightImage,
            out Image[] ingredientImages)
        {
            // Phase root
            var phaseGO = new GameObject("PhaseTitle");
            phaseGO.transform.SetParent(parent, false);
            var phaseRect = phaseGO.AddComponent<RectTransform>();
            StretchFull(phaseRect);

            // Mamie portrait (hidden — GameLogo already contains Mamie)
            var portraitGO = new GameObject("MamiePortrait");
            portraitGO.transform.SetParent(phaseGO.transform, false);
            var portraitRect = portraitGO.AddComponent<RectTransform>();
            portraitRect.anchorMin = new Vector2(0.5f, 0.5f);
            portraitRect.anchorMax = new Vector2(0.5f, 0.5f);
            portraitRect.pivot = new Vector2(0.5f, 0.5f);
            portraitRect.anchoredPosition = new Vector2(0f, 250f);
            portraitRect.sizeDelta = Vector2.zero;
            portraitImage = portraitGO.AddComponent<Image>();
            portraitImage.color = new Color(1f, 1f, 1f, 0f);
            portraitImage.raycastTarget = false;

            // Title — GameLogo image instead of text
            titleLabelGO = new GameObject("TitleText");
            titleLabelGO.transform.SetParent(phaseGO.transform, false);
            titleRT = titleLabelGO.AddComponent<RectTransform>();
            titleRT.anchorMin = new Vector2(0.5f, 0.5f);
            titleRT.anchorMax = new Vector2(0.5f, 0.5f);
            titleRT.pivot = new Vector2(0.5f, 0.5f);
            titleRT.anchoredPosition = new Vector2(0f, 50f);
            titleRT.sizeDelta = new Vector2(900f, 500f);

            var titleImg = titleLabelGO.AddComponent<Image>();
            titleImg.raycastTarget = false;
            titleImg.preserveAspect = true;

            const string gameLogoPath = "Assets/_Project/Sprites/UI/GameLogo.png";
            var gameLogoImporter = AssetImporter.GetAtPath(gameLogoPath) as TextureImporter;
            if (gameLogoImporter != null && gameLogoImporter.textureType != TextureImporterType.Sprite)
            {
                gameLogoImporter.textureType = TextureImporterType.Sprite;
                gameLogoImporter.spriteImportMode = SpriteImportMode.Single;
                gameLogoImporter.alphaIsTransparency = true;
                gameLogoImporter.SaveAndReimport();
            }
            var gameLogoSprite = AssetDatabase.LoadAssetAtPath<Sprite>(gameLogoPath);
            if (gameLogoSprite != null)
            {
                titleImg.sprite = gameLogoSprite;
                Debug.Log("[SplashScreenSetup] GameLogo sprite assigned to TitleText.");
            }
            else
            {
                Debug.LogWarning("[SplashScreenSetup] GameLogo.png not found at " + gameLogoPath);
            }

            // Subtitle text (with CanvasGroup for fade)
            subtitleLabelGO = MakeTmpLabel("SubtitleText", phaseGO.transform,
                "Les saveurs de C\u00f4te d\u2019Ivoire", 36, COL_GOLD, TextAnchor.MiddleCenter);
            subtitleRT = subtitleLabelGO.GetComponent<RectTransform>();
            subtitleRT.anchorMin = new Vector2(0.5f, 0.5f);
            subtitleRT.anchorMax = new Vector2(0.5f, 0.5f);
            subtitleRT.pivot = new Vector2(0.5f, 0.5f);
            subtitleRT.anchoredPosition = new Vector2(0f, -40f);
            subtitleRT.sizeDelta = new Vector2(1000f, 60f);
            subtitleCG = subtitleLabelGO.AddComponent<CanvasGroup>();
            subtitleCG.alpha = 0f;

            // Left decorative icon (hidden — replaced by ingredient icons)
            var leftGO = new GameObject("DecoLeft");
            leftGO.transform.SetParent(phaseGO.transform, false);
            var leftRect = leftGO.AddComponent<RectTransform>();
            leftRect.anchorMin = new Vector2(0.5f, 0.5f);
            leftRect.anchorMax = new Vector2(0.5f, 0.5f);
            leftRect.pivot = new Vector2(0.5f, 0.5f);
            leftRect.anchoredPosition = new Vector2(-420f, 50f);
            leftRect.sizeDelta = Vector2.zero;
            decoLeftImage = leftGO.AddComponent<Image>();
            decoLeftImage.color = new Color(1f, 1f, 1f, 0f);
            decoLeftImage.raycastTarget = false;

            // Right decorative icon (hidden — replaced by ingredient icons)
            var rightGO = new GameObject("DecoRight");
            rightGO.transform.SetParent(phaseGO.transform, false);
            var rightRect = rightGO.AddComponent<RectTransform>();
            rightRect.anchorMin = new Vector2(0.5f, 0.5f);
            rightRect.anchorMax = new Vector2(0.5f, 0.5f);
            rightRect.pivot = new Vector2(0.5f, 0.5f);
            rightRect.anchoredPosition = new Vector2(420f, 50f);
            rightRect.sizeDelta = Vector2.zero;
            decoRightImage = rightGO.AddComponent<Image>();
            decoRightImage.color = new Color(1f, 1f, 1f, 0f);
            decoRightImage.raycastTarget = false;

            // ── Ingredient icons scattered around the title ──────────────
            var ingredientNames = new[]
            {
                "Poisson", "Tomate", "BananePlantain", "Attieke",
                "Poulet", "Aubergine", "Riz", "Gombo"
            };

            // Positions arranged in a rough ring around center, avoiding
            // overlap with title text (~y=50) and subtitle (~y=-40).
            var ingredientPositions = new Vector2[]
            {
                new(-380f,  350f),   // top-left
                new(-150f,  420f),   // top center-left
                new( 150f,  420f),   // top center-right
                new( 380f,  350f),   // top-right
                new(-400f, -200f),   // bottom-left
                new(-160f, -300f),   // bottom center-left
                new( 160f, -300f),   // bottom center-right
                new( 400f, -200f),   // bottom-right
            };

            // Slight rotation per icon for visual dynamism (degrees).
            var ingredientRotations = new float[]
            {
                -15f, 10f, -8f, 12f, 8f, -12f, 15f, -10f
            };

            ingredientImages = new Image[ingredientNames.Length];

            for (int i = 0; i < ingredientNames.Length; i++)
            {
                string goName = $"Ingredient_{ingredientNames[i]}";
                var ingGO = new GameObject(goName);
                ingGO.transform.SetParent(phaseGO.transform, false);

                var ingRect = ingGO.AddComponent<RectTransform>();
                ingRect.anchorMin = new Vector2(0.5f, 0.5f);
                ingRect.anchorMax = new Vector2(0.5f, 0.5f);
                ingRect.pivot = new Vector2(0.5f, 0.5f);
                ingRect.anchoredPosition = ingredientPositions[i];
                ingRect.sizeDelta = new Vector2(100f, 100f);
                ingRect.localRotation = Quaternion.Euler(0f, 0f, ingredientRotations[i]);

                var ingImg = ingGO.AddComponent<Image>();
                ingImg.color = Color.white;
                ingImg.raycastTarget = false;
                ingImg.preserveAspect = true;

                // Try to load Raw sprite
                string spritePath =
                    $"Assets/_Project/Sprites/Tiles/Ingredients/Raw/Ingredient_{ingredientNames[i]}_Raw.png";
                var importer = AssetImporter.GetAtPath(spritePath) as TextureImporter;
                if (importer != null && importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.SaveAndReimport();
                }

                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                if (sprite != null)
                {
                    ingImg.sprite = sprite;
                }
                else
                {
                    Debug.LogWarning($"[SplashScreenSetup] Sprite not found: {spritePath}");
                }

                ingredientImages[i] = ingImg;
            }

            return phaseGO;
        }

        // ================================================================
        //  PHASE 3 — CONTINUE PROMPT
        // ================================================================

        private static GameObject BuildPhaseContinue(Transform parent,
            out GameObject continueLabelGO, out CanvasGroup continueCG)
        {
            // Phase root
            var phaseGO = new GameObject("PhaseContinue");
            phaseGO.transform.SetParent(parent, false);
            var phaseRect = phaseGO.AddComponent<RectTransform>();
            StretchFull(phaseRect);

            // "Touchez pour continuer" text with CanvasGroup for blink
            continueLabelGO = MakeTmpLabel("ContinueText", phaseGO.transform,
                "Touchez pour continuer", 40, Color.white, TextAnchor.MiddleCenter);
            var contRect = continueLabelGO.GetComponent<RectTransform>();
            contRect.anchorMin = new Vector2(0f, 0.18f);
            contRect.anchorMax = new Vector2(1f, 0.26f);
            contRect.offsetMin = Vector2.zero;
            contRect.offsetMax = Vector2.zero;

            continueCG = continueLabelGO.AddComponent<CanvasGroup>();
            continueCG.alpha = 0f;

            return phaseGO;
        }

        // ================================================================
        //  VERSION TEXT (decorative, not wired)
        // ================================================================

        private static void BuildVersionText(Transform parent)
        {
            var go = MakeTmpLabel("VersionText", parent,
                "v0.1", 24, COL_VERSION, TextAnchor.LowerRight);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = new Vector2(-20f, 20f);
            rect.sizeDelta = new Vector2(200f, 40f);
        }

        // ================================================================
        //  UI FACTORY HELPERS
        // ================================================================

        private static GameObject MakeFullScreenRect(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            StretchFull(rect);
            return go;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static GameObject MakeTmpLabel(
            string name, Transform parent,
            string defaultText, int fontSize,
            Color color, TextAnchor alignment)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();

            if (TmpType != null)
            {
                var comp = go.AddComponent(TmpType);
                SetProp(comp, "text", defaultText);
                SetProp(comp, "fontSize", (float)fontSize);
                SetProp(comp, "color", color);
                SetProp(comp, "raycastTarget", false);
                SetTmpAlignment(comp, alignment);
            }
            else
            {
                var text = go.AddComponent<Text>();
                text.text = defaultText;
                text.fontSize = fontSize;
                text.color = color;
                text.alignment = alignment;
                text.raycastTarget = false;
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                          ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
            }

            return go;
        }

        // ================================================================
        //  REFLECTION HELPERS FOR TMP
        // ================================================================

        private static UnityEngine.Object GetTmpOrText(GameObject go)
        {
            if (go == null) return null;
            if (TmpType != null)
            {
                var tmp = go.GetComponent(TmpType);
                if (tmp != null) return tmp;
            }
            return go.GetComponent<Text>();
        }

        private static void SetTmpFontStyle(GameObject go, FontStyle style)
        {
            if (go == null || TmpType == null) return;
            var comp = go.GetComponent(TmpType);
            if (comp == null) return;
            try
            {
                var prop = TmpType.GetProperty("fontStyle");
                if (prop != null)
                    prop.SetValue(comp, (int)style);
            }
            catch { /* TMP FontStyles enum mismatch */ }
        }

        private static void SetTmpAlignment(Component comp, TextAnchor anchor)
        {
            if (comp == null) return;
            try
            {
                // TMPro.TextAlignmentOptions bitmask:
                // Horizontal: Left=1, Center=2, Right=4
                // Vertical:   Top=256, Middle=512, Bottom=1024
                int tmpAlign = anchor switch
                {
                    TextAnchor.UpperLeft    => 257,  // 256 + 1
                    TextAnchor.UpperCenter  => 258,  // 256 + 2
                    TextAnchor.UpperRight   => 260,  // 256 + 4
                    TextAnchor.MiddleLeft   => 513,  // 512 + 1
                    TextAnchor.MiddleCenter => 514,  // 512 + 2
                    TextAnchor.MiddleRight  => 516,  // 512 + 4
                    TextAnchor.LowerLeft    => 1025, // 1024 + 1
                    TextAnchor.LowerCenter  => 1026, // 1024 + 2
                    TextAnchor.LowerRight   => 1028, // 1024 + 4
                    _                       => 514
                };
                var prop = TmpType.GetProperty("alignment");
                if (prop != null)
                    prop.SetValue(comp, tmpAlign);
            }
            catch { /* TMP alignment mismatch */ }
        }

        private static void SetProp(object target, string propName, object value)
        {
            try
            {
                var prop = target.GetType().GetProperty(propName);
                prop?.SetValue(target, value);
            }
            catch { /* Ignore reflection failures */ }
        }

        // ================================================================
        //  WIRING + SCENE UTILS
        // ================================================================

        private static void WireField(SerializedObject so, string fieldName, UnityEngine.Object obj)
        {
            if (obj == null)
            {
                Debug.LogWarning($"[SplashScreenSetup] Cannot wire '{fieldName}': source object is null.");
                return;
            }
            var prop = so.FindProperty(fieldName);
            if (prop != null)
                prop.objectReferenceValue = obj;
            else
                Debug.LogWarning($"[SplashScreenSetup] Field '{fieldName}' not found on " +
                    $"{so.targetObject.GetType().Name}. Check SplashScreenUI serialized fields.");
        }

        // GameObject overload for phase roots
        private static void WireField(SerializedObject so, string fieldName, GameObject obj)
        {
            if (obj == null)
            {
                Debug.LogWarning($"[SplashScreenSetup] Cannot wire '{fieldName}': source object is null.");
                return;
            }
            var prop = so.FindProperty(fieldName);
            if (prop != null)
                prop.objectReferenceValue = obj;
            else
                Debug.LogWarning($"[SplashScreenSetup] Field '{fieldName}' not found on " +
                    $"{so.targetObject.GetType().Name}. Check SplashScreenUI serialized fields.");
        }

        private static GameObject FindInScene(string goName)
        {
            var go = GameObject.Find(goName);
            if (go != null) return go;
            var all = Resources.FindObjectsOfTypeAll<GameObject>();
            return Array.Find(all, g => g.name == goName && g.scene.IsValid());
        }

        private static Type FindType(string typeName) =>
            AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a =>
                {
                    try { return a.GetTypes(); }
                    catch { return Type.EmptyTypes; }
                })
                .FirstOrDefault(t =>
                    t.Name == typeName && typeof(Component).IsAssignableFrom(t));

        private static Color HexColor(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var color);
            return color;
        }
    }
}

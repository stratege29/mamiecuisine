using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Wires the title screen assets (logo, play button, sound icon, Mamie character)
    /// into the SplashScreenUI and MainMenuUI components in the LevelPlay scene.
    ///
    /// Menu: Mamie Cuisine / Title Screen / Wire Title Screen Assets
    ///       Mamie Cuisine / Title Screen / Wire Splash Screen Only
    ///       Mamie Cuisine / Title Screen / Wire Main Menu Only
    ///
    /// Expected assets in Assets/_Project/Sprites/UI/:
    ///   GameLogo.png                     — Logo "MAMIE CUISINE" avec Mamie (pour SplashScreen titre)
    ///   ButtonPlay.png                   — Bouton PLAY doré style bois
    ///   UIIcons_Settings_Sound_Info.png  — Icônes UI (à découper en Multiple sprite)
    ///   MamieCharacter.png              — Personnage Mamie full body
    /// </summary>
    public static class TitleScreenWiringEditor
    {
        // ── Sprite asset names ──────────────────────────────────────────
        private const string LOGO_NAME = "GameLogo";
        private const string BUTTON_PLAY_NAME = "ButtonPlay";
        private const string MAMIE_CHARACTER_NAME = "MamieCharacter";
        private const string UI_ICONS_NAME = "UIIcons_Settings_Sound_Info";

        // ── Ingredient sprites for deco (SplashScreen left/right) ───────
        private static readonly string[] DECO_INGREDIENT_NAMES = new[]
        {
            "Ingredient_Tomate_Raw",
            "Ingredient_Piment_Raw",
            "Ingredient_Oignon_Raw",
            "Ingredient_Banane_Plantain_Raw",
            "Ingredient_Poulet_Raw",
            "Ingredient_Poisson_Raw",
        };

        // ── TMP via reflection ──────────────────────────────────────────
        private static Type _tmpType;
        private static Type TmpType => _tmpType ??= FindType("TextMeshProUGUI");

        // =================================================================
        //  MENU ENTRIES
        // =================================================================

        [MenuItem("Mamie Cuisine/Title Screen/Wire All Title Screen Assets")]
        public static void WireAll()
        {
            if (PlayModeGuard()) return;

            int wired = 0;
            wired += WireSplashScreenInternal();
            wired += WireMainMenuInternal();

            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            string missing = CheckMissingAssets();

            EditorUtility.DisplayDialog("Title Screen Wiring",
                $"{wired} references wired.\n\n" +
                (string.IsNullOrEmpty(missing)
                    ? "Tous les assets trouves!"
                    : $"Assets manquants:\n{missing}") +
                "\n\nSauvegardez la scene (Ctrl+S).", "OK");
        }

        [MenuItem("Mamie Cuisine/Title Screen/Wire Splash Screen Only")]
        public static void WireSplashOnly()
        {
            if (PlayModeGuard()) return;

            int wired = WireSplashScreenInternal();

            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            EditorUtility.DisplayDialog("Splash Screen Wiring",
                $"{wired} references wired on SplashScreenUI.\n\nSauvegardez la scene (Ctrl+S).", "OK");
        }

        [MenuItem("Mamie Cuisine/Title Screen/Wire Main Menu Only")]
        public static void WireMainMenuOnly()
        {
            if (PlayModeGuard()) return;

            int wired = WireMainMenuInternal();

            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            EditorUtility.DisplayDialog("Main Menu Wiring",
                $"{wired} references wired on MainMenuUI.\n\nSauvegardez la scene (Ctrl+S).", "OK");
        }

        [MenuItem("Mamie Cuisine/Title Screen/Set Import Settings for Title Assets")]
        public static void SetImportSettings()
        {
            if (PlayModeGuard()) return;

            int updated = 0;

            // Single sprites
            string[] singleSprites = { LOGO_NAME, BUTTON_PLAY_NAME, MAMIE_CHARACTER_NAME };
            foreach (var name in singleSprites)
            {
                if (SetSpriteImportSettings(name, SpriteImportMode.Single))
                    updated++;
            }

            // Multiple sprite (icons sheet)
            if (SetSpriteImportSettings(UI_ICONS_NAME, SpriteImportMode.Multiple))
                updated++;

            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog("Import Settings",
                $"{updated} assets mis a jour en Sprite (2D and UI).\n\n" +
                "Pour UIIcons_Settings_Sound_Info:\n" +
                "  1. Selectionnez-le dans le Project\n" +
                "  2. Sprite Mode = Multiple\n" +
                "  3. Ouvrez Sprite Editor\n" +
                "  4. Slice > Automatic\n" +
                "  5. Apply", "OK");
        }

        // =================================================================
        //  SPLASH SCREEN WIRING
        // =================================================================

        private static int WireSplashScreenInternal()
        {
            int wired = 0;

            var splashType = FindType("SplashScreenUI");
            if (splashType == null)
            {
                Debug.LogError("[TitleWiring] SplashScreenUI type not found! Check compilation.");
                return 0;
            }

            var splash = UnityEngine.Object.FindAnyObjectByType(
                splashType, FindObjectsInactive.Include) as MonoBehaviour;
            if (splash == null)
            {
                Debug.LogError("[TitleWiring] SplashScreenUI not found in scene. " +
                               "Make sure LevelPlay scene is open.");
                return 0;
            }

            var so = new SerializedObject(splash);
            var root = splash.gameObject;

            // ── Master CanvasGroup ──
            var masterCG = root.GetComponent<CanvasGroup>();
            if (masterCG == null) masterCG = root.AddComponent<CanvasGroup>();
            wired += WireIfNull(so, "_masterCG", masterCG);

            // ── Phase 1: Studio Logo ──
            var phaseStudio = FindChild(root.transform, "PhaseStudio");
            wired += WireIfNull(so, "_phaseStudioRoot", phaseStudio);

            if (phaseStudio != null)
            {
                var studioLogo = FindChild(phaseStudio.transform, "StudioLogo");
                if (studioLogo != null)
                {
                    wired += WireIfNull(so, "_studioLogoImage", studioLogo.GetComponent<Image>());

                    var logoCG = studioLogo.GetComponent<CanvasGroup>();
                    if (logoCG == null) logoCG = studioLogo.AddComponent<CanvasGroup>();
                    wired += WireIfNull(so, "_studioLogoCG", logoCG);
                }
            }

            // ── Phase 2: Title ──
            var phaseTitle = FindChild(root.transform, "PhaseTitle");
            wired += WireIfNull(so, "_phaseTitleRoot", phaseTitle);

            if (phaseTitle != null)
            {
                // ── LOGO IMAGE ──
                // The GameLogo.png contains EVERYTHING (text + Mamie + marmite)
                // so we need an Image object, not TMP text.
                // Strategy: hide TitleText (TMP), create/reuse a LogoImage with the sprite,
                // and wire _titleRT to LogoImage so it gets the scale-punch animation.

                var logoSprite = LoadSprite(LOGO_NAME);

                // Hide the TMP TitleText — we don't need text anymore
                var titleGO = FindChild(phaseTitle.transform, "TitleText");
                if (titleGO != null)
                {
                    // Keep the GO but disable the TMP component so it doesn't render
                    var tmpComp = GetTmpOrComponent(titleGO);
                    if (tmpComp != null)
                    {
                        var tmpBehaviour = tmpComp as Behaviour;
                        if (tmpBehaviour != null)
                            tmpBehaviour.enabled = false;
                    }
                    // Wire _titleLabel to the TMP (SplashScreenUI expects it, even if disabled)
                    wired += WireIfNull(so, "_titleLabel", tmpComp);
                }

                // Create or find LogoImage object
                var logoGO = FindChild(phaseTitle.transform, "LogoImage");
                if (logoGO == null && logoSprite != null)
                {
                    logoGO = new GameObject("LogoImage");
                    logoGO.transform.SetParent(phaseTitle.transform, false);
                    // Place it as first sibling so it renders behind subtitle
                    logoGO.transform.SetAsFirstSibling();

                    var logoRect = logoGO.AddComponent<RectTransform>();
                    // Centered, large enough to display the logo prominently
                    logoRect.anchorMin = new Vector2(0.5f, 0.5f);
                    logoRect.anchorMax = new Vector2(0.5f, 0.5f);
                    logoRect.anchoredPosition = new Vector2(0, 100f); // slightly above center
                    logoRect.sizeDelta = new Vector2(900f, 500f); // wide to fit text+marmite

                    var logoImage = logoGO.AddComponent<Image>();
                    logoImage.sprite = logoSprite;
                    logoImage.preserveAspect = true;
                    logoImage.raycastTarget = false;
                    logoImage.color = Color.white;

                    Undo.RegisterCreatedObjectUndo(logoGO, "Create LogoImage");
                    Debug.Log("[TitleWiring] Created LogoImage with GameLogo sprite (900x500).");
                    wired++;
                }
                else if (logoGO != null && logoSprite != null)
                {
                    // Update existing LogoImage
                    var logoImage = logoGO.GetComponent<Image>();
                    if (logoImage == null) logoImage = logoGO.AddComponent<Image>();
                    logoImage.sprite = logoSprite;
                    logoImage.preserveAspect = true;
                    logoImage.raycastTarget = false;
                    EditorUtility.SetDirty(logoImage);
                    Debug.Log("[TitleWiring] Updated existing LogoImage with GameLogo sprite.");
                    wired++;
                }

                // Wire _titleRT to LogoImage so it gets the scale-punch animation
                if (logoGO != null)
                {
                    wired += WireIfNull(so, "_titleRT", logoGO.GetComponent<RectTransform>());
                }

                // ── SUBTITLE ──
                var subtitleGO = FindChild(phaseTitle.transform, "SubtitleText");
                if (subtitleGO != null)
                {
                    wired += WireIfNull(so, "_subtitleLabel", GetTmpOrComponent(subtitleGO));
                    wired += WireIfNull(so, "_subtitleRT", subtitleGO.GetComponent<RectTransform>());

                    var subtitleCG = subtitleGO.GetComponent<CanvasGroup>();
                    if (subtitleCG == null) subtitleCG = subtitleGO.AddComponent<CanvasGroup>();
                    wired += WireIfNull(so, "_subtitleCG", subtitleCG);

                    // Hide subtitle text too — the logo already says "MAMIE CUISINE"
                    // and has the tagline baked in
                    var subTmp = GetTmpOrComponent(subtitleGO) as Behaviour;
                    if (subTmp != null)
                        subTmp.enabled = false;
                    Debug.Log("[TitleWiring] SubtitleText disabled (logo includes tagline).");
                }

                // ── MAMIE PORTRAIT ──
                // The logo already contains Mamie, so hide the separate portrait
                // but still wire it for the pop-in animation (scale 0→1 does nothing if hidden)
                var mamiePortrait = FindChild(phaseTitle.transform, "MamiePortrait");
                if (mamiePortrait != null)
                {
                    var portraitImage = mamiePortrait.GetComponent<Image>();
                    if (portraitImage == null) portraitImage = mamiePortrait.AddComponent<Image>();
                    wired += WireIfNull(so, "_mamiePortraitImage", portraitImage);

                    // Hide it — Mamie is already in the logo
                    mamiePortrait.SetActive(false);
                    Debug.Log("[TitleWiring] MamiePortrait hidden (Mamie is in the logo).");
                }

                // ── DECO ICONS — ingredient sprites ──
                var decoLeft = FindChild(phaseTitle.transform, "DecoLeft");
                if (decoLeft != null)
                {
                    var decoLeftImage = decoLeft.GetComponent<Image>();
                    if (decoLeftImage == null) decoLeftImage = decoLeft.AddComponent<Image>();
                    wired += WireIfNull(so, "_decoLeftImage", decoLeftImage);

                    var leftSprite = FindIngredientSprite(0);
                    if (leftSprite != null)
                    {
                        decoLeftImage.sprite = leftSprite;
                        decoLeftImage.preserveAspect = true;
                        EditorUtility.SetDirty(decoLeftImage);
                        Debug.Log($"[TitleWiring] DecoLeft sprite: {leftSprite.name}");
                    }
                }

                var decoRight = FindChild(phaseTitle.transform, "DecoRight");
                if (decoRight != null)
                {
                    var decoRightImage = decoRight.GetComponent<Image>();
                    if (decoRightImage == null) decoRightImage = decoRight.AddComponent<Image>();
                    wired += WireIfNull(so, "_decoRightImage", decoRightImage);

                    var rightSprite = FindIngredientSprite(1);
                    if (rightSprite != null)
                    {
                        decoRightImage.sprite = rightSprite;
                        decoRightImage.preserveAspect = true;
                        EditorUtility.SetDirty(decoRightImage);
                        Debug.Log($"[TitleWiring] DecoRight sprite: {rightSprite.name}");
                    }
                }
            }

            // ── Phase 3: Continue ──
            var phaseContinue = FindChild(root.transform, "PhaseContinue");
            wired += WireIfNull(so, "_phaseContinueRoot", phaseContinue);

            if (phaseContinue != null)
            {
                var continueText = FindChild(phaseContinue.transform, "ContinueText");
                if (continueText != null)
                {
                    wired += WireIfNull(so, "_continueLabel", GetTmpOrComponent(continueText));

                    var continueCG = continueText.GetComponent<CanvasGroup>();
                    if (continueCG == null) continueCG = continueText.AddComponent<CanvasGroup>();
                    wired += WireIfNull(so, "_continueCG", continueCG);
                }
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(splash);

            Debug.Log($"[TitleWiring] SplashScreenUI wired: {wired} references.");
            return wired;
        }

        // =================================================================
        //  MAIN MENU WIRING
        // =================================================================

        private static int WireMainMenuInternal()
        {
            int wired = 0;

            var menuType = FindType("MainMenuUI");
            if (menuType == null)
            {
                Debug.LogError("[TitleWiring] MainMenuUI type not found! Check compilation.");
                return 0;
            }

            var menu = UnityEngine.Object.FindAnyObjectByType(
                menuType, FindObjectsInactive.Include) as MonoBehaviour;
            if (menu == null)
            {
                Debug.LogError("[TitleWiring] MainMenuUI not found in scene. " +
                               "Make sure LevelPlay scene is open.");
                return 0;
            }

            var so = new SerializedObject(menu);
            var root = menu.gameObject;

            // ── Logo Image ──
            var logoSprite = LoadSprite(LOGO_NAME);
            if (logoSprite != null)
            {
                // Find or create a logo Image child
                var logoTransform = FindChildRecursive(root.transform, "LogoImage")
                    ?? FindChildRecursive(root.transform, "Logo")
                    ?? FindChildRecursive(root.transform, "GameLogo");

                if (logoTransform != null)
                {
                    var logoImage = logoTransform.GetComponent<Image>();
                    if (logoImage != null)
                    {
                        logoImage.sprite = logoSprite;
                        logoImage.preserveAspect = true;
                        EditorUtility.SetDirty(logoImage);
                        wired++;
                        Debug.Log("[TitleWiring] MainMenu logo sprite assigned.");
                    }
                    wired += WireIfNull(so, "_logoImage", logoImage);
                }

                // Also wire the _logoImage field if it points to an Image component
                var logoProp = so.FindProperty("_logoImage");
                if (logoProp != null && logoProp.objectReferenceValue == null && logoTransform != null)
                {
                    logoProp.objectReferenceValue = logoTransform.GetComponent<Image>();
                    if (logoProp.objectReferenceValue != null) wired++;
                }
            }

            // ── Play button — set sprite ──
            var playBtnSprite = LoadSprite(BUTTON_PLAY_NAME);
            var playBtnProp = so.FindProperty("_playButton");
            if (playBtnProp != null && playBtnProp.objectReferenceValue != null && playBtnSprite != null)
            {
                var playBtn = playBtnProp.objectReferenceValue as Button;
                if (playBtn != null)
                {
                    var btnImage = playBtn.GetComponent<Image>();
                    if (btnImage != null)
                    {
                        btnImage.sprite = playBtnSprite;
                        btnImage.preserveAspect = true;
                        // Use simple transition since we have a custom sprite
                        btnImage.type = Image.Type.Simple;
                        EditorUtility.SetDirty(btnImage);
                        wired++;
                        Debug.Log("[TitleWiring] Play button sprite assigned.");
                    }
                }
            }
            else if (playBtnSprite != null)
            {
                // Try finding PlayButton in hierarchy
                var playBtnGO = FindChildRecursive(root.transform, "PlayButton")
                    ?? FindChildRecursive(root.transform, "ButtonPlay")
                    ?? FindChildRecursive(root.transform, "BtnPlay");

                if (playBtnGO != null)
                {
                    var btnImage = playBtnGO.GetComponent<Image>();
                    if (btnImage != null)
                    {
                        btnImage.sprite = playBtnSprite;
                        btnImage.preserveAspect = true;
                        EditorUtility.SetDirty(btnImage);
                        wired++;
                        Debug.Log("[TitleWiring] Play button sprite assigned (by hierarchy search).");
                    }

                    var btn = playBtnGO.GetComponent<Button>();
                    if (btn != null)
                    {
                        wired += WireIfNull(so, "_playButton", btn);
                    }
                }
            }

            // ── Settings button — wire if found ──
            WireButtonBySearch(so, root.transform, "_settingsButton",
                "SettingsButton", "BtnSettings", "ButtonSettings");

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(menu);

            Debug.Log($"[TitleWiring] MainMenuUI wired: {wired} references.");
            return wired;
        }

        // =================================================================
        //  HELPERS
        // =================================================================

        private static bool PlayModeGuard()
        {
            if (!Application.isPlaying) return false;
            EditorUtility.DisplayDialog("Erreur",
                "Quittez le Play Mode avant de lancer cette commande.", "OK");
            return true;
        }

        /// <summary>
        /// Wires a field only if it's currently null. Returns 1 if wired, 0 otherwise.
        /// </summary>
        private static int WireIfNull(SerializedObject so, string fieldName, UnityEngine.Object obj)
        {
            if (obj == null) return 0;
            var prop = so.FindProperty(fieldName);
            if (prop == null)
            {
                Debug.LogWarning($"[TitleWiring] Field '{fieldName}' not found. Recompile scripts.");
                return 0;
            }

            prop.objectReferenceValue = obj;
            return 1;
        }

        private static void WireButtonBySearch(SerializedObject so, Transform root,
            string fieldName, params string[] searchNames)
        {
            var prop = so.FindProperty(fieldName);
            if (prop == null || prop.objectReferenceValue != null) return;

            foreach (var name in searchNames)
            {
                var found = FindChildRecursive(root, name);
                if (found != null)
                {
                    var btn = found.GetComponent<Button>();
                    if (btn != null)
                    {
                        prop.objectReferenceValue = btn;
                        Debug.Log($"[TitleWiring] {fieldName} wired to {name}.");
                        return;
                    }
                }
            }
        }

        private static Sprite LoadSprite(string name)
        {
            var guids = AssetDatabase.FindAssets($"{name} t:Sprite");
            if (guids.Length > 0)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }

            // Fallback: Texture2D (may not be imported as Sprite yet)
            guids = AssetDatabase.FindAssets($"{name} t:Texture2D");
            if (guids.Length > 0)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[0]);
                // Try to fix import settings automatically
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null && importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.SaveAndReimport();
                    Debug.Log($"[TitleWiring] Auto-fixed import settings for {name} -> Sprite");
                }

                return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }

            Debug.LogWarning($"[TitleWiring] Sprite '{name}' not found in project.");
            return null;
        }

        private static Sprite FindIngredientSprite(int index)
        {
            if (index >= DECO_INGREDIENT_NAMES.Length) return null;

            foreach (var ingredientName in DECO_INGREDIENT_NAMES)
            {
                // Skip already-tried names
                if (index > 0) { index--; continue; }

                var guids = AssetDatabase.FindAssets($"{ingredientName} t:Sprite");
                if (guids.Length > 0)
                {
                    var path = AssetDatabase.GUIDToAssetPath(guids[0]);
                    return AssetDatabase.LoadAssetAtPath<Sprite>(path);
                }

                // Try texture2D
                guids = AssetDatabase.FindAssets($"{ingredientName} t:Texture2D");
                if (guids.Length > 0)
                {
                    var path = AssetDatabase.GUIDToAssetPath(guids[0]);
                    return AssetDatabase.LoadAssetAtPath<Sprite>(path);
                }
            }

            // Fallback: grab any ingredient sprite
            var anyGuids = AssetDatabase.FindAssets("Ingredient_ t:Sprite",
                new[] { "Assets/_Project/Sprites/Tiles/Ingredients" });
            if (anyGuids.Length > index)
            {
                var path = AssetDatabase.GUIDToAssetPath(anyGuids[index]);
                return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }

            return null;
        }

        private static bool SetSpriteImportSettings(string assetName, SpriteImportMode mode)
        {
            var guids = AssetDatabase.FindAssets($"{assetName} t:Texture2D");
            if (guids.Length == 0)
            {
                Debug.LogWarning($"[TitleWiring] Texture '{assetName}' not found for import settings.");
                return false;
            }

            var path = AssetDatabase.GUIDToAssetPath(guids[0]);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return false;

            bool changed = false;

            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }

            if (importer.spriteImportMode != mode)
            {
                importer.spriteImportMode = mode;
                changed = true;
            }

            // Mobile-friendly settings
            if (importer.maxTextureSize < 2048)
            {
                importer.maxTextureSize = 2048;
                changed = true;
            }

            if (importer.textureCompression != TextureImporterCompression.Compressed)
            {
                importer.textureCompression = TextureImporterCompression.Compressed;
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
                Debug.Log($"[TitleWiring] Import settings updated: {path} (mode={mode})");
            }

            return changed;
        }

        private static string CheckMissingAssets()
        {
            var missing = new System.Text.StringBuilder();

            if (LoadSprite(LOGO_NAME) == null)
                missing.AppendLine("MANQUANT: Sprites/UI/GameLogo.png");
            if (LoadSprite(BUTTON_PLAY_NAME) == null)
                missing.AppendLine("MANQUANT: Sprites/UI/ButtonPlay.png");
            if (LoadSprite(MAMIE_CHARACTER_NAME) == null)
                missing.AppendLine("MANQUANT: Sprites/UI/MamieCharacter.png");

            var iconGuids = AssetDatabase.FindAssets($"{UI_ICONS_NAME} t:Texture2D");
            if (iconGuids.Length == 0)
                missing.AppendLine("MANQUANT: Sprites/UI/UIIcons_Settings_Sound_Info.png");

            return missing.ToString();
        }

        private static Component GetTmpOrComponent(GameObject go)
        {
            if (go == null) return null;
            if (TmpType != null)
            {
                var tmp = go.GetComponent(TmpType);
                if (tmp != null) return tmp;
            }
            // Fallback to any text-like component
            return go.GetComponent<UnityEngine.UI.Text>() as Component;
        }

        private static GameObject FindChild(Transform parent, string name)
        {
            if (parent == null) return null;
            var t = parent.Find(name);
            return t != null ? t.gameObject : null;
        }

        private static Transform FindChildRecursive(Transform parent, string name)
        {
            if (parent == null) return null;

            for (int i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                if (child.name.Equals(name, StringComparison.OrdinalIgnoreCase))
                    return child;

                var found = FindChildRecursive(child, name);
                if (found != null) return found;
            }

            return null;
        }

        private static Type FindType(string typeName) =>
            AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .FirstOrDefault(t => t.Name == typeName && typeof(Component).IsAssignableFrom(t));
    }
}

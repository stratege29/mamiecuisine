using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor tool that builds the MainMenu_Canvas UI hierarchy inside SafeArea
    /// and wires all SerializedField references on MainMenuUI.
    ///
    /// Menu: Mamie Cuisine / UI / Build Main Menu
    /// </summary>
    public static class MainMenuSetupEditor
    {
        // ── Reference resolution ────────────────────────────────────────
        private const float REF_W = 1080f;
        private const float REF_H = 1920f;

        // ── Palette ─────────────────────────────────────────────────────
        private static readonly Color COL_BG          = new Color(0.92f, 0.87f, 0.76f, 1f);   // Warm beige #EBDEc2
        private static readonly Color COL_BROWN_DARK  = new Color(0.29f, 0.18f, 0.04f, 1f);   // Dark brown #4A2D0A
        private static readonly Color COL_BROWN       = new Color(0.36f, 0.23f, 0.12f, 1f);   // Brown buttons #5C3A1E
        private static readonly Color COL_GREEN       = new Color(0.18f, 0.42f, 0.25f, 1f);   // Play button green #2D6B3F
        private static readonly Color COL_GREY        = new Color(0.33f, 0.33f, 0.33f, 1f);   // Settings grey #555555
        private static readonly Color COL_WHITE       = new Color(1f,    1f,    1f,    1f);
        private static readonly Color COL_GOLD        = new Color(1f,    0.82f, 0.20f, 1f);   // Cauris gold #FFD133
        private static readonly Color COL_AVATAR_BG   = new Color(0.65f, 0.65f, 0.65f, 1f);   // Placeholder grey

        // ── TMP type via reflection (avoids hard assembly dep) ───────────
        private static Type _tmpType;
        private static Type TmpType => _tmpType ??= FindType("TextMeshProUGUI");

        // ================================================================
        //  MENU ENTRY
        // ================================================================

        [MenuItem("Mamie Cuisine/UI/Build Main Menu")]
        public static void BuildMainMenu()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Erreur",
                    "Quittez le Play Mode avant de lancer cette commande.", "OK");
                return;
            }

            // ── 1. Find MainMenu_Canvas ──────────────────────────────────
            var canvasGO = FindInScene("MainMenu_Canvas");
            if (canvasGO == null)
            {
                EditorUtility.DisplayDialog("Erreur",
                    "MainMenu_Canvas introuvable dans la scene.\n" +
                    "Assurez-vous que le Canvas existe avant de lancer cet outil.", "OK");
                return;
            }

            // ── 2. Find or create SafeArea ───────────────────────────────
            Transform safeArea = canvasGO.transform.Find("SafeArea");
            if (safeArea == null)
            {
                var saGO = new GameObject("SafeArea");
                Undo.RegisterCreatedObjectUndo(saGO, "Create SafeArea");
                Undo.SetTransformParent(saGO.transform, canvasGO.transform, "Parent SafeArea");
                var saRect = saGO.AddComponent<RectTransform>();
                saRect.anchorMin = Vector2.zero;
                saRect.anchorMax = Vector2.one;
                saRect.offsetMin = Vector2.zero;
                saRect.offsetMax = Vector2.zero;
                safeArea = saGO.transform;
            }

            // ── 3. Build hierarchy inside SafeArea ──────────────────────
            var bgGO              = EnsureBackground(safeArea);
            var logoSection       = EnsureLogoSection(safeArea);
            var buttonSection     = EnsureButtonSection(safeArea);
            var headerBar         = EnsureHeaderBar(safeArea);
            var profileSection    = EnsureProfileSection(safeArea);
            var steamGO           = EnsureSteamImage(safeArea);

            // ── 4. Wire all SerializedFields on MainMenuUI ───────────────
            var mainMenuUI = canvasGO.GetComponent(FindType("MainMenuUI"));
            if (mainMenuUI == null)
            {
                Debug.LogWarning("[MainMenuSetup] MainMenuUI component not found on MainMenu_Canvas. " +
                                 "Hierarchy built but fields were not wired.");
            }
            else
            {
                WireAllFields(canvasGO, safeArea, mainMenuUI,
                    logoSection, buttonSection, headerBar, profileSection, steamGO);
            }

            // ── 5. Mark dirty & report ───────────────────────────────────
            EditorUtility.SetDirty(canvasGO);
            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            EditorUtility.DisplayDialog("Main Menu Built",
                "La hierarchie du Main Menu a ete construite et cablee avec succes.\n\n" +
                "Verifiez l'Inspector sur MainMenuUI pour valider les references.\n" +
                "Sauvegardez la scene (Ctrl+S).", "OK");
        }

        // ================================================================
        //  HIERARCHY BUILDERS (idempotent — check before creating)
        // ================================================================

        /// <summary>
        /// Ensures MainMenuBackground exists as first sibling inside SafeArea.
        /// This may already exist from the runtime EnsureBackground() fallback.
        /// </summary>
        private static GameObject EnsureBackground(Transform safeArea)
        {
            var existing = safeArea.Find("MainMenuBackground");
            if (existing != null) return existing.gameObject;

            var go = new GameObject("MainMenuBackground");
            Undo.RegisterCreatedObjectUndo(go, "Create MainMenuBackground");
            Undo.SetTransformParent(go.transform, safeArea, "Parent MainMenuBackground");
            go.transform.SetAsFirstSibling();

            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var img = go.AddComponent<Image>();
            img.color = COL_BG;
            img.raycastTarget = false;

            return go;
        }

        /// <summary>
        /// LogoSection — top 35% of screen with game title and subtitle.
        /// </summary>
        private static GameObject EnsureLogoSection(Transform safeArea)
        {
            var existing = safeArea.Find("LogoSection");
            if (existing != null) return existing.gameObject;

            // Container — top 35%, horizontally centered
            var section = MakeRect(safeArea, "LogoSection",
                anchorMin: new Vector2(0f, 0.65f),
                anchorMax: new Vector2(1f, 1f),
                anchoredPos: Vector2.zero,
                sizeDelta: Vector2.zero);
            section.offsetMin = Vector2.zero;
            section.offsetMax = Vector2.zero;

            // LogoText — "MAMIE CUISINE"
            var logoGO = MakeLegacyText(section.transform, "LogoText",
                "MAMIE CUISINE", 64, COL_BROWN_DARK,
                new Vector2(0.1f, 0.45f), new Vector2(0.9f, 0.85f),
                Vector2.zero, Vector2.zero);
            var logoText = logoGO.GetComponent<Text>();
            if (logoText != null)
            {
                logoText.fontStyle = FontStyle.Bold;
                logoText.alignment = TextAnchor.MiddleCenter;
                logoText.resizeTextForBestFit = false;
                logoText.raycastTarget = false;
            }

            // SubtitleText — below logo
            var subGO = MakeLegacyText(section.transform, "SubtitleText",
                "Le Match-3 de la Cuisine Ivoirienne", 20, COL_BROWN,
                new Vector2(0.05f, 0.2f), new Vector2(0.95f, 0.45f),
                Vector2.zero, Vector2.zero);
            var subText = subGO.GetComponent<Text>();
            if (subText != null)
            {
                subText.alignment = TextAnchor.MiddleCenter;
                subText.raycastTarget = false;
            }

            return section.gameObject;
        }

        /// <summary>
        /// ButtonSection — center screen, VerticalLayoutGroup, 4 navigation buttons.
        /// </summary>
        private static GameObject EnsureButtonSection(Transform safeArea)
        {
            var existing = safeArea.Find("ButtonSection");
            if (existing != null) return existing.gameObject;

            // Container centered in the middle band (30%–65%)
            var section = MakeRect(safeArea, "ButtonSection",
                anchorMin: new Vector2(0.5f, 0.30f),
                anchorMax: new Vector2(0.5f, 0.65f),
                anchoredPos: Vector2.zero,
                sizeDelta: new Vector2(320f, 0f));
            section.offsetMin = new Vector2(-160f, 0f);
            section.offsetMax = new Vector2(160f, 0f);
            // Stretch vertically via anchors — reset after anchors are set
            section.anchorMin = new Vector2(0.5f, 0.30f);
            section.anchorMax = new Vector2(0.5f, 0.65f);
            section.anchoredPosition = Vector2.zero;
            section.sizeDelta = new Vector2(320f, 0f);

            // VerticalLayoutGroup
            var vlg = section.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 20f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.padding = new RectOffset(0, 0, 0, 0);

            // ContentSizeFitter so the section grows with buttons
            var csf = section.gameObject.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // PlayButton — 260x70, dark green
            MakeButton(section.transform, "PlayButton", "JOUER", 28,
                COL_GREEN, COL_WHITE, true, new Vector2(260f, 70f));

            // RecipeBookButton — 220x55, brown
            MakeButton(section.transform, "RecipeBookButton", "Cahier de Recettes", 20,
                COL_BROWN, COL_WHITE, false, new Vector2(220f, 55f));

            // ShopButton — 220x55, brown
            MakeButton(section.transform, "ShopButton", "Boutique", 20,
                COL_BROWN, COL_WHITE, false, new Vector2(220f, 55f));

            // SettingsButton — 220x55, grey
            MakeButton(section.transform, "SettingsButton", "Parametres", 20,
                COL_GREY, COL_WHITE, false, new Vector2(220f, 55f));

            return section.gameObject;
        }

        /// <summary>
        /// HeaderBar — 80px bar at the very top with CaurisDisplay and LivesDisplay.
        /// </summary>
        private static GameObject EnsureHeaderBar(Transform safeArea)
        {
            var existing = safeArea.Find("HeaderBar");
            if (existing != null) return existing.gameObject;

            // Transparent 80px bar anchored to top
            var bar = MakeRect(safeArea, "HeaderBar",
                anchorMin: new Vector2(0f, 1f),
                anchorMax: new Vector2(1f, 1f),
                anchoredPos: new Vector2(0f, -40f),
                sizeDelta: new Vector2(0f, 80f));

            var barImg = bar.gameObject.AddComponent<Image>();
            barImg.color = new Color(0f, 0f, 0f, 0f); // transparent
            barImg.raycastTarget = false;

            // CaurisDisplay — left side, 120x50
            var cauris = MakeRect(bar, "CaurisDisplay",
                anchorMin: new Vector2(0f, 0.5f),
                anchorMax: new Vector2(0f, 0.5f),
                anchoredPos: new Vector2(70f, 0f),
                sizeDelta: new Vector2(140f, 50f));
            var caurisImg = cauris.gameObject.AddComponent<Image>();
            caurisImg.color = new Color(COL_GOLD.r, COL_GOLD.g, COL_GOLD.b, 0.2f);
            caurisImg.raycastTarget = false;
            // Gold icon placeholder text
            MakeLegacyText(cauris.transform, "CaurisText",
                "500", 22, COL_GOLD,
                Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero)
                .GetComponent<Text>().raycastTarget = false;

            // LivesDisplay — right side, 120x50
            var lives = MakeRect(bar, "LivesDisplay",
                anchorMin: new Vector2(1f, 0.5f),
                anchorMax: new Vector2(1f, 0.5f),
                anchoredPos: new Vector2(-70f, 0f),
                sizeDelta: new Vector2(140f, 50f));
            var livesImg = lives.gameObject.AddComponent<Image>();
            livesImg.color = new Color(0.8f, 0.2f, 0.2f, 0.2f);
            livesImg.raycastTarget = false;
            MakeLegacyText(lives.transform, "LivesText",
                "5/5", 22, COL_WHITE,
                Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero)
                .GetComponent<Text>().raycastTarget = false;

            return bar.gameObject;
        }

        /// <summary>
        /// ProfileSection — bottom-left corner with avatar, name and level.
        /// </summary>
        private static GameObject EnsureProfileSection(Transform safeArea)
        {
            var existing = safeArea.Find("ProfileSection");
            if (existing != null) return existing.gameObject;

            // Anchor to bottom-left
            var section = MakeRect(safeArea, "ProfileSection",
                anchorMin: new Vector2(0f, 0f),
                anchorMax: new Vector2(0f, 0f),
                anchoredPos: new Vector2(90f, 60f),
                sizeDelta: new Vector2(180f, 100f));

            // AvatarImage — 60x60 circle placeholder
            var avatar = MakeRect(section, "AvatarImage",
                anchorMin: new Vector2(0f, 0.5f),
                anchorMax: new Vector2(0f, 0.5f),
                anchoredPos: new Vector2(30f, 0f),
                sizeDelta: new Vector2(60f, 60f));
            var avatarImg = avatar.gameObject.AddComponent<Image>();
            avatarImg.color = COL_AVATAR_BG;
            avatarImg.raycastTarget = false;

            // PlayerNameText — "Joueur", size 16, brown
            var nameGO = MakeLegacyText(section.transform, "PlayerNameText",
                "Joueur", 16, COL_BROWN_DARK,
                new Vector2(0.35f, 0.55f), new Vector2(1f, 1f),
                Vector2.zero, Vector2.zero);
            nameGO.GetComponent<Text>().raycastTarget = false;

            // PlayerLevelText — "Niveau 1", size 14, grey
            var levelGO = MakeLegacyText(section.transform, "PlayerLevelText",
                "Niveau 1", 14, COL_GREY,
                new Vector2(0.35f, 0.1f), new Vector2(1f, 0.55f),
                Vector2.zero, Vector2.zero);
            levelGO.GetComponent<Text>().raycastTarget = false;

            return section.gameObject;
        }

        /// <summary>
        /// SteamImage — full-screen white image with very low alpha for steam animation.
        /// </summary>
        private static GameObject EnsureSteamImage(Transform safeArea)
        {
            var existing = safeArea.Find("SteamImage");
            if (existing != null) return existing.gameObject;

            var go = new GameObject("SteamImage");
            Undo.RegisterCreatedObjectUndo(go, "Create SteamImage");
            Undo.SetTransformParent(go.transform, safeArea, "Parent SteamImage");

            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var img = go.AddComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0.1f);
            img.raycastTarget = false;

            return go;
        }

        // ================================================================
        //  FIELD WIRING
        // ================================================================

        private static void WireAllFields(
            GameObject canvasGO,
            Transform safeArea,
            Component mainMenuUI,
            GameObject logoSection,
            GameObject buttonSection,
            GameObject headerBar,
            GameObject profileSection,
            GameObject steamGO)
        {
            var so = new SerializedObject(mainMenuUI);

            // ── Title ──────────────────────────────────────────────────
            var logoTextGO = FindChildRecursive(logoSection.transform, "LogoText");
            if (logoTextGO != null)
                WireField(so, "_titleText", logoTextGO.GetComponent<Text>());

            // ── Background Animation ──────────────────────────────────
            WireField(so, "_steamImage", steamGO.GetComponent<Image>());

            // ── Navigation Buttons ────────────────────────────────────
            var playBtnGO = FindChildRecursive(buttonSection.transform, "PlayButton");
            if (playBtnGO != null)
                WireField(so, "_playButton", playBtnGO.GetComponent<Button>());

            var settingsBtnGO = FindChildRecursive(buttonSection.transform, "SettingsButton");
            if (settingsBtnGO != null)
                WireField(so, "_settingsButton", settingsBtnGO.GetComponent<Button>());

            var recipeBtnGO = FindChildRecursive(buttonSection.transform, "RecipeBookButton");
            if (recipeBtnGO != null)
                WireField(so, "_recipeBookButton", recipeBtnGO.GetComponent<Button>());

            var shopBtnGO = FindChildRecursive(buttonSection.transform, "ShopButton");
            if (shopBtnGO != null)
                WireField(so, "_shopButton", shopBtnGO.GetComponent<Button>());

            // Friends and Leaderboard buttons are not in the main layout spec;
            // wire to null — the UI handles missing buttons gracefully with null checks.
            // (Wire if you later add FriendsButton / LeaderboardButton to the hierarchy.)

            // ── Header Display ────────────────────────────────────────
            var caurisDisplayGO = FindChildRecursive(headerBar.transform, "CaurisDisplay");
            WireField(so, "_caurisDisplay", caurisDisplayGO);

            var livesDisplayGO = FindChildRecursive(headerBar.transform, "LivesDisplay");
            WireField(so, "_livesDisplay", livesDisplayGO);

            // ── Player Profile ─────────────────────────────────────────
            var avatarGO = FindChildRecursive(profileSection.transform, "AvatarImage");
            if (avatarGO != null)
                WireField(so, "_avatarImage", avatarGO.GetComponent<Image>());

            var nameGO = FindChildRecursive(profileSection.transform, "PlayerNameText");
            if (nameGO != null)
                WireField(so, "_playerNameText", nameGO.GetComponent<Text>());

            var levelGO = FindChildRecursive(profileSection.transform, "PlayerLevelText");
            if (levelGO != null)
                WireField(so, "_playerLevelText", levelGO.GetComponent<Text>());

            // ── Sub-screens (scene objects, found by type) ─────────────
            WireSubScreen(so, "_mapScreen",        "CoteIvoireMapUI");
            WireSubScreen(so, "_settingsScreen",   "SettingsScreenUI");
            WireSubScreen(so, "_recipeBookScreen", "CahierRecettesUI");
            WireSubScreen(so, "_friendsScreen",    "FriendsScreenUI");
            WireSubScreen(so, "_leaderboardScreen","LeaderboardScreenUI");
            WireSubScreen(so, "_shopScreen",       "ShopScreenUI");
            WireSubScreen(so, "_eventBanner",      "EventBannerUI");
            WireSubScreen(so, "_genericPopup",     "GenericPopupUI");

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(mainMenuUI);
        }

        /// <summary>
        /// Finds a component by type name in the scene (including inactive) and wires it.
        /// </summary>
        private static void WireSubScreen(SerializedObject so, string fieldName, string typeName)
        {
            var type = FindType(typeName);
            if (type == null)
            {
                Debug.LogWarning($"[MainMenuSetup] Type '{typeName}' not found — '{fieldName}' not wired.");
                return;
            }

            var comp = UnityEngine.Object.FindAnyObjectByType(type, FindObjectsInactive.Include) as Component;
            if (comp == null)
            {
                Debug.LogWarning($"[MainMenuSetup] No {typeName} found in scene — '{fieldName}' not wired.");
                return;
            }

            WireField(so, fieldName, comp);
            Debug.Log($"[MainMenuSetup] Wired '{fieldName}' -> {comp.gameObject.name}");
        }

        // ================================================================
        //  BUTTON FACTORY
        // ================================================================

        /// <summary>
        /// Creates a styled button with a background Image and a legacy Text label.
        /// Uses LayoutElement so VerticalLayoutGroup respects the preferred height.
        /// </summary>
        private static GameObject MakeButton(Transform parent, string name,
            string label, int fontSize, Color bgColor, Color textColor,
            bool bold, Vector2 preferredSize)
        {
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
            Undo.SetTransformParent(go.transform, parent, $"Parent {name}");

            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = preferredSize;

            // Background image
            var img = go.AddComponent<Image>();
            img.color = bgColor;

            // Button component
            var btn = go.AddComponent<Button>();
            var cb = btn.colors;
            cb.normalColor = bgColor;
            cb.highlightedColor = new Color(
                Mathf.Min(bgColor.r + 0.15f, 1f),
                Mathf.Min(bgColor.g + 0.15f, 1f),
                Mathf.Min(bgColor.b + 0.15f, 1f), 1f);
            cb.pressedColor = new Color(
                bgColor.r * 0.8f, bgColor.g * 0.8f, bgColor.b * 0.8f, 1f);
            cb.selectedColor = bgColor;
            btn.colors = cb;
            btn.targetGraphic = img;

            // LayoutElement — tells VLG what height to use
            var le = go.AddComponent<LayoutElement>();
            le.preferredWidth  = preferredSize.x;
            le.preferredHeight = preferredSize.y;
            le.flexibleWidth   = 1f;

            // Text label
            var labelGO = new GameObject("Text");
            Undo.RegisterCreatedObjectUndo(labelGO, $"Create {name}/Text");
            Undo.SetTransformParent(labelGO.transform, go.transform, $"Parent {name}/Text");
            var labelRect = labelGO.AddComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            var text = labelGO.AddComponent<Text>();
            text.text = label;
            text.fontSize = fontSize;
            text.color = textColor;
            text.alignment = TextAnchor.MiddleCenter;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow   = VerticalWrapMode.Overflow;

            return go;
        }

        // ================================================================
        //  GENERIC UI HELPERS
        // ================================================================

        private static RectTransform MakeRect(Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var existing = parent.Find(name);
            if (existing != null) return existing.GetComponent<RectTransform>();

            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
            Undo.SetTransformParent(go.transform, parent, $"Parent {name}");
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin      = anchorMin;
            rect.anchorMax      = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta      = sizeDelta;
            return rect;
        }

        private static RectTransform MakeRect(GameObject parentGO, string name,
            Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta)
            => MakeRect(parentGO.transform, name, anchorMin, anchorMax, anchoredPos, sizeDelta);

        /// <summary>Creates a legacy UnityEngine.UI.Text element.</summary>
        private static GameObject MakeLegacyText(Transform parent, string name,
            string text, int fontSize, Color color,
            Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var existing = parent.Find(name);
            if (existing != null) return existing.gameObject;

            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
            Undo.SetTransformParent(go.transform, parent, $"Parent {name}");
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin      = anchorMin;
            rect.anchorMax      = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta      = sizeDelta;

            var t = go.AddComponent<Text>();
            t.text              = text;
            t.fontSize          = fontSize;
            t.color             = color;
            t.alignment         = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow   = VerticalWrapMode.Overflow;
            t.raycastTarget     = false;

            return go;
        }

        // ================================================================
        //  UTILITY HELPERS
        // ================================================================

        private static void WireField(SerializedObject so, string fieldName, UnityEngine.Object obj)
        {
            if (obj == null) return;
            var prop = so.FindProperty(fieldName);
            if (prop != null)
                prop.objectReferenceValue = obj;
            else
                Debug.LogWarning($"[MainMenuSetup] Field '{fieldName}' not found on {so.targetObject.GetType().Name}");
        }

        private static Transform FindChildRecursive(Transform parent, string childName)
        {
            var direct = parent.Find(childName);
            if (direct != null) return direct;

            for (int i = 0; i < parent.childCount; i++)
            {
                var found = FindChildRecursive(parent.GetChild(i), childName);
                if (found != null) return found;
            }
            return null;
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
                .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .FirstOrDefault(t => t.Name == typeName && typeof(Component).IsAssignableFrom(t));
    }
}

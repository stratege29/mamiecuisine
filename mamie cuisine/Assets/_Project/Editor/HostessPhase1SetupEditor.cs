using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;
using MamieCuisine.UI;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Auto-wires the Phase 1 visual upgrade for the Mamie Hostess screen.
    /// Creates all missing UI elements (background, bubble, nameplate, tail, dish icon)
    /// and connects them to MamieHostessUI serialized fields.
    ///
    /// Menu: Mamie Cuisine > Setup Hostess Phase 1
    /// </summary>
    public static class HostessPhase1SetupEditor
    {
        // --- Layout constants (1080x1920 reference) ---
        private static readonly Color BgColor = new Color(0.96f, 0.65f, 0.14f, 1f);      // amber #F5A623
        private static readonly Color BubbleColor = new Color(1f, 0.99f, 0.97f, 0.97f);  // warm white #FFFDF8
        private static readonly Color NameplateColor = new Color(1f, 0.44f, 0.26f, 1f);  // coral #FF7043
        private static readonly Color TailColor = new Color(1f, 0.99f, 0.97f, 0.97f);    // warm white
        private static readonly Color TapTextColor = new Color(0.5f, 0.30f, 0.15f, 0.8f); // soft brown

        [MenuItem("Mamie Cuisine/Setup Hostess Phase 1")]
        public static void SetupHostessPhase1()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Erreur", "Quitte le Play Mode d'abord !", "OK");
                return;
            }

            // 1. Find Canvas_Hostess
            var canvasHostess = GameObject.Find("Canvas_Hostess");
            if (canvasHostess == null)
            {
                EditorUtility.DisplayDialog("Erreur",
                    "Canvas_Hostess introuvable dans la scene !\n" +
                    "Ouvre la scene LevelPlay d'abord.", "OK");
                return;
            }

            var hostessUI = canvasHostess.GetComponent<MamieHostessUI>();
            if (hostessUI == null)
            {
                EditorUtility.DisplayDialog("Erreur",
                    "MamieHostessUI introuvable sur Canvas_Hostess !", "OK");
                return;
            }

            // 2. Find HostessPanel
            Transform hostessPanel = FindHostessPanel(canvasHostess, hostessUI);
            if (hostessPanel == null)
            {
                EditorUtility.DisplayDialog("Erreur",
                    "HostessPanel introuvable !", "OK");
                return;
            }

            var so = new SerializedObject(hostessUI);
            int createdCount = 0;
            int wiredCount = 0;
            int removedCount = 0;

            // ============================================================
            // 2. Rescue children from legacy containers BEFORE deleting them
            // ============================================================
            // DialogueText and ContextText may live inside DialoguePanel — move them out first
            var legacyDialoguePanel = hostessPanel.Find("DialoguePanel");
            if (legacyDialoguePanel != null)
            {
                RescueChildToParent(legacyDialoguePanel, hostessPanel, "DialogueText");
                RescueChildToParent(legacyDialoguePanel, hostessPanel, "ContextText");
                RescueChildToParent(legacyDialoguePanel, hostessPanel, "MamieNameText");
            }

            // Now remove legacy GameObjects
            string[] legacyNames = { "BackgroundImage", "DialoguePanel", "TapPrompt", "TapButton" };
            foreach (var legacyName in legacyNames)
            {
                var legacy = hostessPanel.Find(legacyName);
                if (legacy != null)
                {
                    Undo.DestroyObjectImmediate(legacy.gameObject);
                    removedCount++;
                    Debug.Log($"[HostessSetup] Removed legacy object: {legacyName}");
                }
            }

            // Clear the old Image on HostessPanel itself (was the beige/gray rectangle)
            var panelImage = hostessPanel.GetComponent<Image>();
            if (panelImage != null)
            {
                panelImage.color = new Color(0f, 0f, 0f, 0f); // fully transparent
                panelImage.raycastTarget = false;
                Debug.Log("[HostessSetup] Cleared legacy HostessPanel Image to transparent");
            }

            // ============================================================
            // 2.5 Ensure sprites are imported as Sprite type
            // ============================================================
            EnsureSpriteImport("Assets/_Project/Art/UI/Hostess/hostess_bg.png", false);
            EnsureSpriteImport("Assets/_Project/Art/UI/Hostess/bubble_rounded.png", true);
            EnsureSpriteImport("Assets/_Project/Art/UI/Hostess/bubble_tail.png", false);
            EnsureSpriteImport("Assets/_Project/Art/UI/Hostess/nameplate_banner.png", true);

            // ============================================================
            // 3. Background Image (full-screen, behind everything)
            // ============================================================
            var bgImage = EnsureChild<Image>(hostessPanel, "HostessBG", 0,
                AnchorStretch(), Vector2.zero, Vector2.zero, ref createdCount);
            bgImage.color = Color.white; // tint white so sprite colors show through
            bgImage.raycastTarget = true;
            var bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/_Project/Art/UI/Hostess/hostess_bg.png");
            if (bgSprite != null)
            {
                bgImage.sprite = bgSprite;
                bgImage.type = Image.Type.Simple;
                bgImage.preserveAspect = false;
            }
            else
            {
                bgImage.color = BgColor; // fallback if sprite not found
            }
            WireField(so, "_backgroundImage", bgImage, ref wiredCount);

            // ============================================================
            // 4. Mamie Container (groups portrait/face for slide-in animation)
            // ============================================================
            var mamieContainer = EnsureChildRT(hostessPanel, "MamieContainer", 1, ref createdCount);
            // Upper 55% of screen
            SetAnchors(mamieContainer, new Vector2(0.05f, 0.42f), new Vector2(0.95f, 0.97f));
            mamieContainer.anchoredPosition = Vector2.zero;
            mamieContainer.sizeDelta = Vector2.zero;

            // Re-parent existing MamiePortrait into container if found
            ReparentExistingChild(hostessPanel, mamieContainer, "MamiePortrait");
            ReparentExistingChild(hostessPanel, mamieContainer, "MamieFaceController");
            ReparentExistingChild(hostessPanel, mamieContainer, "Live2DDisplay");

            WireField(so, "_mamieContainer", mamieContainer, ref wiredCount);

            // ============================================================
            // 5. Dialogue Bubble (lower 35% of screen, with margins)
            // ============================================================
            var bubbleImage = EnsureChild<Image>(hostessPanel, "DialogueBubble", -1,
                AnchorPreset(new Vector2(0f, 0.02f), new Vector2(1f, 0.35f)),
                new Vector2(40f, 40f),   // offsetMin (left, bottom margin)
                new Vector2(-40f, 0f),   // offsetMax (right, top margin)
                ref createdCount);
            bubbleImage.color = BubbleColor;
            bubbleImage.raycastTarget = false;
            // Load rounded rect sprite if available
            var roundedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/_Project/Art/UI/Hostess/bubble_rounded.png");
            if (roundedSprite != null)
            {
                bubbleImage.sprite = roundedSprite;
                bubbleImage.type = Image.Type.Sliced;
                bubbleImage.pixelsPerUnitMultiplier = 1f;
            }
            WireField(so, "_dialogueBubbleImage", bubbleImage, ref wiredCount);

            // ============================================================
            // 6. Bubble Tail (triangle pointing up toward Mamie, above bubble)
            // ============================================================
            var tailImage = EnsureChild<Image>(hostessPanel, "BubbleTail", -1, ref createdCount);
            var tailRT = tailImage.GetComponent<RectTransform>();
            // Anchor just above the bubble, horizontally centered-left (near nameplate)
            tailRT.anchorMin = new Vector2(0.28f, 0.38f);
            tailRT.anchorMax = new Vector2(0.28f, 0.38f);
            tailRT.pivot = new Vector2(0.5f, 0f);
            tailRT.sizeDelta = new Vector2(50f, 28f);
            tailRT.anchoredPosition = new Vector2(0f, -2f); // slight overlap with bubble top
            tailImage.color = TailColor;
            tailImage.raycastTarget = false;
            // Load tail sprite if available
            var tailSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/_Project/Art/UI/Hostess/bubble_tail.png");
            if (tailSprite != null)
                tailImage.sprite = tailSprite;
            WireField(so, "_bubbleTail", tailImage, ref wiredCount);

            // ============================================================
            // 7. Nameplate (coral banner, clearly above bubble with gap)
            // ============================================================
            var nameplateImage = EnsureChild<Image>(hostessPanel, "Nameplate", -1, ref createdCount);
            var npRT = nameplateImage.GetComponent<RectTransform>();
            // Sits above bubble: anchor bottom at 0.40, top at 0.46 (clear gap from bubble at 0.38)
            npRT.anchorMin = new Vector2(0.06f, 0.39f);
            npRT.anchorMax = new Vector2(0.52f, 0.45f);
            npRT.anchoredPosition = Vector2.zero;
            npRT.sizeDelta = Vector2.zero;
            nameplateImage.color = NameplateColor;
            nameplateImage.raycastTarget = false;
            // Load nameplate sprite if available
            var npSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/_Project/Art/UI/Hostess/nameplate_banner.png");
            if (npSprite != null)
            {
                nameplateImage.sprite = npSprite;
                nameplateImage.type = Image.Type.Sliced;
            }
            WireField(so, "_nameplateBackground", nameplateImage, ref wiredCount);

            // Re-parent MamieNameText into nameplate (stretch to fill)
            Transform existingNameText = FindChildRecursive(hostessPanel, "MamieNameText");
            if (existingNameText != null)
            {
                Undo.SetTransformParent(existingNameText, nameplateImage.transform, "Reparent MamieNameText");
                var nameRT = existingNameText.GetComponent<RectTransform>();
                nameRT.anchorMin = Vector2.zero;
                nameRT.anchorMax = Vector2.one;
                nameRT.offsetMin = new Vector2(12f, 2f);
                nameRT.offsetMax = new Vector2(-12f, -2f);
            }

            // ============================================================
            // 8. Dish Icon — hidden by default, only shown when dish is set
            // ============================================================
            var dishIcon = EnsureChild<Image>(nameplateImage.transform, "DishIcon", -1, ref createdCount);
            var diRT = dishIcon.GetComponent<RectTransform>();
            diRT.anchorMin = new Vector2(1f, 0.1f);
            diRT.anchorMax = new Vector2(1f, 0.9f);
            diRT.pivot = new Vector2(0f, 0.5f);
            diRT.sizeDelta = new Vector2(52f, 0f);
            diRT.anchoredPosition = new Vector2(8f, 0f);
            dishIcon.color = Color.white;
            dishIcon.raycastTarget = false;
            dishIcon.preserveAspect = true;
            // Start hidden — MamieHostessUI.ShowScreen enables it only when a dish is set
            dishIcon.gameObject.SetActive(false);
            WireField(so, "_dishIcon", dishIcon, ref wiredCount);

            // ============================================================
            // 9. Ensure DialogueText exists INSIDE DialogueBubble
            // ============================================================
            // Search everywhere under HostessPanel (might be a stray direct child)
            Transform dialogueTextT = FindChildRecursive(hostessPanel, "DialogueText");

            if (dialogueTextT != null && dialogueTextT.parent != bubbleImage.transform)
            {
                // Move it into the bubble
                Undo.SetTransformParent(dialogueTextT, bubbleImage.transform, "Reparent DialogueText into bubble");
                Debug.Log("[HostessSetup] Reparented existing DialogueText into DialogueBubble");
            }

            if (dialogueTextT == null)
            {
                // Create a new DialogueText inside the bubble
                var dtGO = new GameObject("DialogueText");
                Undo.RegisterCreatedObjectUndo(dtGO, "Create DialogueText");
                dtGO.transform.SetParent(bubbleImage.transform, false);
                dtGO.layer = LayerMask.NameToLayer("UI");
                dtGO.AddComponent<RectTransform>();

                var dtTMP = dtGO.AddComponent<TextMeshProUGUI>();
                dtTMP.text = "";
                dtTMP.fontStyle = FontStyles.Bold;
                dtTMP.color = new Color(0.08f, 0.05f, 0.02f, 1f);
                dtTMP.alignment = TextAlignmentOptions.TopLeft;
                dtTMP.textWrappingMode = TextWrappingModes.Normal;
                dtTMP.overflowMode = TextOverflowModes.Truncate;
                dtTMP.enableAutoSizing = true;
                dtTMP.fontSizeMin = 22f;
                dtTMP.fontSizeMax = 36f;
                dtTMP.raycastTarget = false;

                dialogueTextT = dtGO.transform;
                createdCount++;
                Debug.Log("[HostessSetup] Created new DialogueText inside DialogueBubble");
            }

            // Ensure DialogueText HAS a TextMeshProUGUI (may be missing if created without one)
            var dtTMPComp = dialogueTextT.GetComponent<TextMeshProUGUI>();
            if (dtTMPComp == null)
            {
                // Destroy the old GO entirely and recreate with TMP from scratch
                Debug.Log("[HostessSetup] DialogueText has no TMP — recreating...");
                Undo.DestroyObjectImmediate(dialogueTextT.gameObject);

                var dtGO = new GameObject("DialogueText");
                Undo.RegisterCreatedObjectUndo(dtGO, "Recreate DialogueText");
                dtGO.transform.SetParent(bubbleImage.transform, false);
                dtGO.layer = LayerMask.NameToLayer("UI");

                dtTMPComp = dtGO.AddComponent<TextMeshProUGUI>();
                dtTMPComp.text = "";
                dtTMPComp.fontStyle = FontStyles.Bold;
                dtTMPComp.color = new Color(0.08f, 0.05f, 0.02f, 1f);
                dtTMPComp.alignment = TextAlignmentOptions.TopLeft;
                dtTMPComp.textWrappingMode = TextWrappingModes.Normal;
                dtTMPComp.overflowMode = TextOverflowModes.Truncate;
                dtTMPComp.enableAutoSizing = true;
                dtTMPComp.fontSizeMin = 22f;
                dtTMPComp.fontSizeMax = 36f;
                dtTMPComp.raycastTarget = false;

                dialogueTextT = dtGO.transform;
                createdCount++;
                Debug.Log("[HostessSetup] Recreated DialogueText with TextMeshProUGUI");
            }

            // Force correct anchoring inside bubble
            var dtRT = dialogueTextT.GetComponent<RectTransform>();
            dtRT.anchorMin = Vector2.zero;
            dtRT.anchorMax = Vector2.one;
            dtRT.pivot = new Vector2(0.5f, 0.5f);
            dtRT.offsetMin = new Vector2(32f, 48f);   // left, bottom (above tap indicator)
            dtRT.offsetMax = new Vector2(-32f, -24f);  // right, top padding

            dialogueTextT.SetAsLastSibling();

            // Wire _dialogueText
            WireField(so, "_dialogueText", dtTMPComp, ref wiredCount);
            Debug.Log($"[HostessSetup] Wired _dialogueText -> {dialogueTextT.name}");

            // ============================================================
            // 10. TapToContinue inside bubble, anchored at bottom-center
            // ============================================================
            Transform tapIndicator = FindChildRecursive(hostessPanel, "TapToContinue");
            if (tapIndicator == null)
            {
                var tapGO = new GameObject("TapToContinue");
                Undo.RegisterCreatedObjectUndo(tapGO, "Create TapToContinue");
                tapGO.transform.SetParent(bubbleImage.transform, false);
                tapGO.layer = LayerMask.NameToLayer("UI");

                var tapRT = tapGO.AddComponent<RectTransform>();
                tapRT.anchorMin = new Vector2(0.1f, 0f);
                tapRT.anchorMax = new Vector2(0.9f, 0f);
                tapRT.pivot = new Vector2(0.5f, 0f);
                tapRT.sizeDelta = new Vector2(0f, 36f);
                tapRT.anchoredPosition = new Vector2(0f, 10f);

                var tapTMP = tapGO.AddComponent<TextMeshProUGUI>();
                tapTMP.text = "Touche pour continuer...";
                tapTMP.fontSize = 22f;
                tapTMP.alignment = TextAlignmentOptions.Center;
                tapTMP.color = TapTextColor;
                tapTMP.fontStyle = FontStyles.Italic;
                tapTMP.raycastTarget = false;

                tapIndicator = tapGO.transform;
                createdCount++;

                WireField(so, "_tapToContinueIndicator", tapGO, ref wiredCount);
            }
            else
            {
                // Move into bubble if not already there
                if (tapIndicator.parent != bubbleImage.transform)
                {
                    Undo.SetTransformParent(tapIndicator, bubbleImage.transform, "Reparent TapToContinue");
                }
                // Fix anchoring
                var tapRT2 = tapIndicator.GetComponent<RectTransform>();
                if (tapRT2 != null)
                {
                    tapRT2.anchorMin = new Vector2(0.1f, 0f);
                    tapRT2.anchorMax = new Vector2(0.9f, 0f);
                    tapRT2.pivot = new Vector2(0.5f, 0f);
                    tapRT2.sizeDelta = new Vector2(0f, 36f);
                    tapRT2.anchoredPosition = new Vector2(0f, 10f);
                }
            }

            // ============================================================
            // 11. Ensure sibling order inside HostessPanel
            // ============================================================
            // Order: BG > MamieContainer > BubbleTail > Nameplate > DialogueBubble (bubble on top)
            SetSiblingByName(hostessPanel, "HostessBG", 0);
            SetSiblingByName(hostessPanel, "MamieContainer", 1);
            SetSiblingByName(hostessPanel, "BubbleTail", 2);
            SetSiblingByName(hostessPanel, "DialogueBubble", 3);
            SetSiblingByName(hostessPanel, "Nameplate", 4);

            // ============================================================
            // 12. Apply and mark dirty
            // ============================================================
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

            EditorUtility.DisplayDialog(
                "Hostess Phase 1 - Setup Complete",
                $"Setup termine !\n\n" +
                $"  {removedCount} anciens objets supprimes\n" +
                $"  {createdCount} GameObjects crees\n" +
                $"  {wiredCount} champs connectes\n\n" +
                "Hierarchy:\n" +
                "  HostessPanel/\n" +
                "    HostessBG (gradient + bokeh)\n" +
                "    MamieContainer/ (slide-in)\n" +
                "      MamiePortrait\n" +
                "    Nameplate/ (coral banner)\n" +
                "      MamieNameText\n" +
                "      DishIcon\n" +
                "    DialogueBubble/ (white arrondi)\n" +
                "      BubbleTail\n" +
                "      DialogueText\n" +
                "      TapToContinue\n\n" +
                "Assets a generer:\n" +
                "  Assets/_Project/Art/UI/Hostess/hostess_bg.png\n" +
                "  Assets/_Project/Art/UI/Hostess/bubble_rounded.png\n" +
                "  Assets/_Project/Art/UI/Hostess/bubble_tail.png\n" +
                "  Assets/_Project/Art/UI/Hostess/nameplate_banner.png\n\n" +
                "N'oublie pas Ctrl+S !",
                "OK");
        }

        // ==================================================================
        // Helpers
        // ==================================================================

        private static Transform FindHostessPanel(GameObject canvas, MamieHostessUI ui)
        {
            var panel = canvas.transform.Find("HostessPanel");
            if (panel != null) return panel;

            var so = new SerializedObject(ui);
            var prop = so.FindProperty("_hostessPanel");
            if (prop != null && prop.objectReferenceValue != null)
                return ((GameObject)prop.objectReferenceValue).transform;

            return null;
        }

        private static Transform FindChildRecursive(Transform parent, string name)
        {
            var direct = parent.Find(name);
            if (direct != null) return direct;

            for (int i = 0; i < parent.childCount; i++)
            {
                var found = FindChildRecursive(parent.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        private static void ReparentExistingChild(Transform oldParent, Transform newParent, string childName)
        {
            var child = FindChildRecursive(oldParent, childName);
            if (child != null && child.parent != newParent)
            {
                Undo.SetTransformParent(child, newParent, $"Reparent {childName}");
            }
        }

        /// <summary>
        /// Moves a child out of a container that's about to be deleted.
        /// </summary>
        private static void RescueChildToParent(Transform container, Transform safeParent, string childName)
        {
            var child = container.Find(childName);
            if (child != null)
            {
                Undo.SetTransformParent(child, safeParent, $"Rescue {childName}");
                Debug.Log($"[HostessSetup] Rescued {childName} from {container.name} before deletion");
            }
        }

        private static void SetSiblingByName(Transform parent, string name, int index)
        {
            var child = parent.Find(name);
            if (child != null && child.GetSiblingIndex() != index)
            {
                child.SetSiblingIndex(index);
            }
        }

        // --- Anchor presets ---
        private struct AnchorData
        {
            public Vector2 min, max;
        }

        private static AnchorData AnchorStretch()
        {
            return new AnchorData { min = Vector2.zero, max = Vector2.one };
        }

        private static AnchorData AnchorPreset(Vector2 min, Vector2 max)
        {
            return new AnchorData { min = min, max = max };
        }

        // --- EnsureChild: find or create a child with an Image ---
        private static Image EnsureChild<T>(Transform parent, string name, int siblingIndex,
            AnchorData anchors, Vector2 offsetMin, Vector2 offsetMax,
            ref int createdCount) where T : Graphic
        {
            var existing = parent.Find(name);
            if (existing != null)
            {
                var img = existing.GetComponent<Image>();
                if (img != null) return img;
            }

            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
            go.transform.SetParent(parent, false);
            go.layer = LayerMask.NameToLayer("UI");

            if (siblingIndex >= 0)
                go.transform.SetSiblingIndex(siblingIndex);

            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchors.min;
            rt.anchorMax = anchors.max;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            rt.pivot = new Vector2(0.5f, 0.5f);

            var image = go.AddComponent<Image>();
            createdCount++;
            return image;
        }

        private static Image EnsureChild<T>(Transform parent, string name, int siblingIndex,
            ref int createdCount) where T : Graphic
        {
            return EnsureChild<T>(parent, name, siblingIndex,
                AnchorStretch(), Vector2.zero, Vector2.zero, ref createdCount);
        }

        private static RectTransform EnsureChildRT(Transform parent, string name, int siblingIndex,
            ref int createdCount)
        {
            var existing = parent.Find(name);
            if (existing != null)
                return existing.GetComponent<RectTransform>();

            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
            go.transform.SetParent(parent, false);
            go.layer = LayerMask.NameToLayer("UI");

            if (siblingIndex >= 0)
                go.transform.SetSiblingIndex(siblingIndex);

            var rt = go.AddComponent<RectTransform>();
            createdCount++;
            return rt;
        }

        private static void SetAnchors(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
        }

        private static void WireField(SerializedObject so, string fieldName, Object obj, ref int count)
        {
            if (obj == null) return;
            var prop = so.FindProperty(fieldName);
            if (prop == null) return;

            // Handle both Component and GameObject references
            if (obj is Component comp && prop.propertyType == SerializedPropertyType.ObjectReference)
            {
                // If the field expects a RectTransform and we have a Component, get the RT
                prop.objectReferenceValue = obj;
            }
            else
            {
                prop.objectReferenceValue = obj;
            }
            count++;
        }

        /// <summary>
        /// Ensures a PNG at the given path is imported as Sprite (2D and UI).
        /// Sets 9-slice borders if is9Slice is true.
        /// </summary>
        private static void EnsureSpriteImport(string assetPath, bool is9Slice)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return; // file doesn't exist yet

            bool changed = false;

            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }

            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }

            // Set 9-slice borders for bubble and nameplate
            if (is9Slice)
            {
                var currentBorder = importer.spriteBorder;
                if (currentBorder == Vector4.zero)
                {
                    // Read texture dimensions to set proportional borders
                    // Default: 40px for bubble (512px wide), 48px for nameplate
                    importer.spriteBorder = assetPath.Contains("nameplate")
                        ? new Vector4(48f, 8f, 48f, 8f)
                        : new Vector4(40f, 40f, 40f, 40f);
                    changed = true;
                }
            }

            // Mobile compression
            var platformSettings = importer.GetPlatformTextureSettings("Android");
            if (!platformSettings.overridden)
            {
                platformSettings.overridden = true;
                platformSettings.maxTextureSize = assetPath.Contains("bg") ? 1024 : 512;
                platformSettings.format = TextureImporterFormat.ASTC_6x6;
                importer.SetPlatformTextureSettings(platformSettings);
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
                Debug.Log($"[HostessSetup] Reimported {assetPath} as Sprite");
            }
        }
    }
}

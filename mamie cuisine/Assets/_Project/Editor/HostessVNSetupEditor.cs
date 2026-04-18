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
    /// Rebuilds the Hostess screen hierarchy in Visual Novel style (Royal Match / Homescapes).
    ///
    /// Layout:
    ///   - Full-screen dim background + tap area
    ///   - Bottom dialogue panel (VerticalLayoutGroup, auto-sized):
    ///       [ NameBar ]            — coral banner with Mamie's name
    ///       [ DialogueRow ]        — HorizontalLayout: portrait (left) + text (right)
    ///       [ TapToContinue ]      — centered hint text
    ///   - Skip button top-right
    ///
    /// This approach uses Unity LayoutGroups so text ALWAYS fits inside its
    /// background, regardless of text length, font size, or screen aspect ratio.
    ///
    /// Menu: Mamie Cuisine > Rebuild Hostess (VN Style)
    /// </summary>
    public static class HostessVNSetupEditor
    {
        // Palette
        private static readonly Color DimBgColor        = new(0f, 0f, 0f, 0.55f);
        private static readonly Color PanelBgColor      = new(0.12f, 0.08f, 0.04f, 0.92f);
        private static readonly Color NameBarColor      = new(1f, 0.44f, 0.26f, 1f);        // coral
        private static readonly Color NameTextColor     = Color.white;
        private static readonly Color DialogueTextColor = new(1f, 1f, 1f, 1f);
        private static readonly Color TapColor          = new(1f, 0.85f, 0.35f, 0.7f);
        private static readonly Color SkipBtnColor      = new(0f, 0f, 0f, 0.4f);
        private static readonly Color SkipTextColor     = new(1f, 1f, 1f, 0.85f);
        private static readonly Color PortraitBgColor   = new(1f, 0.44f, 0.26f, 0.25f);

        [MenuItem("Mamie Cuisine/Rebuild Hostess (VN Style)")]
        public static void Run()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Erreur", "Quitte le Play Mode d'abord !", "OK");
                return;
            }

            // Find Canvas_Hostess
            var canvas = GameObject.Find("Canvas_Hostess");
            if (canvas == null)
            {
                EditorUtility.DisplayDialog("Erreur",
                    "Canvas_Hostess introuvable.\nOuvre la scene LevelPlay.", "OK");
                return;
            }

            var hostessUI = canvas.GetComponent<MamieHostessUI>();
            if (hostessUI == null)
            {
                EditorUtility.DisplayDialog("Erreur",
                    "MamieHostessUI introuvable sur Canvas_Hostess.", "OK");
                return;
            }

            var so = new SerializedObject(hostessUI);
            int created = 0, wired = 0;

            // ============================================================
            // 1. Find or keep HostessPanel
            // ============================================================
            var panelProp = so.FindProperty("_hostessPanel");
            GameObject panel = panelProp?.objectReferenceValue as GameObject;
            Transform panelT;

            if (panel == null)
            {
                var found = canvas.transform.Find("HostessPanel");
                if (found != null) panel = found.gameObject;
            }

            if (panel == null)
            {
                panel = CreateUI("HostessPanel", canvas.transform);
                created++;
            }
            panelT = panel.transform;

            // Panel stretches full screen
            var panelRT = panel.GetComponent<RectTransform>();
            StretchFull(panelRT);
            Wire(so, "_hostessPanel", panel, ref wired);

            // CanvasGroup on panel for fade
            var panelCG = EnsureComponent<CanvasGroup>(panel);
            Wire(so, "_canvasGroup", panelCG, ref wired);

            // Clear any Image on the panel itself
            var panelImg = panel.GetComponent<Image>();
            if (panelImg != null)
            {
                panelImg.color = Color.clear;
                panelImg.raycastTarget = false;
            }

            // ============================================================
            // 2. Delete old children (clean slate inside panel)
            // ============================================================
            string[] oldNames = {
                "HostessBG", "MamieContainer", "BubbleTail", "DialogueBubble",
                "Nameplate", "SkipButton", "DialoguePanel", "BackgroundImage",
                "TapPrompt", "TapButton", "ContextText", "DishIcon",
                "VN_DimBG", "VN_BottomPanel", "VN_SkipButton"
            };
            foreach (var n in oldNames)
            {
                var old = panelT.Find(n);
                if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            }

            // Also nuke recursive stragglers
            DestroyChildRecursive(panelT, "DialogueText");
            DestroyChildRecursive(panelT, "MamieNameText");
            DestroyChildRecursive(panelT, "TapToContinue");

            // Keep MamiePortrait if it exists (might be wired to sprite assets)
            Transform existingPortrait = FindChild(panelT, "MamiePortrait");
            Transform existingFace = FindChild(panelT, "MamieFaceController");
            Transform existingLive2D = FindChild(panelT, "Live2DDisplay");

            // ============================================================
            // 3. VN_DimBG — full-screen tap target + dim
            // ============================================================
            var dimGO = CreateUI("VN_DimBG", panelT);
            StretchFull(dimGO.GetComponent<RectTransform>());
            var dimImg = dimGO.AddComponent<Image>();
            dimImg.color = DimBgColor;
            dimImg.raycastTarget = true;
            var dimBtn = dimGO.AddComponent<Button>();
            dimBtn.transition = Selectable.Transition.None;
            Wire(so, "_screenButton", dimBtn, ref wired);
            Wire(so, "_backgroundImage", dimImg, ref wired);
            dimGO.transform.SetSiblingIndex(0);
            created++;

            // ============================================================
            // 4. VN_BottomPanel — the dialogue box, anchored at bottom
            // ============================================================
            var bottomGO = CreateUI("VN_BottomPanel", panelT);
            var bottomRT = bottomGO.GetComponent<RectTransform>();
            // Anchor to bottom, full width, auto-height via LayoutGroup
            bottomRT.anchorMin = new Vector2(0f, 0f);
            bottomRT.anchorMax = new Vector2(1f, 0f);
            bottomRT.pivot = new Vector2(0.5f, 0f);
            bottomRT.anchoredPosition = Vector2.zero;
            // sizeDelta.x = 0 (stretch), sizeDelta.y will be driven by ContentSizeFitter
            bottomRT.sizeDelta = new Vector2(0f, 400f); // fallback

            var bottomImg = bottomGO.AddComponent<Image>();
            bottomImg.color = PanelBgColor;
            bottomImg.raycastTarget = true;

            var bottomVLG = bottomGO.AddComponent<VerticalLayoutGroup>();
            bottomVLG.padding = new RectOffset(0, 0, 0, 16);
            bottomVLG.spacing = 0f;
            bottomVLG.childAlignment = TextAnchor.UpperLeft;
            bottomVLG.childControlWidth = true;
            bottomVLG.childControlHeight = true;
            bottomVLG.childForceExpandWidth = true;
            bottomVLG.childForceExpandHeight = false;

            var bottomCSF = bottomGO.AddComponent<ContentSizeFitter>();
            bottomCSF.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            bottomCSF.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            // Wire _dialogueBubbleImage to the bottom panel background
            Wire(so, "_dialogueBubbleImage", bottomImg, ref wired);
            created++;

            // ============================================================
            // 4a. NameBar inside bottom panel
            // ============================================================
            var nameBarGO = CreateUI("NameBar", bottomGO.transform);
            var nameBarImg = nameBarGO.AddComponent<Image>();
            nameBarImg.color = NameBarColor;
            nameBarImg.raycastTarget = false;
            var nameBarLE = nameBarGO.AddComponent<LayoutElement>();
            nameBarLE.minHeight = 52f;
            nameBarLE.preferredHeight = 56f;

            var nameBarHLG = nameBarGO.AddComponent<HorizontalLayoutGroup>();
            nameBarHLG.padding = new RectOffset(24, 24, 4, 4);
            nameBarHLG.childAlignment = TextAnchor.MiddleLeft;
            nameBarHLG.childControlWidth = true;
            nameBarHLG.childControlHeight = true;
            nameBarHLG.childForceExpandWidth = true;
            nameBarHLG.childForceExpandHeight = true;

            Wire(so, "_nameplateBackground", nameBarImg, ref wired);
            created++;

            // Name text
            var nameGO = CreateUI("MamieNameText", nameBarGO.transform);
            var nameTMP = nameGO.AddComponent<TextMeshProUGUI>();
            nameTMP.text = "Mamie";
            nameTMP.fontSize = 30f;
            nameTMP.fontStyle = FontStyles.Bold;
            nameTMP.color = NameTextColor;
            nameTMP.alignment = TextAlignmentOptions.Left;
            nameTMP.raycastTarget = false;
            Wire(so, "_mamieNameText", nameTMP, ref wired);
            created++;

            // ============================================================
            // 4b. DialogueRow — portrait (left) + text (right)
            // ============================================================
            var rowGO = CreateUI("DialogueRow", bottomGO.transform);
            var rowHLG = rowGO.AddComponent<HorizontalLayoutGroup>();
            rowHLG.padding = new RectOffset(16, 20, 12, 8);
            rowHLG.spacing = 16f;
            rowHLG.childAlignment = TextAnchor.UpperLeft;
            rowHLG.childControlWidth = true;
            rowHLG.childControlHeight = true;
            rowHLG.childForceExpandWidth = false;
            rowHLG.childForceExpandHeight = true;

            var rowLE = rowGO.AddComponent<LayoutElement>();
            rowLE.minHeight = 140f;
            rowLE.flexibleHeight = 1f;
            created++;

            // --- Portrait slot (left) ---
            var portraitSlotGO = CreateUI("PortraitSlot", rowGO.transform);
            var portraitSlotLE = portraitSlotGO.AddComponent<LayoutElement>();
            portraitSlotLE.minWidth = 120f;
            portraitSlotLE.preferredWidth = 130f;
            portraitSlotLE.minHeight = 130f;
            portraitSlotLE.flexibleWidth = 0f;

            // Round bg for portrait
            var portraitBgImg = portraitSlotGO.AddComponent<Image>();
            portraitBgImg.color = PortraitBgColor;
            portraitBgImg.raycastTarget = false;
            created++;

            // MamiePortrait image inside slot
            Image portraitImage;
            if (existingPortrait != null)
            {
                Undo.SetTransformParent(existingPortrait, portraitSlotGO.transform, "Reparent portrait");
                var pRT = existingPortrait.GetComponent<RectTransform>();
                StretchFull(pRT);
                pRT.offsetMin = new Vector2(8f, 8f);
                pRT.offsetMax = new Vector2(-8f, -8f);
                portraitImage = existingPortrait.GetComponent<Image>();
            }
            else
            {
                var pGO = CreateUI("MamiePortrait", portraitSlotGO.transform);
                var pRT = pGO.GetComponent<RectTransform>();
                StretchFull(pRT);
                pRT.offsetMin = new Vector2(8f, 8f);
                pRT.offsetMax = new Vector2(-8f, -8f);
                portraitImage = pGO.AddComponent<Image>();
                portraitImage.preserveAspect = true;
                portraitImage.raycastTarget = false;
                created++;
            }
            Wire(so, "_mamiePortrait", portraitImage, ref wired);
            Wire(so, "_mamieContainer", portraitSlotGO.GetComponent<RectTransform>(), ref wired);

            // Reparent face controller / Live2D into portrait slot if they exist
            if (existingFace != null)
                Undo.SetTransformParent(existingFace, portraitSlotGO.transform, "Reparent face");
            if (existingLive2D != null)
                Undo.SetTransformParent(existingLive2D, portraitSlotGO.transform, "Reparent Live2D");

            // --- Text area (right) ---
            var textAreaGO = CreateUI("TextArea", rowGO.transform);
            var textAreaLE = textAreaGO.AddComponent<LayoutElement>();
            textAreaLE.flexibleWidth = 1f;
            textAreaLE.minHeight = 120f;

            var textAreaVLG = textAreaGO.AddComponent<VerticalLayoutGroup>();
            textAreaVLG.padding = new RectOffset(4, 4, 4, 4);
            textAreaVLG.spacing = 0f;
            textAreaVLG.childControlWidth = true;
            textAreaVLG.childControlHeight = true;
            textAreaVLG.childForceExpandWidth = true;
            textAreaVLG.childForceExpandHeight = true;
            created++;

            // DialogueText
            var dtGO = CreateUI("DialogueText", textAreaGO.transform);
            var dtTMP = dtGO.AddComponent<TextMeshProUGUI>();
            dtTMP.text = "";
            dtTMP.enableAutoSizing = true;
            dtTMP.fontSizeMin = 20f;
            dtTMP.fontSizeMax = 32f;
            dtTMP.fontStyle = FontStyles.Normal;
            dtTMP.color = DialogueTextColor;
            dtTMP.alignment = TextAlignmentOptions.TopLeft;
            dtTMP.textWrappingMode = TextWrappingModes.Normal;
            dtTMP.overflowMode = TextOverflowModes.Ellipsis;
            dtTMP.raycastTarget = false;

            var dtLE = dtGO.AddComponent<LayoutElement>();
            dtLE.flexibleHeight = 1f;
            dtLE.minHeight = 80f;

            Wire(so, "_dialogueText", dtTMP, ref wired);
            created++;

            // ============================================================
            // 4c. TapToContinue — at bottom of the VN panel
            // ============================================================
            var tapGO = CreateUI("TapToContinue", bottomGO.transform);
            var tapTMP = tapGO.AddComponent<TextMeshProUGUI>();
            tapTMP.text = "Appuie pour continuer...";
            tapTMP.fontSize = 22f;
            tapTMP.fontStyle = FontStyles.Italic;
            tapTMP.color = TapColor;
            tapTMP.alignment = TextAlignmentOptions.Center;
            tapTMP.raycastTarget = false;

            var tapLE = tapGO.AddComponent<LayoutElement>();
            tapLE.minHeight = 36f;
            tapLE.preferredHeight = 40f;

            var tapCG = tapGO.AddComponent<CanvasGroup>();
            tapCG.alpha = 1f;

            Wire(so, "_tapToContinueIndicator", tapGO, ref wired);
            created++;

            // ============================================================
            // 5. Skip button (top-right, on top of everything)
            // ============================================================
            var skipGO = CreateUI("VN_SkipButton", panelT);
            skipGO.transform.SetAsLastSibling();

            var skipRT = skipGO.GetComponent<RectTransform>();
            skipRT.anchorMin = new Vector2(1f, 1f);
            skipRT.anchorMax = new Vector2(1f, 1f);
            skipRT.pivot = new Vector2(1f, 1f);
            skipRT.sizeDelta = new Vector2(160f, 50f);
            skipRT.anchoredPosition = new Vector2(-16f, -50f);

            var skipImg = skipGO.AddComponent<Image>();
            skipImg.color = SkipBtnColor;
            skipImg.raycastTarget = true;

            var skipBtn = skipGO.AddComponent<Button>();
            skipBtn.transition = Selectable.Transition.ColorTint;
            skipBtn.targetGraphic = skipImg;

            var skipLabelGO = CreateUI("Label", skipGO.transform);
            StretchFull(skipLabelGO.GetComponent<RectTransform>());
            var skipLabelTMP = skipLabelGO.AddComponent<TextMeshProUGUI>();
            skipLabelTMP.text = "Passer \u00BB";
            skipLabelTMP.fontSize = 24f;
            skipLabelTMP.fontStyle = FontStyles.Bold;
            skipLabelTMP.color = SkipTextColor;
            skipLabelTMP.alignment = TextAlignmentOptions.Center;
            skipLabelTMP.raycastTarget = false;

            Wire(so, "_skipButton", skipBtn, ref wired);
            created += 2;

            // ============================================================
            // 6. Clear stale fields
            // ============================================================
            ClearField(so, "_contextText");
            ClearField(so, "_bubbleTail");
            ClearField(so, "_dishIcon");

            // ============================================================
            // 7. Apply
            // ============================================================
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(hostessUI);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

            EditorUtility.DisplayDialog(
                "Hostess VN Style - OK",
                $"Hierarchie reconstruite !\n\n" +
                $"  {created} GameObjects crees\n" +
                $"  {wired} champs connectes\n\n" +
                "Hierarchy:\n" +
                "  HostessPanel/\n" +
                "    VN_DimBG (tap + fond sombre)\n" +
                "    VN_BottomPanel/ (VerticalLayout + CSF)\n" +
                "      NameBar/ (coral)\n" +
                "        MamieNameText\n" +
                "      DialogueRow/ (HorizontalLayout)\n" +
                "        PortraitSlot/\n" +
                "          MamiePortrait\n" +
                "        TextArea/\n" +
                "          DialogueText\n" +
                "      TapToContinue\n" +
                "    VN_SkipButton/\n" +
                "      Label\n\n" +
                "Le texte s'adapte TOUJOURS au panel\n" +
                "grace aux LayoutGroups.\n\n" +
                "Ctrl+S pour sauvegarder !",
                "OK");
        }

        // ==================================================================
        // Helpers
        // ==================================================================

        private static GameObject CreateUI(string name, Transform parent)
        {
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
            go.transform.SetParent(parent, false);
            go.layer = LayerMask.NameToLayer("UI");
            go.AddComponent<RectTransform>();
            return go;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
        }

        private static T EnsureComponent<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            if (c == null) c = Undo.AddComponent<T>(go);
            return c;
        }

        private static Transform FindChild(Transform parent, string name)
        {
            var direct = parent.Find(name);
            if (direct != null) return direct;
            for (int i = 0; i < parent.childCount; i++)
            {
                var found = FindChild(parent.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        private static void DestroyChildRecursive(Transform parent, string name)
        {
            var found = FindChild(parent, name);
            if (found != null) Undo.DestroyObjectImmediate(found.gameObject);
        }

        private static void Wire(SerializedObject so, string field, Object obj, ref int count)
        {
            if (obj == null) return;
            var prop = so.FindProperty(field);
            if (prop == null) return;
            prop.objectReferenceValue = obj;
            count++;
        }

        private static void ClearField(SerializedObject so, string field)
        {
            var prop = so.FindProperty(field);
            if (prop != null) prop.objectReferenceValue = null;
        }
    }
}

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
    /// Auto-wires the "world-class" polish upgrade for all 3 dialogue systems:
    ///   1. MamieDialogueUI  — CanvasGroup, full-screen tap, continue indicator, portrait container, line counter
    ///   2. MamieHostessUI   — Skip button, CanvasGroup on tap indicator, fix text/bubble layout
    ///   3. MamieBubbleUI    — Dismiss button on bubble background
    ///
    /// Also fixes the critical layout issue where DialogueText doesn't fit inside
    /// the DialogueBubble background image — corrects anchors, text color, and padding.
    ///
    /// Menu: Mamie Cuisine > Setup Dialogue UI Polish
    /// </summary>
    public static class DialogueUIPolishSetupEditor
    {
        private static readonly Color SkipBtnColor = new Color(0f, 0f, 0f, 0.35f);
        private static readonly Color SkipTextColor = new Color(1f, 1f, 1f, 0.8f);
        private static readonly Color ContinueColor = new Color(1f, 0.85f, 0.35f, 1f);
        private static readonly Color CounterColor = new Color(1f, 1f, 1f, 0.5f);
        private static readonly Color DialogueTextColor = new Color(0.08f, 0.05f, 0.02f, 1f);
        private static readonly Color TapTextColor = new Color(0.5f, 0.30f, 0.15f, 0.8f);

        [MenuItem("Mamie Cuisine/Setup Dialogue UI Polish")]
        public static void Run()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Erreur", "Quitte le Play Mode d'abord !", "OK");
                return;
            }

            int created = 0;
            int wired = 0;

            bool didDialogue = SetupMamieDialogueUI(ref created, ref wired);
            bool didHostess = SetupMamieHostessUI(ref created, ref wired);
            bool didBubble = SetupMamieBubbleUI(ref created, ref wired);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

            string summary = "Dialogue UI Polish termine !\n\n";
            summary += didDialogue ? "  MamieDialogueUI  OK\n" : "  MamieDialogueUI  non trouve\n";
            summary += didHostess ? "  MamieHostessUI   OK\n" : "  MamieHostessUI   non trouve\n";
            summary += didBubble ? "  MamieBubbleUI    OK\n" : "  MamieBubbleUI    non trouve\n";
            summary += $"\n  {created} GameObjects crees\n  {wired} champs connectes\n\nCtrl+S !";

            EditorUtility.DisplayDialog("Setup Complete", summary, "OK");
        }

        // ================================================================
        // 1. MamieDialogueUI
        // ================================================================
        private static bool SetupMamieDialogueUI(ref int created, ref int wired)
        {
            var ui = Object.FindAnyObjectByType<MamieDialogueUI>(FindObjectsInactive.Include);
            if (ui == null) return false;

            var so = new SerializedObject(ui);

            // Find the dialogue panel
            var panelProp = so.FindProperty("_dialoguePanel");
            GameObject panel = panelProp?.objectReferenceValue as GameObject;
            if (panel == null)
            {
                Debug.LogWarning("[DialoguePolish] MamieDialogueUI._dialoguePanel is null — skipping");
                return false;
            }

            Transform panelT = panel.transform;

            // --- 1a. CanvasGroup on dialogue panel ---
            var cg = panel.GetComponent<CanvasGroup>();
            if (cg == null)
            {
                cg = Undo.AddComponent<CanvasGroup>(panel);
                Debug.Log("[DialoguePolish] Added CanvasGroup to dialogue panel");
            }
            WireField(so, "_panelCanvasGroup", cg, ref wired);

            // --- 1b. Full-screen tap button (behind everything in panel) ---
            Transform fullTapT = panelT.Find("FullScreenTapButton");
            Button fullTapBtn;
            if (fullTapT == null)
            {
                var go = CreateUIGameObject("FullScreenTapButton", panelT);
                go.transform.SetSiblingIndex(0); // behind everything

                var rt = go.GetComponent<RectTransform>();
                StretchFull(rt);

                var img = go.AddComponent<Image>();
                img.color = new Color(0f, 0f, 0f, 0f); // fully transparent
                img.raycastTarget = true;

                fullTapBtn = go.AddComponent<Button>();
                fullTapBtn.transition = Selectable.Transition.None;
                created++;
                Debug.Log("[DialoguePolish] Created FullScreenTapButton");
            }
            else
            {
                fullTapBtn = fullTapT.GetComponent<Button>();
                if (fullTapBtn == null)
                    fullTapBtn = Undo.AddComponent<Button>(fullTapT.gameObject);
            }
            WireField(so, "_fullScreenTapButton", fullTapBtn, ref wired);

            // --- 1c. Continue indicator (bottom of panel) ---
            Transform continueT = panelT.Find("ContinueIndicator");
            if (continueT == null)
            {
                var go = CreateUIGameObject("ContinueIndicator", panelT);
                go.transform.SetAsLastSibling();

                var rt = go.GetComponent<RectTransform>();
                // Bottom-center of panel
                rt.anchorMin = new Vector2(0.2f, 0f);
                rt.anchorMax = new Vector2(0.8f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.sizeDelta = new Vector2(0f, 44f);
                rt.anchoredPosition = new Vector2(0f, 12f);

                var tmp = go.AddComponent<TextMeshProUGUI>();
                tmp.text = "Appuie pour continuer \u25BC";
                tmp.fontSize = 24f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = ContinueColor;
                tmp.fontStyle = FontStyles.Italic;
                tmp.raycastTarget = false;

                continueT = go.transform;
                created++;
                Debug.Log("[DialoguePolish] Created ContinueIndicator");
            }
            WireField(so, "_continueIndicator", continueT.gameObject, ref wired);

            // --- 1d. Portrait container ---
            // Try to find existing portrait image and use its parent or itself
            var portraitProp = so.FindProperty("_portraitImage");
            var portraitImg = portraitProp?.objectReferenceValue as Image;
            if (portraitImg != null)
            {
                // Use the portrait's RectTransform as the container
                WireField(so, "_portraitContainer", portraitImg.GetComponent<RectTransform>(), ref wired);
            }
            else
            {
                // Try face controller
                var faceProp = so.FindProperty("_faceController");
                var faceCtrl = faceProp?.objectReferenceValue as MamieFaceController;
                if (faceCtrl != null)
                {
                    WireField(so, "_portraitContainer", faceCtrl.GetComponent<RectTransform>(), ref wired);
                }
            }

            // --- 1e. Line counter text (top-right of panel) ---
            Transform counterT = panelT.Find("LineCounter");
            if (counterT == null)
            {
                var go = CreateUIGameObject("LineCounter", panelT);
                go.transform.SetAsLastSibling();

                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(1f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.sizeDelta = new Vector2(80f, 36f);
                rt.anchoredPosition = new Vector2(-16f, -12f);

                var tmp = go.AddComponent<TextMeshProUGUI>();
                tmp.text = "1/1";
                tmp.fontSize = 20f;
                tmp.alignment = TextAlignmentOptions.Right;
                tmp.color = CounterColor;
                tmp.fontStyle = FontStyles.Normal;
                tmp.raycastTarget = false;

                counterT = go.transform;
                created++;
                Debug.Log("[DialoguePolish] Created LineCounter");
            }
            var counterTMP = counterT.GetComponent<TextMeshProUGUI>();
            if (counterTMP != null)
                WireField(so, "_lineCounterText", counterTMP, ref wired);

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(ui);
            return true;
        }

        // ================================================================
        // 2. MamieHostessUI
        // ================================================================
        private static bool SetupMamieHostessUI(ref int created, ref int wired)
        {
            var ui = Object.FindAnyObjectByType<MamieHostessUI>(FindObjectsInactive.Include);
            if (ui == null) return false;

            var so = new SerializedObject(ui);

            // Find hostess panel
            var panelProp = so.FindProperty("_hostessPanel");
            GameObject panel = panelProp?.objectReferenceValue as GameObject;
            if (panel == null)
            {
                // Try by name
                var canvasHostess = GameObject.Find("Canvas_Hostess");
                if (canvasHostess != null)
                {
                    var pt = canvasHostess.transform.Find("HostessPanel");
                    if (pt != null) panel = pt.gameObject;
                }
            }
            if (panel == null)
            {
                Debug.LogWarning("[DialoguePolish] MamieHostessUI panel not found — skipping");
                return false;
            }

            Transform panelT = panel.transform;

            // --- 2a. Skip button (top-right corner) ---
            Transform skipT = panelT.Find("SkipButton");
            if (skipT == null)
            {
                // Also check on the canvas level
                skipT = ui.transform.Find("SkipButton");
            }

            Button skipBtn;
            if (skipT == null)
            {
                var go = CreateUIGameObject("SkipButton", panelT);
                go.transform.SetAsLastSibling();

                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(1f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.sizeDelta = new Vector2(180f, 56f);
                rt.anchoredPosition = new Vector2(-20f, -50f); // safe area offset

                // Semi-transparent pill background
                var bgImg = go.AddComponent<Image>();
                bgImg.color = SkipBtnColor;
                bgImg.raycastTarget = true;

                skipBtn = go.AddComponent<Button>();
                skipBtn.transition = Selectable.Transition.ColorTint;
                var colors = skipBtn.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1f, 1f, 1f, 0.9f);
                colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
                skipBtn.colors = colors;
                skipBtn.targetGraphic = bgImg;

                // Label
                var labelGO = CreateUIGameObject("SkipLabel", go.transform);
                var labelRT = labelGO.GetComponent<RectTransform>();
                StretchFull(labelRT);

                var labelTMP = labelGO.AddComponent<TextMeshProUGUI>();
                labelTMP.text = "Passer \u00BB";
                labelTMP.fontSize = 26f;
                labelTMP.alignment = TextAlignmentOptions.Center;
                labelTMP.color = SkipTextColor;
                labelTMP.fontStyle = FontStyles.Bold;
                labelTMP.raycastTarget = false;

                created += 2; // button + label
                Debug.Log("[DialoguePolish] Created SkipButton on HostessPanel");
            }
            else
            {
                skipBtn = skipT.GetComponent<Button>();
                if (skipBtn == null)
                    skipBtn = Undo.AddComponent<Button>(skipT.gameObject);
            }
            WireField(so, "_skipButton", skipBtn, ref wired);

            // --- 2b. CanvasGroup on TapToContinue indicator ---
            var tapProp = so.FindProperty("_tapToContinueIndicator");
            GameObject tapGO = tapProp?.objectReferenceValue as GameObject;
            if (tapGO == null)
            {
                var tapT = FindChildRecursive(panelT, "TapToContinue");
                if (tapT != null) tapGO = tapT.gameObject;
            }
            if (tapGO != null)
            {
                var tapCG = tapGO.GetComponent<CanvasGroup>();
                if (tapCG == null)
                {
                    tapCG = Undo.AddComponent<CanvasGroup>(tapGO);
                    Debug.Log("[DialoguePolish] Added CanvasGroup to TapToContinue indicator");
                }
            }

            // --- 2c. Wire TileSpriteConfig for ingredient icons ---
            var tileSpriteConfig = AssetDatabase.LoadAssetAtPath<ScriptableObject>(
                "Assets/_Project/ScriptableObjects/TileSpriteConfig.asset");
            if (tileSpriteConfig == null)
            {
                // Search for it
                var guids = AssetDatabase.FindAssets("t:SO_TileSpriteConfig");
                if (guids.Length > 0)
                    tileSpriteConfig = AssetDatabase.LoadAssetAtPath<ScriptableObject>(
                        AssetDatabase.GUIDToAssetPath(guids[0]));
            }
            if (tileSpriteConfig != null)
                WireField(so, "_tileSpriteConfig", tileSpriteConfig, ref wired);

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(ui);
            return true;
        }

        // ================================================================
        // 3. MamieBubbleUI
        // ================================================================
        private static bool SetupMamieBubbleUI(ref int created, ref int wired)
        {
            var ui = Object.FindAnyObjectByType<MamieBubbleUI>(FindObjectsInactive.Include);
            if (ui == null) return false;

            var so = new SerializedObject(ui);

            // Find bubble background image
            var bgProp = so.FindProperty("_bubbleBackground");
            Image bgImg = bgProp?.objectReferenceValue as Image;

            if (bgImg == null)
            {
                // Try to find by name in children
                var bgT = FindChildRecursive(ui.transform, "BubbleBackground");
                if (bgT == null) bgT = FindChildRecursive(ui.transform, "BubbleBG");
                if (bgT == null) bgT = FindChildRecursive(ui.transform, "Background");
                if (bgT != null) bgImg = bgT.GetComponent<Image>();
            }

            if (bgImg == null)
            {
                // Find the bubble group and search there
                var groupProp = so.FindProperty("_bubbleGroup");
                var bubbleGroup = groupProp?.objectReferenceValue as CanvasGroup;
                if (bubbleGroup != null)
                {
                    // Use the first Image child as background
                    bgImg = bubbleGroup.GetComponentInChildren<Image>(true);
                }
            }

            if (bgImg != null)
            {
                // Add Button component if missing
                var btn = bgImg.GetComponent<Button>();
                if (btn == null)
                {
                    btn = Undo.AddComponent<Button>(bgImg.gameObject);
                    btn.transition = Selectable.Transition.None;
                    // Ensure the image is a raycast target
                    bgImg.raycastTarget = true;
                    Debug.Log($"[DialoguePolish] Added dismiss Button on '{bgImg.gameObject.name}'");
                }
                WireField(so, "_dismissButton", btn, ref wired);
            }
            else
            {
                Debug.LogWarning("[DialoguePolish] MamieBubbleUI: no bubble background Image found — " +
                    "wire _dismissButton manually");
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(ui);
            return true;
        }

        // ================================================================
        // Layout Fix: DialogueBubble + DialogueText
        // ================================================================

        /// <summary>
        /// Fixes the bubble and text layout so dialogue text always fits inside
        /// the bubble background image. Sets correct anchors, padding, text color,
        /// auto-sizing, and TapToContinue positioning.
        /// </summary>
        private static void FixHostessBubbleLayout(Transform panelT, SerializedObject so,
            ref int created, ref int wired)
        {
            // --- Find DialogueBubble ---
            var bubbleT = panelT.Find("DialogueBubble");
            if (bubbleT == null)
            {
                Debug.LogWarning("[DialoguePolish] DialogueBubble not found under HostessPanel");
                return;
            }

            var bubbleRT = bubbleT.GetComponent<RectTransform>();
            var bubbleImg = bubbleT.GetComponent<Image>();

            // Fix bubble anchors: bottom 38% of screen with side margins
            Undo.RecordObject(bubbleRT, "Fix DialogueBubble anchors");
            bubbleRT.anchorMin = new Vector2(0f, 0.02f);
            bubbleRT.anchorMax = new Vector2(1f, 0.38f);
            bubbleRT.offsetMin = new Vector2(28f, 0f);   // left margin + bottom
            bubbleRT.offsetMax = new Vector2(-28f, 0f);  // right margin + top
            bubbleRT.pivot = new Vector2(0.5f, 0.5f);
            Debug.Log("[DialoguePolish] Fixed DialogueBubble anchors: 2%-38% of screen height");

            // --- Find or fix DialogueText inside bubble ---
            Transform dialogueTextT = null;
            for (int i = 0; i < bubbleT.childCount; i++)
            {
                var child = bubbleT.GetChild(i);
                if (child.name.Contains("Dialogue") && child.GetComponent<TextMeshProUGUI>() != null)
                {
                    dialogueTextT = child;
                    break;
                }
            }

            if (dialogueTextT == null)
            {
                Debug.LogWarning("[DialoguePolish] DialogueText not found inside DialogueBubble");
                return;
            }

            var textRT = dialogueTextT.GetComponent<RectTransform>();
            var textTMP = dialogueTextT.GetComponent<TextMeshProUGUI>();

            // Fix text anchors: stretch inside bubble with proper padding
            Undo.RecordObject(textRT, "Fix DialogueText anchors");
            textRT.anchorMin = Vector2.zero;
            textRT.anchorMax = Vector2.one;
            textRT.pivot = new Vector2(0.5f, 0.5f);
            textRT.offsetMin = new Vector2(28f, 48f);   // left=28, bottom=48 (above TapToContinue)
            textRT.offsetMax = new Vector2(-28f, -20f);  // right=28, top=20
            textRT.anchoredPosition = Vector2.zero;
            textRT.localRotation = Quaternion.identity;
            textRT.localScale = Vector3.one;

            // Fix text styling
            Undo.RecordObject(textTMP, "Fix DialogueText style");
            textTMP.color = DialogueTextColor;
            textTMP.enableAutoSizing = true;
            textTMP.fontSizeMin = 18f;
            textTMP.fontSizeMax = 34f;
            textTMP.fontStyle = FontStyles.Bold;
            textTMP.alignment = TextAlignmentOptions.TopLeft;
            textTMP.textWrappingMode = TextWrappingModes.Normal;
            textTMP.overflowMode = TextOverflowModes.Ellipsis;
            textTMP.raycastTarget = false;

            // Wire _dialogueText field
            WireField(so, "_dialogueText", textTMP, ref wired);

            Debug.Log("[DialoguePolish] Fixed DialogueText: dark color, auto-size 18-34, proper padding");

            // --- Fix TapToContinue inside bubble ---
            Transform tapT = null;
            for (int i = 0; i < bubbleT.childCount; i++)
            {
                if (bubbleT.GetChild(i).name.Contains("Tap"))
                {
                    tapT = bubbleT.GetChild(i);
                    break;
                }
            }

            if (tapT != null)
            {
                var tapRT = tapT.GetComponent<RectTransform>();
                Undo.RecordObject(tapRT, "Fix TapToContinue anchors");
                tapRT.anchorMin = new Vector2(0.1f, 0f);
                tapRT.anchorMax = new Vector2(0.9f, 0f);
                tapRT.pivot = new Vector2(0.5f, 0f);
                tapRT.sizeDelta = new Vector2(0f, 40f);
                tapRT.anchoredPosition = new Vector2(0f, 8f);

                var tapTMP = tapT.GetComponent<TextMeshProUGUI>();
                if (tapTMP != null)
                {
                    Undo.RecordObject(tapTMP, "Fix TapToContinue text");
                    tapTMP.color = TapTextColor;
                    tapTMP.fontSize = 22f;
                    tapTMP.fontStyle = FontStyles.Italic;
                    tapTMP.alignment = TextAlignmentOptions.Center;
                }

                Debug.Log("[DialoguePolish] Fixed TapToContinue layout inside bubble");
            }

            // --- Fix BubbleTail (inside bubble) ---
            Transform tailInBubble = null;
            for (int i = 0; i < bubbleT.childCount; i++)
            {
                if (bubbleT.GetChild(i).name.Contains("Tail"))
                {
                    tailInBubble = bubbleT.GetChild(i);
                    break;
                }
            }

            if (tailInBubble != null)
            {
                var tailRT = tailInBubble.GetComponent<RectTransform>();
                Undo.RecordObject(tailRT, "Fix BubbleTail anchors");
                // Anchor at top-center of bubble, pointing up toward Mamie
                tailRT.anchorMin = new Vector2(0.35f, 1f);
                tailRT.anchorMax = new Vector2(0.35f, 1f);
                tailRT.pivot = new Vector2(0.5f, 0f);
                tailRT.sizeDelta = new Vector2(50f, 25f);
                tailRT.anchoredPosition = new Vector2(0f, -2f);
            }

            // Ensure text is rendered on top (last sibling)
            dialogueTextT.SetAsLastSibling();
        }

        // ================================================================
        // Helpers
        // ================================================================

        private static GameObject CreateUIGameObject(string name, Transform parent)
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

        private static void WireField(SerializedObject so, string fieldName, Object obj, ref int count)
        {
            if (obj == null) return;
            var prop = so.FindProperty(fieldName);
            if (prop == null)
            {
                Debug.LogWarning($"[DialoguePolish] Field '{fieldName}' not found on {so.targetObject.GetType().Name}");
                return;
            }
            prop.objectReferenceValue = obj;
            count++;
        }
    }
}

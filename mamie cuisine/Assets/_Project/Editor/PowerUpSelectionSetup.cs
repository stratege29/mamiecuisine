using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Data;
using MamieCuisine.UI;
using MamieCuisine.Gameplay;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Creates the PowerUpSelection section and wires all references.
    /// Layout uses anchor-based stretching to fill ~80% of screen height.
    ///
    /// Menu: Mamie Cuisine > Setup PowerUp Selection UI
    /// </summary>
    public static class PowerUpSelectionSetup
    {
        // Palette
        static readonly Color C_BG         = new(0.08f, 0.07f, 0.05f, 0.97f);
        static readonly Color C_HEADER     = new(0.14f, 0.12f, 0.09f, 1f);
        static readonly Color C_GOLD       = new(0.95f, 0.78f, 0.20f);
        static readonly Color C_WHITE      = new(0.93f, 0.93f, 0.93f);
        static readonly Color C_DIM        = new(0.55f, 0.53f, 0.50f);
        static readonly Color C_SLOT       = new(0.16f, 0.14f, 0.11f);
        static readonly Color C_BORDER     = new(0.28f, 0.25f, 0.20f);
        static readonly Color C_CONTINUE   = new(0.20f, 0.72f, 0.30f);
        static readonly Color C_SKIP       = new(0.30f, 0.28f, 0.25f);
        static readonly Color C_LEG_LABEL  = new(0.80f, 0.50f, 0.90f);
        static readonly Color C_CAURIS_BG  = new(0.20f, 0.17f, 0.10f);
        static readonly Color C_EQUIPPED   = new(0.12f, 0.10f, 0.08f);
        static readonly Color C_EQ_BORDER  = new(0.40f, 0.35f, 0.25f);
        static readonly Color C_EQ_EMPTY   = new(0.25f, 0.22f, 0.18f);

        static readonly Color[] PU_COLORS = {
            new(0.30f,0.78f,0.40f), new(0.90f,0.40f,0.20f), new(0.40f,0.60f,0.90f),
            new(0.92f,0.85f,0.30f), new(0.65f,0.45f,0.25f), new(0.65f,0.65f,0.65f),
            new(0.95f,0.75f,0.50f), new(0.45f,0.78f,0.90f), new(0.90f,0.30f,0.50f),
        };
        static readonly string[] PU_NAMES = {
            "Pousse-pousse","Allume-feu","Melangeur",
            "Oeil de Mamie","Panier d'avance","Pilon",
            "Main de Mamie","Sablier","Derniere Chance"
        };
        static readonly string[] PU_STAGES = {
            "Marche","Cuisine","Cuisine",
            "M+C","Marche","M+C",
            "M+C","Cuisine","Cuisine"
        };
        static readonly string[] LEG_NAMES = {"Adjovan","Kankankan","Sel du Village"};
        static readonly Color[] LEG_COLORS = {
            new(0.95f,0.85f,0.30f), new(0.90f,0.30f,0.20f), new(0.45f,0.88f,0.55f),
        };

        [MenuItem("Mamie Cuisine/Setup PowerUp Selection UI")]
        public static void Run()
        {
            var lfm = Object.FindFirstObjectByType<LevelFlowManager>();
            if (lfm == null) { EditorUtility.DisplayDialog("Erreur","LevelFlowManager introuvable.","OK"); return; }

            var old = lfm.transform.Find("PowerUpSelectionSection");
            if (old != null)
            {
                if (!EditorUtility.DisplayDialog("Recreer?","PowerUpSelectionSection existe. Recreer?","Oui","Annuler")) return;
                Undo.DestroyObjectImmediate(old.gameObject);
            }

            // ── Root Canvas ──
            var root = new GameObject("PowerUpSelectionSection");
            Undo.RegisterCreatedObjectUndo(root, "Create PowerUpSelection");
            root.transform.SetParent(lfm.transform, false);
            root.SetActive(false);

            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            // BG
            var bg = Panel(root.transform, "Background", C_BG, true);
            Stretch(bg);

            // ── Main content: anchored 5%-95% horizontally, 5%-95% vertically (80% of screen) ──
            var main = new GameObject("MainContent");
            main.transform.SetParent(bg.transform, false);
            var mainR = main.AddComponent<RectTransform>();
            mainR.anchorMin = new Vector2(0.03f, 0.02f);
            mainR.anchorMax = new Vector2(0.97f, 0.98f);
            mainR.offsetMin = Vector2.zero;
            mainR.offsetMax = Vector2.zero;

            // Vertical layout for main content
            var vlg = main.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.spacing = 16;
            vlg.padding = new RectOffset(0, 0, 12, 12);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // ════════════════════════════════════════════
            // 1. HEADER BAR (title + cauris)
            // ════════════════════════════════════════════
            var header = Panel(main.transform, "HeaderBar", C_HEADER);
            header.AddComponent<LayoutElement>().preferredHeight = 100;

            var titleGO = Txt(header.transform, "Title", "PREPARATION", 34, FontStyle.Bold, C_GOLD, TextAnchor.MiddleCenter);
            Anchor(titleGO, 0, 0.40f, 0.75f, 1, 0, 0);

            var subGO = Txt(header.transform, "Subtitle", "Choisis tes power-ups", 16, FontStyle.Italic, C_DIM, TextAnchor.MiddleCenter);
            Anchor(subGO, 0, 0, 0.75f, 0.40f, 0, 0);

            // Cauris box (right side of header)
            var caurisBox = Panel(header.transform, "CaurisBox", C_CAURIS_BG);
            var cbR = caurisBox.GetComponent<RectTransform>();
            cbR.anchorMin = new Vector2(0.72f, 0.20f);
            cbR.anchorMax = new Vector2(0.98f, 0.80f);
            cbR.offsetMin = Vector2.zero;
            cbR.offsetMax = Vector2.zero;

            Txt(caurisBox.transform, "CaurisIcon", "\u25C6", 20, FontStyle.Bold, C_GOLD, TextAnchor.MiddleCenter)
                .GetComponent<RectTransform>().Apply(r => { r.anchorMin=new Vector2(0,0); r.anchorMax=new Vector2(0.2f,1); r.offsetMin=Vector2.zero; r.offsetMax=Vector2.zero; });

            var caurisTxt = Txt(caurisBox.transform, "CaurisText", "---", 22, FontStyle.Bold, C_GOLD, TextAnchor.MiddleRight);
            var ctR = caurisTxt.GetComponent<RectTransform>();
            ctR.anchorMin = new Vector2(0.2f, 0);
            ctR.anchorMax = Vector2.one;
            ctR.offsetMin = Vector2.zero;
            ctR.offsetMax = new Vector2(-8, 0);

            // ════════════════════════════════════════════
            // 2. POWER-UPS SECTION LABEL
            // ════════════════════════════════════════════
            var puSecLabel = Txt(main.transform, "PuSectionLabel", "POWER-UPS", 20, FontStyle.Bold, C_DIM, TextAnchor.MiddleLeft);
            puSecLabel.AddComponent<LayoutElement>().preferredHeight = 28;

            // ════════════════════════════════════════════
            // 3. POWER-UP GRID (3x3)
            // ════════════════════════════════════════════
            var puGrid = Grid(main.transform, "PowerUpGrid", 3, 14, new Vector2(320, 180));
            puGrid.AddComponent<LayoutElement>().preferredHeight = 570;

            PowerUpType[] puTypes = {
                PowerUpType.PoussePousse, PowerUpType.AllumeFeu, PowerUpType.Melangeur,
                PowerUpType.OeilDeMamie, PowerUpType.PanierDAvance, PowerUpType.Pilon,
                PowerUpType.MainDeMamie, PowerUpType.Sablier, PowerUpType.DerniereChance
            };
            var puButtons = new Button[9];
            var puLabels = new Text[9];
            for (int i = 0; i < 9; i++)
            {
                var (b, l) = Card(puGrid.transform, puTypes[i].ToString(), PU_NAMES[i], PU_STAGES[i], PU_COLORS[i]);
                puButtons[i] = b;
                puLabels[i] = l;
            }

            // ════════════════════════════════════════════
            // 4. LEGENDAIRES SECTION LABEL
            // ════════════════════════════════════════════
            var legSecLabel = Txt(main.transform, "LegSectionLabel", "LEGENDAIRES", 20, FontStyle.Bold, C_LEG_LABEL, TextAnchor.MiddleLeft);
            legSecLabel.AddComponent<LayoutElement>().preferredHeight = 28;

            // ════════════════════════════════════════════
            // 5. LEGENDARY GRID (1x3)
            // ════════════════════════════════════════════
            var legGrid = Grid(main.transform, "LegendaryGrid", 3, 14, new Vector2(320, 180));
            legGrid.AddComponent<LayoutElement>().preferredHeight = 192;

            LegendaryIngredientType[] legTypes = {
                LegendaryIngredientType.Adjovan,
                LegendaryIngredientType.Kankankan,
                LegendaryIngredientType.SelDuVillage
            };
            var legButtons = new Button[3];
            var legLabels = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                var (b, l) = Card(legGrid.transform, legTypes[i].ToString(), LEG_NAMES[i], "", LEG_COLORS[i]);
                legButtons[i] = b;
                legLabels[i] = l;
            }

            // ════════════════════════════════════════════
            // 6. SPACER
            // ════════════════════════════════════════════
            var spacer = new GameObject("Spacer");
            spacer.transform.SetParent(main.transform, false);
            spacer.AddComponent<RectTransform>();
            spacer.AddComponent<LayoutElement>().flexibleHeight = 1; // pushes buttons + slots down

            // ════════════════════════════════════════════
            // 7. EQUIPPED SLOTS BAR (4 slots)
            // ════════════════════════════════════════════
            var eqBarLabel = Txt(main.transform, "EquippedLabel", "EQUIPES", 18, FontStyle.Bold, C_GOLD, TextAnchor.MiddleCenter);
            eqBarLabel.AddComponent<LayoutElement>().preferredHeight = 24;

            var eqBar = new GameObject("EquippedBar");
            eqBar.transform.SetParent(main.transform, false);
            eqBar.AddComponent<RectTransform>();
            eqBar.AddComponent<LayoutElement>().preferredHeight = 90;
            var eqHlg = eqBar.AddComponent<HorizontalLayoutGroup>();
            eqHlg.childAlignment = TextAnchor.MiddleCenter;
            eqHlg.spacing = 16;
            eqHlg.padding = new RectOffset(40, 40, 4, 4);
            eqHlg.childControlWidth = false;
            eqHlg.childControlHeight = true;
            eqHlg.childForceExpandWidth = false;
            eqHlg.childForceExpandHeight = true;

            var eqRoots = new GameObject[4];
            var eqIcons = new Image[4];
            var eqLabels = new Text[4];

            for (int i = 0; i < 4; i++)
            {
                var slot = Panel(eqBar.transform, $"EquippedSlot_{i}", C_EQ_EMPTY);
                slot.AddComponent<LayoutElement>().preferredWidth = 80;
                var outline = slot.AddComponent<Outline>();
                outline.effectColor = C_EQ_BORDER;
                outline.effectDistance = new Vector2(2, -2);

                // Icon
                var iconGO = new GameObject("SlotIcon");
                iconGO.transform.SetParent(slot.transform, false);
                var iconImg = iconGO.AddComponent<Image>();
                iconImg.color = Color.white;
                iconImg.raycastTarget = false;
                iconGO.SetActive(false);
                var iR = iconGO.GetComponent<RectTransform>();
                iR.anchorMin = new Vector2(0.15f, 0.25f);
                iR.anchorMax = new Vector2(0.85f, 0.85f);
                iR.offsetMin = Vector2.zero;
                iR.offsetMax = Vector2.zero;

                // "+" label
                var lbl = Txt(slot.transform, "SlotLabel", "+", 28, FontStyle.Bold,
                    new Color(0.5f, 0.5f, 0.5f, 0.6f), TextAnchor.MiddleCenter);
                Stretch(lbl);

                eqRoots[i] = slot;
                eqIcons[i] = iconImg;
                eqLabels[i] = lbl.GetComponent<Text>();
            }

            // ════════════════════════════════════════════
            // 8. CONTROL BUTTONS
            // ════════════════════════════════════════════
            var btnContinue = WideBtn(main.transform, "ContinueButton", "CONTINUER", C_CONTINUE, 65);
            var btnSkip = WideBtn(main.transform, "SkipButton", "PASSER", C_SKIP, 45);

            // Bottom padding
            var pad = new GameObject("BottomPad");
            pad.transform.SetParent(main.transform, false);
            pad.AddComponent<RectTransform>();
            pad.AddComponent<LayoutElement>().preferredHeight = 8;

            // Highlights (hidden)
            var puHi = new GameObject("PowerUpSelectionHighlight");
            puHi.transform.SetParent(bg.transform, false); puHi.SetActive(false);
            var legHi = new GameObject("LegendarySelectionHighlight");
            legHi.transform.SetParent(bg.transform, false); legHi.SetActive(false);

            // ════════════════════════════════════════════
            // WIRE COMPONENT
            // ════════════════════════════════════════════
            var ui = root.AddComponent<PowerUpSelectionUI>();
            var so = new SerializedObject(ui);

            string[] pf = {"_poussePousseButton","_allumeFeuButton","_melangeurButton",
                "_oeilDeMamieButton","_panierDAvanceButton","_pilonButton",
                "_mainDeMamieButton","_sablierButton","_derniereChanceButton"};
            string[] pl = {"_poussePousseLabel","_allumeFeuLabel","_melangeurLabel",
                "_oeilDeMamieLabel","_panierDAvanceLabel","_pilonLabel",
                "_mainDeMamieLabel","_sablierLabel","_derniereChanceLabel"};
            for (int i = 0; i < 9; i++)
            {
                so.FindProperty(pf[i]).objectReferenceValue = puButtons[i];
                so.FindProperty(pl[i]).objectReferenceValue = puLabels[i];
            }

            so.FindProperty("_adjovanButton").objectReferenceValue = legButtons[0];
            so.FindProperty("_kankankanButton").objectReferenceValue = legButtons[1];
            so.FindProperty("_selDuVillageButton").objectReferenceValue = legButtons[2];
            so.FindProperty("_adjovanLabel").objectReferenceValue = legLabels[0];
            so.FindProperty("_kankankanLabel").objectReferenceValue = legLabels[1];
            so.FindProperty("_selDuVillageLabel").objectReferenceValue = legLabels[2];

            so.FindProperty("_continueButton").objectReferenceValue = btnContinue;
            so.FindProperty("_skipButton").objectReferenceValue = btnSkip;
            so.FindProperty("_powerUpSelectionHighlight").objectReferenceValue = puHi;
            so.FindProperty("_legendarySelectionHighlight").objectReferenceValue = legHi;
            so.FindProperty("_caurisText").objectReferenceValue = caurisTxt.GetComponent<Text>();

            // Equipped slots
            var eqRootsProp = so.FindProperty("_equippedSlotRoots");
            eqRootsProp.arraySize = 4;
            var eqIconsProp = so.FindProperty("_equippedSlotIcons");
            eqIconsProp.arraySize = 4;
            var eqLabelsProp = so.FindProperty("_equippedSlotLabels");
            eqLabelsProp.arraySize = 4;
            for (int i = 0; i < 4; i++)
            {
                eqRootsProp.GetArrayElementAtIndex(i).objectReferenceValue = eqRoots[i];
                eqIconsProp.GetArrayElementAtIndex(i).objectReferenceValue = eqIcons[i];
                eqLabelsProp.GetArrayElementAtIndex(i).objectReferenceValue = eqLabels[i];
            }

            so.FindProperty("_enableDebugLogs").boolValue = true;
            so.ApplyModifiedProperties();

            // Wire LevelFlowManager
            var lfmSO = new SerializedObject(lfm);
            lfmSO.FindProperty("_powerUpSelectionSection").objectReferenceValue = root;
            lfmSO.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(lfm.gameObject.scene);
            Debug.Log("[PowerUpSelectionSetup] Done. Save scene (Ctrl+S).");
            EditorUtility.DisplayDialog("OK", "PowerUpSelection creee.\nSauvegarde la scene (Ctrl+S).", "OK");
        }

        // ═══════ Helpers ═══════

        static GameObject Panel(Transform p, string n, Color c, bool blockRaycast = false)
        {
            var go = new GameObject(n);
            go.transform.SetParent(p, false);
            var img = go.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = blockRaycast;
            return go;
        }

        static void Stretch(GameObject go)
        {
            var r = go.GetComponent<RectTransform>() ?? go.AddComponent<RectTransform>();
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
        }

        static void Anchor(GameObject go, float xMin, float yMin, float xMax, float yMax, float offL, float offB)
        {
            var r = go.GetComponent<RectTransform>();
            r.anchorMin = new Vector2(xMin, yMin);
            r.anchorMax = new Vector2(xMax, yMax);
            r.offsetMin = new Vector2(offL, offB);
            r.offsetMax = Vector2.zero;
        }

        static GameObject Txt(Transform p, string n, string text, int size, FontStyle style, Color col, TextAnchor align)
        {
            var go = new GameObject(n);
            go.transform.SetParent(p, false);
            go.AddComponent<RectTransform>();
            var t = go.AddComponent<Text>();
            t.text = text; t.fontSize = size; t.fontStyle = style; t.color = col;
            t.alignment = align; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return go;
        }

        static GameObject Grid(Transform p, string n, int cols, float spacing, Vector2 cellSize)
        {
            var go = new GameObject(n);
            go.transform.SetParent(p, false);
            go.AddComponent<RectTransform>();
            var g = go.AddComponent<GridLayoutGroup>();
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = cols;
            g.spacing = new Vector2(spacing, spacing);
            g.cellSize = cellSize;
            g.childAlignment = TextAnchor.UpperCenter;
            g.padding = new RectOffset(4, 4, 0, 0);
            return go;
        }

        static (Button btn, Text label) Card(Transform p, string id, string name, string stage, Color color)
        {
            var go = new GameObject($"Slot_{id}");
            go.transform.SetParent(p, false);
            go.AddComponent<Image>().color = C_SLOT;
            var ol = go.AddComponent<Outline>();
            ol.effectColor = C_BORDER; ol.effectDistance = new Vector2(1.5f, -1.5f);

            var btn = go.AddComponent<Button>();
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1, 0.95f, 0.85f);
            cb.pressedColor = new Color(0.85f, 0.80f, 0.70f);
            btn.colors = cb;

            // Accent bar left
            var bar = Panel(go.transform, "Bar", color);
            var barR = bar.GetComponent<RectTransform>();
            barR.anchorMin = Vector2.zero; barR.anchorMax = new Vector2(0, 1);
            barR.pivot = new Vector2(0, 0.5f); barR.sizeDelta = new Vector2(8, 0);

            // Icon
            var icon = Panel(go.transform, "Icon", color);
            icon.GetComponent<Image>().raycastTarget = false;
            var iR = icon.GetComponent<RectTransform>();
            iR.anchorMin = new Vector2(0, 0.5f); iR.anchorMax = new Vector2(0, 0.5f);
            iR.pivot = new Vector2(0, 0.5f);
            iR.anchoredPosition = new Vector2(16, 0); iR.sizeDelta = new Vector2(64, 64);

            // Name
            var nameGO = Txt(go.transform, "Name", name, 22, FontStyle.Bold, C_WHITE, TextAnchor.MiddleLeft);
            var nR = nameGO.GetComponent<RectTransform>();
            nR.anchorMin = new Vector2(0, 0.52f); nR.anchorMax = new Vector2(0.70f, 1);
            nR.offsetMin = new Vector2(92, 0); nR.offsetMax = Vector2.zero;

            // Stage badge (colored pill: green=Marche, orange=Cuisine, blue=M+C)
            if (!string.IsNullOrEmpty(stage))
            {
                Color badgeColor = stage switch
                {
                    "Marche" => new Color(0.25f, 0.65f, 0.35f),
                    "Cuisine" => new Color(0.85f, 0.50f, 0.20f),
                    _ => new Color(0.35f, 0.55f, 0.85f) // M+C
                };

                var badgeGO = Panel(go.transform, "StageBadge", badgeColor);
                badgeGO.GetComponent<Image>().raycastTarget = false;
                var bdR = badgeGO.GetComponent<RectTransform>();
                bdR.anchorMin = new Vector2(1, 1);
                bdR.anchorMax = new Vector2(1, 1);
                bdR.pivot = new Vector2(1, 1);
                bdR.anchoredPosition = new Vector2(-6, -6);
                bdR.sizeDelta = new Vector2(stage.Length > 4 ? 60 : 80, 24);

                var stGO = Txt(badgeGO.transform, "StageText", stage,
                    12, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
                Stretch(stGO);
            }

            // Label (status)
            var lblGO = Txt(go.transform, "Label", "", 18, FontStyle.Normal, C_DIM, TextAnchor.MiddleLeft);
            var lR = lblGO.GetComponent<RectTransform>();
            lR.anchorMin = new Vector2(0, 0); lR.anchorMax = new Vector2(1, 0.48f);
            lR.offsetMin = new Vector2(92, 4); lR.offsetMax = new Vector2(-8, 0);

            return (btn, lblGO.GetComponent<Text>());
        }

        static Button WideBtn(Transform p, string n, string text, Color col, float h)
        {
            var go = new GameObject(n);
            go.transform.SetParent(p, false);
            go.AddComponent<RectTransform>();
            go.AddComponent<Image>().color = col;
            go.AddComponent<LayoutElement>().preferredHeight = h;
            var btn = go.AddComponent<Button>();
            var t = Txt(go.transform, "Text", text, h > 55 ? 26 : 18, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Stretch(t);
            return btn;
        }
    }

    // Extension for fluent RectTransform setup
    static class RectTransformExt
    {
        public static void Apply(this RectTransform r, System.Action<RectTransform> action) => action(r);
    }
}

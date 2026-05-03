using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Builds and wires the juicy VictoryScreen hierarchy inside the existing
    /// ResultsSection of LevelPlay. Creates all child GameObjects (title, dish name,
    /// stars, score, cauris fly icons, confetti, buttons) and wires every
    /// SerializedField on VictoryScreenUI.
    ///
    /// Menu: Mamie Cuisine / Victory / Build Victory Screen
    ///       Mamie Cuisine / Victory / Wire Victory References Only
    ///
    /// Uses existing project sprites:
    ///   Art/UI/Map/Nodes/star_filled.png  — gold star (earned)
    ///   Art/UI/Map/Nodes/star_empty.png   — grey star (unearned)
    ///   Art/UI/Map/Header/icon_cauris.png — small cauris icon for fly-in
    ///   Art/UI/Map/FX/confetti_circle.png — confetti particle sprite
    ///   Art/UI/Map/FX/particle_spark.png  — spark particle sprite
    /// Audio assets you must provide:
    ///   Audio/SFX/SFX_BravoSlam.wav  — impact sound for title slam
    ///   Audio/SFX/SFX_Perfect.wav    — fanfare for 3-star celebration
    /// Already present in project:
    ///   Audio/SFX/SFX_StarWon.wav
    ///   Audio/SFX/SFX_CaurisCoins.wav
    /// </summary>
    public static class VictoryScreenWiringEditor
    {
        // ── Design constants ────────────────────────────────────────────
        private const float REF_W = 1080f;
        private const float REF_H = 1920f;
        private const int CAURIS_FLY_ICON_COUNT = 8;

        // ── Palette ─────────────────────────────────────────────────────
        private static readonly Color COL_BG         = new(0.08f, 0.06f, 0.04f, 0.92f);
        private static readonly Color COL_PANEL      = new(0.25f, 0.16f, 0.08f, 0.95f);
        private static readonly Color COL_GOLD       = new(1.00f, 0.82f, 0.20f, 1.00f);
        private static readonly Color COL_WHITE      = Color.white;
        private static readonly Color COL_SOFT_WHITE = new(1f, 1f, 1f, 0.85f);
        private static readonly Color COL_BTN_GREEN  = new(0.30f, 0.75f, 0.30f, 1.00f);
        private static readonly Color COL_BTN_BLUE   = new(0.20f, 0.45f, 0.85f, 1.00f);
        private static readonly Color COL_STAR_GREY  = new(0.45f, 0.42f, 0.38f, 1.00f);
        private static readonly Color COL_TRANSPARENT = new(0f, 0f, 0f, 0f);

        // ── TMP via reflection ──────────────────────────────────────────
        private static Type _tmpType;
        private static Type TmpType => _tmpType ??= FindType("TextMeshProUGUI");

        // =================================================================
        //  MENU ENTRIES
        // =================================================================

        [MenuItem("Mamie Cuisine/Victory/Build Victory Screen")]
        public static void BuildVictoryScreen()
        {
            if (PlayModeGuard()) return;

            // ── Find or validate ResultsSection ──
            var resultsSection = FindInScene("ResultsSection");
            if (resultsSection == null)
            {
                EditorUtility.DisplayDialog("Erreur",
                    "ResultsSection introuvable dans la scene.\n\n" +
                    "Ouvrez la scene LevelPlay et lancez d'abord:\n" +
                    "Mamie Cuisine > HUD > Ensure Game Flow UI", "OK");
                return;
            }

            // ── Clean old VictoryScreen if exists ──
            var oldVictory = resultsSection.transform.Find("VictoryScreen");
            if (oldVictory != null)
            {
                Undo.DestroyObjectImmediate(oldVictory.gameObject);
                Debug.Log("[VictoryWiring] Old VictoryScreen removed.");
            }

            // ── Build hierarchy ──
            var victory = BuildVictoryHierarchy(resultsSection.transform);

            // ── Wire VictoryScreenUI component ──
            WireVictoryComponent(victory);

            // ── Wire LevelFlowManager._victoryScreen to new object ──
            var flowType = FindType("LevelFlowManager");
            if (flowType != null)
            {
                var flowManager = UnityEngine.Object.FindAnyObjectByType(
                    flowType, FindObjectsInactive.Include) as MonoBehaviour;
                if (flowManager != null)
                {
                    var flowSO = new SerializedObject(flowManager);
                    WireField(flowSO, "_victoryScreen", victory);
                    flowSO.ApplyModifiedProperties();
                    EditorUtility.SetDirty(flowManager);
                    Debug.Log("[VictoryWiring] LevelFlowManager._victoryScreen wired to new VictoryScreen.");
                }
            }

            // ── Mark dirty ──
            EditorUtility.SetDirty(victory);
            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            // ── Report missing assets ──
            string warnings = CheckMissingAssets();

            EditorUtility.DisplayDialog("Victory Screen Built",
                "VictoryScreen construit et wire dans ResultsSection.\n\n" +
                "Hierarchie:\n" +
                "  VictoryScreen\n" +
                "    Panel\n" +
                "      TitleText (BRAVO!)\n" +
                "      DishNameText\n" +
                "      ScoreSection\n" +
                "      StarContainer (Star_0, Star_1, Star_2)\n" +
                "      CaurisSection + FlyIcons (x8)\n" +
                "      ButtonsContainer\n" +
                "    ConfettiHeavy (ParticleSystem)\n" +
                "    ConfettiLight (ParticleSystem)\n" +
                (string.IsNullOrEmpty(warnings) ? "\nTous les assets trouves!" : $"\n{warnings}") +
                "\n\nSauvegardez la scene (Ctrl+S).", "OK");
        }

        [MenuItem("Mamie Cuisine/Victory/Wire Victory References Only")]
        public static void WireVictoryReferencesOnly()
        {
            if (PlayModeGuard()) return;

            var victory = FindInScene("VictoryScreen");
            if (victory == null)
            {
                EditorUtility.DisplayDialog("Erreur",
                    "VictoryScreen introuvable. Lancez d'abord:\n" +
                    "Mamie Cuisine > Victory > Build Victory Screen", "OK");
                return;
            }

            WireVictoryComponent(victory);

            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            Debug.Log("[VictoryWiring] Victory references wired.");
        }

        // =================================================================
        //  BUILD HIERARCHY
        // =================================================================

        private static GameObject BuildVictoryHierarchy(Transform parent)
        {
            // ── Root: VictoryScreen (fullscreen overlay) ──
            var root = MakePanel(parent, "VictoryScreen", COL_BG,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            root.SetActive(false);

            // Add CanvasGroup for fade animation
            var cg = root.AddComponent<CanvasGroup>();
            cg.alpha = 0f;

            // ── Panel (centered card) ──
            var panel = MakePanel(root.transform, "Panel", COL_PANEL,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, 30f), new Vector2(920f, 1500f));

            // Round the panel corners (visual placeholder)
            var panelRect = panel.GetComponent<RectTransform>();

            // ── Title: "BRAVO!" ──
            var titleGO = MakeTMP(panel.transform, "TitleText",
                "BRAVO!", 72, COL_GOLD,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -80f), new Vector2(800f, 90f));
            SetTMPBold(titleGO);

            // ── Dish name ──
            var dishGO = MakeTMP(panel.transform, "DishNameText",
                "Aloko Sauce", 38, COL_SOFT_WHITE,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -195f), new Vector2(700f, 50f));

            // ── Dish image with glow ──
            // Glow behind dish (radial gradient / soft circle)
            var dishGlowGO = new GameObject("DishGlow");
            dishGlowGO.transform.SetParent(panel.transform, false);
            var dishGlowRect = dishGlowGO.AddComponent<RectTransform>();
            dishGlowRect.anchorMin = new Vector2(0.5f, 1f);
            dishGlowRect.anchorMax = new Vector2(0.5f, 1f);
            dishGlowRect.anchoredPosition = new Vector2(0, -470f);
            dishGlowRect.sizeDelta = new Vector2(380f, 380f);
            var dishGlowImg = dishGlowGO.AddComponent<Image>();
            dishGlowImg.color = new Color(1f, 0.85f, 0.2f, 0.35f);
            dishGlowImg.raycastTarget = false;
            // Use default sprite (white) — the glow is created by the golden color + scale pulse
            dishGlowGO.SetActive(false);

            // Dish image
            var dishImgGO = new GameObject("DishImage");
            dishImgGO.transform.SetParent(panel.transform, false);
            var dishImgRect = dishImgGO.AddComponent<RectTransform>();
            dishImgRect.anchorMin = new Vector2(0.5f, 1f);
            dishImgRect.anchorMax = new Vector2(0.5f, 1f);
            dishImgRect.anchoredPosition = new Vector2(0, -470f);
            dishImgRect.sizeDelta = new Vector2(280f, 280f);
            var dishImg = dishImgGO.AddComponent<Image>();
            dishImg.preserveAspect = true;
            dishImg.raycastTarget = false;
            dishImg.color = Color.white;
            dishImgGO.SetActive(false);

            // ── Score section ──
            var scoreSection = MakeRect(panel.transform, "ScoreSection",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -660f), new Vector2(800f, 130f));

            var scoreGO = MakeTMP(scoreSection, "ScoreText",
                "Score: 0", 48, COL_WHITE,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -35f), new Vector2(600f, 60f));
            SetTMPBold(scoreGO);

            // Breakdown subsection
            var breakdownRect = MakeRect(scoreSection, "BreakdownSection",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 65f), new Vector2(700f, 120f));

            var kitchenScoreGO = MakeTMP(breakdownRect, "KitchenScoreText",
                "Cuisine: 0 pts", 24, COL_SOFT_WHITE,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, 0), new Vector2(600f, 36f));

            var kitchenFireGO = MakeTMP(breakdownRect, "KitchenFireText",
                "Feu moyen: 0%", 24, COL_SOFT_WHITE,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -38f), new Vector2(600f, 36f));

            var kitchenCascadeGO = MakeTMP(breakdownRect, "KitchenCascadeText",
                "Cascades x3+: 0", 24, COL_SOFT_WHITE,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -76f), new Vector2(600f, 36f));

            // Mamie breakdown (hidden, MamieChallenge removed)
            var mamieSection = MakeRect(panel.transform, "MamieBreakdownSection",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(600f, 40f));
            mamieSection.gameObject.SetActive(false);

            var mamieScoreGO = MakeTMP(mamieSection, "MamieScoreText",
                "", 24, COL_SOFT_WHITE,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(600f, 36f));

            // ── Star container (bottom area) ──
            var starContainer = MakeRect(panel.transform, "StarContainer",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 430f), new Vector2(420f, 130f));

            // Add HorizontalLayoutGroup for star spacing
            var hlg = starContainer.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 30f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            // Load star sprites (using existing map sprites)
            Sprite starActive = LoadSprite("star_filled");
            Sprite starInactive = LoadSprite("star_empty");

            // 3 stars
            for (int i = 0; i < 3; i++)
            {
                var starGO = new GameObject($"Star_{i}");
                starGO.transform.SetParent(starContainer, false);
                var starRect = starGO.AddComponent<RectTransform>();
                starRect.sizeDelta = new Vector2(100f, 100f);

                var starImg = starGO.AddComponent<Image>();
                starImg.sprite = starActive ?? starInactive;
                starImg.color = COL_GOLD;
                starImg.preserveAspect = starImg.sprite != null;
                starImg.raycastTarget = false;

                starGO.SetActive(false);
            }

            // ── Cauris section ──
            var caurisSection = MakeRect(panel.transform, "CaurisSection",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 310f), new Vector2(600f, 80f));

            var caurisTextGO = MakeTMP(caurisSection, "CaurisText",
                "+0 Cauris", 42, COL_GOLD,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(400f, 60f));
            SetTMPBold(caurisTextGO);

            // Cauris fly origin (center of screen, invisible anchor)
            var flyOrigin = MakeRect(panel.transform, "CaurisFlyOrigin",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, 50f), new Vector2(10f, 10f));

            // Cauris fly target (where the counter is)
            var flyTarget = MakeRect(caurisSection, "CaurisFlyTarget",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(10f, 10f));

            // Cauris fly icons (pre-placed, hidden)
            Sprite cauriSprite = LoadSprite("icon_cauris");
            var flyIcons = new GameObject[CAURIS_FLY_ICON_COUNT];
            for (int i = 0; i < CAURIS_FLY_ICON_COUNT; i++)
            {
                var coinGO = new GameObject($"CaurisFlyIcon_{i}");
                coinGO.transform.SetParent(panel.transform, false);
                var coinRect = coinGO.AddComponent<RectTransform>();
                coinRect.sizeDelta = new Vector2(40f, 40f);
                coinRect.anchorMin = new Vector2(0.5f, 0.5f);
                coinRect.anchorMax = new Vector2(0.5f, 0.5f);
                coinRect.anchoredPosition = Vector2.zero;

                var coinImg = coinGO.AddComponent<Image>();
                coinImg.sprite = cauriSprite;
                coinImg.color = COL_GOLD;
                coinImg.preserveAspect = true;
                coinImg.raycastTarget = false;

                coinGO.SetActive(false);
                flyIcons[i] = coinGO;
            }

            // ── Buttons container ──
            var btnContainer = MakeRect(panel.transform, "ButtonsContainer",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 150f), new Vector2(800f, 200f));

            // Continue button
            var continueBtnGO = MakePanel(btnContainer, "ContinueButton", COL_BTN_GREEN,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, 0), new Vector2(600f, 80f));
            var continueBtn = continueBtnGO.AddComponent<Button>();
            var continueTMP = MakeTMP(continueBtnGO.transform, "ContinueBtnText",
                "CONTINUER", 30, COL_WHITE,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(500f, 60f));
            SetTMPBold(continueTMP);

            // Next Level button
            var nextBtnGO = MakePanel(btnContainer, "NextLevelButton", COL_BTN_BLUE,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -100f), new Vector2(600f, 80f));
            var nextBtn = nextBtnGO.AddComponent<Button>();
            var nextTMP = MakeTMP(nextBtnGO.transform, "NextBtnText",
                "NIVEAU SUIVANT", 30, COL_WHITE,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(500f, 60f));
            SetTMPBold(nextTMP);

            // ── Confetti particle systems (using real sprites) ──
            var confettiHeavy = BuildConfettiParticleSystem(root.transform, "ConfettiHeavy", 80, 3f, "confetti_circle");
            var confettiLight = BuildConfettiParticleSystem(root.transform, "ConfettiLight", 30, 1.5f, "particle_spark");

            Undo.RegisterCreatedObjectUndo(root, "Build Victory Screen");
            Debug.Log("[VictoryWiring] VictoryScreen hierarchy built.");

            return root;
        }

        // =================================================================
        //  CONFETTI PARTICLE SYSTEM
        // =================================================================

        private static GameObject BuildConfettiParticleSystem(Transform parent, string name,
            int burstCount, float lifetime, string spriteName = "confetti_circle")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            // Position at top of screen
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0, 50f);
            rect.sizeDelta = Vector2.zero;

            var ps = go.AddComponent<ParticleSystem>();
            // Stop default play
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 0.5f;
            main.loop = false;
            main.startLifetime = lifetime;
            main.startSpeed = new ParticleSystem.MinMaxCurve(200f, 600f);
            main.startSize = new ParticleSystem.MinMaxCurve(8f, 16f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.85f, 0.2f),  // gold
                new Color(1f, 0.3f, 0.1f));   // orange-red
            main.gravityModifier = 0.5f;
            main.maxParticles = burstCount * 2;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 360f * Mathf.Deg2Rad);

            var emission = ps.emission;
            emission.rateOverTime = 0;
            emission.SetBurst(0, new ParticleSystem.Burst(0f, (short)burstCount));

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 60f;
            shape.radius = 100f;

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = gradient;

            var rotOverLifetime = ps.rotationOverLifetime;
            rotOverLifetime.enabled = true;
            rotOverLifetime.z = new ParticleSystem.MinMaxCurve(-180f * Mathf.Deg2Rad, 180f * Mathf.Deg2Rad);

            // Use UI renderer with real sprite material
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;

            // Try to load confetti sprite and create a material for particles
            var confettiSprite = LoadSprite(spriteName);
            if (confettiSprite != null && confettiSprite.texture != null)
            {
                // Look for an existing UI particle material, or use Particles/Standard Unlit
                var mat = new Material(Shader.Find("Particles/Standard Unlit"));
                if (mat != null)
                {
                    mat.mainTexture = confettiSprite.texture;
                    mat.SetFloat("_Mode", 1f); // Cutout
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    mat.renderQueue = 3100;
                    renderer.material = mat;
                }
            }

            return go;
        }

        // =================================================================
        //  WIRE COMPONENT
        // =================================================================

        private static void WireVictoryComponent(GameObject victory)
        {
            // Add or get VictoryScreenUI
            var victoryType = FindType("VictoryScreenUI");
            if (victoryType == null)
            {
                Debug.LogError("[VictoryWiring] VictoryScreenUI type not found! Check compilation.");
                return;
            }

            var comp = victory.GetComponent(victoryType);
            if (comp == null)
                comp = victory.AddComponent(victoryType);

            var so = new SerializedObject(comp);

            // ── Root ──
            WireField(so, "_rootCanvasGroup", victory.GetComponent<CanvasGroup>());
            var panel = victory.transform.Find("Panel");
            if (panel != null)
                WireField(so, "_panelRect", panel.GetComponent<RectTransform>());

            // ── Title ──
            var titleGO = FindChild(panel, "TitleText");
            if (titleGO != null)
            {
                WireField(so, "_titleText", GetTmpComponent(titleGO));
                WireField(so, "_titleRect", titleGO.GetComponent<RectTransform>());
            }

            // ── Dish name ──
            var dishGO = FindChild(panel, "DishNameText");
            if (dishGO != null)
                WireField(so, "_dishNameText", GetTmpComponent(dishGO));

            // ── Dish image + glow ──
            var dishImgGO = FindChild(panel, "DishImage");
            if (dishImgGO != null)
            {
                WireField(so, "_dishImage", dishImgGO.GetComponent<Image>());
                WireField(so, "_dishImageRect", dishImgGO.GetComponent<RectTransform>());
            }

            var dishGlowGO = FindChild(panel, "DishGlow");
            if (dishGlowGO != null)
            {
                WireField(so, "_dishGlow", dishGlowGO.GetComponent<Image>());
                WireField(so, "_dishGlowRect", dishGlowGO.GetComponent<RectTransform>());
            }

            // ── Score ──
            var scoreSection = FindChild(panel, "ScoreSection");
            var scoreGO = FindChild(scoreSection?.transform, "ScoreText");
            if (scoreGO != null)
                WireField(so, "_scoreText", GetTmpComponent(scoreGO));

            // ── Breakdown ──
            var breakdownGO = FindChild(scoreSection?.transform, "BreakdownSection");
            if (breakdownGO != null)
                WireField(so, "_breakdownSection", breakdownGO.GetComponent<RectTransform>());

            WireTMPChild(so, "_kitchenScoreText", breakdownGO?.transform, "KitchenScoreText");
            WireTMPChild(so, "_kitchenFireText", breakdownGO?.transform, "KitchenFireText");
            WireTMPChild(so, "_kitchenCascadeText", breakdownGO?.transform, "KitchenCascadeText");

            // Mamie breakdown
            var mamieSection = FindChild(panel, "MamieBreakdownSection");
            if (mamieSection != null)
                WireField(so, "_mamieBreakdownSection", mamieSection);
            WireTMPChild(so, "_mamieScoreText", mamieSection?.transform, "MamieScoreText");

            // ── Stars ──
            var starContainer = FindChild(panel, "StarContainer");
            if (starContainer != null)
            {
                WireStarArray(so, "_starTransforms", starContainer.transform, 3);
                WireStarImageArray(so, "_starImages", starContainer.transform, 3);
            }

            // Star sprites (using existing map sprites)
            Sprite starActive = LoadSprite("star_filled");
            Sprite starInactive = LoadSprite("star_empty");
            if (starActive != null)
                WireField(so, "_starActiveSprite", starActive);
            if (starInactive != null)
                WireField(so, "_starInactiveSprite", starInactive);

            // ── Cauris section ──
            var caurisSection = FindChild(panel, "CaurisSection");
            if (caurisSection != null)
                WireField(so, "_caurisSection", caurisSection.GetComponent<RectTransform>());

            WireTMPChild(so, "_caurisText", caurisSection?.transform, "CaurisText");

            var flyOrigin = FindChild(panel, "CaurisFlyOrigin");
            if (flyOrigin != null)
                WireField(so, "_caurisFlyOrigin", flyOrigin.GetComponent<RectTransform>());

            var flyTarget = FindChild(caurisSection?.transform, "CaurisFlyTarget");
            if (flyTarget != null)
                WireField(so, "_caurisFlyTarget", flyTarget.GetComponent<RectTransform>());

            // Cauris fly icons array
            WireCaurisFlyIcons(so, panel?.transform);

            // ── Buttons ──
            var btnContainer = FindChild(panel, "ButtonsContainer");

            var continueBtnGO = FindChild(btnContainer?.transform, "ContinueButton");
            if (continueBtnGO != null)
            {
                WireField(so, "_continueButton", continueBtnGO.GetComponent<Button>());
                WireField(so, "_continueButtonRect", continueBtnGO.GetComponent<RectTransform>());
            }

            var nextBtnGO = FindChild(btnContainer?.transform, "NextLevelButton");
            if (nextBtnGO != null)
            {
                WireField(so, "_nextLevelButton", nextBtnGO.GetComponent<Button>());
                WireField(so, "_nextLevelButtonRect", nextBtnGO.GetComponent<RectTransform>());
            }

            // ── Confetti ──
            var confettiHeavy = FindChild(victory.transform, "ConfettiHeavy");
            if (confettiHeavy != null)
                WireField(so, "_confettiParticles", confettiHeavy.GetComponent<ParticleSystem>());

            var confettiLight = FindChild(victory.transform, "ConfettiLight");
            if (confettiLight != null)
                WireField(so, "_confettiLightParticles", confettiLight.GetComponent<ParticleSystem>());

            // ─�� SFX Clips ──
            WireAudioClip(so, "_sfxStarDing", "SFX_StarWon");
            WireAudioClip(so, "_sfxCaurisCoin", "SFX_CaurisCoins");
            WireAudioClip(so, "_sfxBravoSlam", "SFX_BravoSlam");
            WireAudioClip(so, "_sfxPerfect", "SFX_Perfect");

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(comp);

            Debug.Log("[VictoryWiring] VictoryScreenUI fully wired.");
        }

        // =================================================================
        //  WIRE HELPERS
        // =================================================================

        private static void WireStarArray(SerializedObject so, string fieldName,
            Transform container, int count)
        {
            var prop = so.FindProperty(fieldName);
            if (prop == null) { LogMissing(fieldName); return; }

            prop.arraySize = count;
            for (int i = 0; i < count; i++)
            {
                var child = container.Find($"Star_{i}");
                if (child != null)
                    prop.GetArrayElementAtIndex(i).objectReferenceValue =
                        child.GetComponent<RectTransform>();
            }
        }

        private static void WireStarImageArray(SerializedObject so, string fieldName,
            Transform container, int count)
        {
            var prop = so.FindProperty(fieldName);
            if (prop == null) { LogMissing(fieldName); return; }

            prop.arraySize = count;
            for (int i = 0; i < count; i++)
            {
                var child = container.Find($"Star_{i}");
                if (child != null)
                    prop.GetArrayElementAtIndex(i).objectReferenceValue =
                        child.GetComponent<Image>();
            }
        }

        private static void WireCaurisFlyIcons(SerializedObject so, Transform panel)
        {
            var prop = so.FindProperty("_caurisFlyIcons");
            if (prop == null) { LogMissing("_caurisFlyIcons"); return; }

            prop.arraySize = CAURIS_FLY_ICON_COUNT;
            for (int i = 0; i < CAURIS_FLY_ICON_COUNT; i++)
            {
                var child = panel?.Find($"CaurisFlyIcon_{i}");
                if (child != null)
                    prop.GetArrayElementAtIndex(i).objectReferenceValue =
                        child.GetComponent<RectTransform>();
            }
        }

        private static void WireTMPChild(SerializedObject so, string fieldName,
            Transform parent, string childName)
        {
            if (parent == null) return;
            var child = FindChild(parent, childName);
            if (child != null)
                WireField(so, fieldName, GetTmpComponent(child));
        }

        private static void WireAudioClip(SerializedObject so, string fieldName, string clipName)
        {
            var guids = AssetDatabase.FindAssets($"{clipName} t:AudioClip");
            if (guids.Length > 0)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[0]);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null)
                    WireField(so, fieldName, clip);
                else
                    Debug.LogWarning($"[VictoryWiring] AudioClip '{clipName}' found at '{path}' but failed to load.");
            }
            else
            {
                Debug.LogWarning($"[VictoryWiring] AudioClip '{clipName}' not found in project. " +
                                 $"Add it to Assets/_Project/Audio/SFX/{clipName}.wav");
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

            // Fallback: search as Texture2D (might not be set to Sprite import mode)
            guids = AssetDatabase.FindAssets($"{name} t:Texture2D");
            if (guids.Length > 0)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }

            Debug.LogWarning($"[VictoryWiring] Sprite '{name}' not found. " +
                             $"Add it to Assets/_Project/Sprites/UI/{name}.png (set import type to Sprite)");
            return null;
        }

        private static string CheckMissingAssets()
        {
            var missing = new System.Text.StringBuilder();

            if (LoadSprite("star_filled") == null)
                missing.AppendLine("MANQUANT: Art/UI/Map/Nodes/star_filled.png (etoile doree)");
            if (LoadSprite("star_empty") == null)
                missing.AppendLine("MANQUANT: Art/UI/Map/Nodes/star_empty.png (etoile grise)");
            if (LoadSprite("icon_cauris") == null)
                missing.AppendLine("MANQUANT: Art/UI/Map/Header/icon_cauris.png (icone cauris)");
            if (LoadSprite("confetti_circle") == null)
                missing.AppendLine("MANQUANT: Art/UI/Map/FX/confetti_circle.png (sprite confetti)");
            if (LoadSprite("particle_spark") == null)
                missing.AppendLine("MANQUANT: Art/UI/Map/FX/particle_spark.png (sprite etincelle)");

            var sfxNames = new[] { "SFX_BravoSlam", "SFX_Perfect" };
            foreach (var sfx in sfxNames)
            {
                var guids = AssetDatabase.FindAssets($"{sfx} t:AudioClip");
                if (guids.Length == 0)
                    missing.AppendLine($"MANQUANT: Audio/SFX/{sfx}.wav");
            }

            return missing.ToString();
        }

        // =================================================================
        //  GENERIC HELPERS (mirror HudPrefabWiringEditor patterns)
        // =================================================================

        private static bool PlayModeGuard()
        {
            if (!Application.isPlaying) return false;
            EditorUtility.DisplayDialog("Erreur",
                "Quittez le Play Mode avant de lancer cette commande.", "OK");
            return true;
        }

        private static void WireField(SerializedObject so, string fieldName, UnityEngine.Object obj)
        {
            if (obj == null) return;
            var prop = so.FindProperty(fieldName);
            if (prop != null)
                prop.objectReferenceValue = obj;
            else
                LogMissing(fieldName);
        }

        private static void LogMissing(string fieldName)
        {
            Debug.LogWarning($"[VictoryWiring] Field '{fieldName}' not found on VictoryScreenUI. " +
                             "Recompile scripts and try again.");
        }

        private static Component GetTmpComponent(GameObject go)
        {
            if (go == null || TmpType == null) return null;
            return go.GetComponent(TmpType);
        }

        private static void SetTMPBold(GameObject tmpGO)
        {
            if (tmpGO == null || TmpType == null) return;
            var tmp = tmpGO.GetComponent(TmpType);
            if (tmp == null) return;
            var stylesProp = TmpType.GetProperty("fontStyle");
            if (stylesProp != null && Enum.IsDefined(stylesProp.PropertyType, 1))
                stylesProp.SetValue(tmp, Enum.ToObject(stylesProp.PropertyType, 1));
        }

        private static GameObject FindInScene(string goName)
        {
            var go = GameObject.Find(goName);
            if (go != null) return go;

            // Search inactive
            var all = Resources.FindObjectsOfTypeAll<GameObject>();
            return Array.Find(all, g => g.name == goName && g.scene.IsValid());
        }

        private static GameObject FindChild(Transform parent, string name)
        {
            if (parent == null) return null;
            var t = parent.Find(name);
            return t != null ? t.gameObject : null;
        }

        private static Type FindType(string typeName) =>
            AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .FirstOrDefault(t => t.Name == typeName && typeof(Component).IsAssignableFrom(t));

        // ── UI builders ─────────────────────────────────────────────────

        private static GameObject MakePanel(Transform parent, string name, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;
            go.AddComponent<Image>().color = color;
            return go;
        }

        private static RectTransform MakeRect(Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;
            return rect;
        }

        private static GameObject MakeTMP(Transform parent, string name,
            string text, int fontSize, Color color,
            Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;

            if (TmpType != null)
            {
                var tmp = go.AddComponent(TmpType);
                TmpType.GetProperty("text")?.SetValue(tmp, text);
                TmpType.GetProperty("fontSize")?.SetValue(tmp, (float)fontSize);
                TmpType.GetProperty("color")?.SetValue(tmp, color);
                // TextAlignmentOptions.Center = 514
                var alignProp = TmpType.GetProperty("alignment");
                if (alignProp != null && Enum.IsDefined(alignProp.PropertyType, 514))
                    alignProp.SetValue(tmp, Enum.ToObject(alignProp.PropertyType, 514));
                // Disable raycast target on text
                TmpType.GetProperty("raycastTarget")?.SetValue(tmp, false);
            }
            return go;
        }

        private static GameObject MakeTMP(RectTransform parent, string name,
            string text, int fontSize, Color color,
            Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta)
            => MakeTMP(parent.transform, name, text, fontSize, color,
                anchorMin, anchorMax, anchoredPos, sizeDelta);
    }
}

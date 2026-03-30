using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor wizard that creates VFX ParticleSystem prefabs and wires them
    /// to VFXPoolManager, TornadeVFX, and ScorePopupUI in the open scene.
    ///
    /// Menu: Mamie Cuisine > VFX > ...
    /// </summary>
    public static class VFXSetupEditor
    {
        private const string PREFAB_PATH = "Assets/_Project/Prefabs/VFX/";
        private const string TORNADE_SPRITE_PATH = "Assets/_Project/Prefabs/VFX/TornadeTileSprite.prefab";

        // Particle prefab names matching VFXPoolManager's serialized fields
        private static readonly (string fieldName, string prefabName, Color color, int burstCount, float lifetime)[] VFX_DEFS =
        {
            ("_matchBurstPrefab",     "VFX_MatchBurst",     new Color(1f, 0.8f, 0.2f),  10,  0.4f),
            ("_cascadeSparklePrefab", "VFX_CascadeSparkle", new Color(1f, 0.95f, 0.5f),  6,  0.6f),
            ("_elanLinePrefab",       "VFX_ElanLine",       new Color(1f, 1f, 1f),        8,  0.3f),
            ("_explosionPrefab",      "VFX_Explosion",      new Color(1f, 0.5f, 0.1f),   15,  0.35f),
            ("_tornadePrefab",        "VFX_Tornade",        new Color(0.6f, 0.3f, 1f),   12,  0.5f),
            ("_dishCompletePrefab",   "VFX_DishComplete",   new Color(1f, 0.85f, 0.2f),  50,  1.5f),
            ("_fireEmberPrefab",      "VFX_FireEmber",      new Color(1f, 0.4f, 0.05f),   5,  0.8f),
        };

        // ------------------------------------------------------------------
        //  1. Create all ParticleSystem prefabs
        // ------------------------------------------------------------------

        [MenuItem("Mamie Cuisine/VFX/1 - Create VFX Prefabs")]
        public static void CreateVFXPrefabs()
        {
            CreateVFXPrefabsInternal(forceRecreate: false);
        }

        [MenuItem("Mamie Cuisine/VFX/1b - Force Recreate VFX Prefabs")]
        public static void ForceRecreateVFXPrefabs()
        {
            CreateVFXPrefabsInternal(forceRecreate: true);
        }

        private static void CreateVFXPrefabsInternal(bool forceRecreate)
        {
            EnsureFolder(PREFAB_PATH);

            int created = 0;

            // Pre-find URP material once
            var urpMat = FindURPParticleMaterial();
            if (urpMat == null)
                Debug.LogError("[VFXSetup] Could not find or create URP particle material! Particles will be invisible.");
            else
                Debug.Log($"[VFXSetup] Using URP material: {urpMat.name} (shader: {urpMat.shader.name})");

            foreach (var def in VFX_DEFS)
            {
                string path = PREFAB_PATH + def.prefabName + ".prefab";

                // Delete existing if force recreate
                if (forceRecreate && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
                {
                    AssetDatabase.DeleteAsset(path);
                    Debug.Log($"[VFXSetup] Deleted old prefab: {def.prefabName}");
                }
                else if (!forceRecreate && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
                {
                    Debug.Log($"[VFXSetup] Prefab already exists: {def.prefabName} (use Force Recreate to rebuild)");
                    continue;
                }

                var go = new GameObject(def.prefabName);
                var ps = go.AddComponent<ParticleSystem>();

                // Stop default emission
                var emission = ps.emission;
                emission.rateOverTime = 0f;
                emission.SetBursts(new[]
                {
                    new ParticleSystem.Burst(0f, (short)def.burstCount)
                });

                // Main module
                var main = ps.main;
                main.duration = def.lifetime;
                main.startLifetime = def.lifetime;
                main.startSpeed = 3f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.5f);
                main.startColor = def.color;
                main.loop = false;
                main.playOnAwake = false;
                main.maxParticles = def.burstCount * 2;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.stopAction = ParticleSystemStopAction.None;
                main.gravityModifier = 0.3f;

                // Shape: sphere
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.3f;

                // Size over lifetime: shrink
                var sol = ps.sizeOverLifetime;
                sol.enabled = true;
                sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

                // Color over lifetime: fade alpha
                var col = ps.colorOverLifetime;
                col.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(
                    new[] { new GradientColorKey(def.color, 0f), new GradientColorKey(def.color, 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
                );
                col.color = gradient;

                // Renderer: URP material + sorting
                var renderer = go.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                renderer.sortingOrder = 100; // Render in front of tiles

                // Assign URP particle material
                if (urpMat != null)
                    renderer.sharedMaterial = urpMat;
                else
                    Debug.LogError($"[VFXSetup] No URP material for {def.prefabName} — particles will be INVISIBLE!");

                // Save prefab
                PrefabUtility.SaveAsPrefabAsset(go, path);
                UnityEngine.Object.DestroyImmediate(go);
                created++;
                Debug.Log($"[VFXSetup] Created prefab: {def.prefabName} (material: {(urpMat != null ? urpMat.name : "NONE")})");
            }

            // Create TornadeTileSprite prefab (SpriteRenderer quad)
            if (AssetDatabase.LoadAssetAtPath<GameObject>(TORNADE_SPRITE_PATH) == null)
            {
                var spriteGO = new GameObject("TornadeTileSprite");
                var sr = spriteGO.AddComponent<SpriteRenderer>();
                sr.color = new Color(1f, 1f, 1f, 0.7f);
                // Use the built-in white square sprite
                sr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                spriteGO.transform.localScale = new Vector3(0.5f, 0.5f, 1f);

                PrefabUtility.SaveAsPrefabAsset(spriteGO, TORNADE_SPRITE_PATH);
                UnityEngine.Object.DestroyImmediate(spriteGO);
                created++;
                Debug.Log("[VFXSetup] Created TornadeTileSprite prefab.");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog("VFX Prefabs",
                $"Created {created} prefab(s) in {PREFAB_PATH}\n\n" +
                "Next: Run 'Mamie Cuisine > VFX > 2 - Wire VFX Components'",
                "OK");
        }

        // ------------------------------------------------------------------
        //  2. Wire VFXPoolManager + TornadeVFX + ScorePopupUI in scene
        // ------------------------------------------------------------------

        [MenuItem("Mamie Cuisine/VFX/2 - Wire VFX Components")]
        public static void WireVFXComponents()
        {
            if (IsPlayMode()) return;

            int wired = 0;

            // --- VFXPoolManager ---
            wired += WireVFXPoolManager();

            // --- TornadeVFX ---
            wired += WireTornadeVFX();

            // --- ScorePopupUI ---
            wired += WireScorePopupUI();

            EditorUtility.DisplayDialog("Wire VFX Components",
                $"Done! {wired} field(s) wired.\n\nSave the scene (Cmd+S) to persist.",
                "OK");
        }

        // ------------------------------------------------------------------
        //  3. Create VFX GameObjects in scene
        // ------------------------------------------------------------------

        // All MonoBehaviour VFX controllers that need a GO in the scene.
        // Singletons (VFXPoolManager, FloatingTextManager) auto-create at runtime,
        // but we add them here too for Inspector wiring.
        private static readonly string[] VFX_SCENE_COMPONENTS =
        {
            "VFXPoolManager",
            "FloatingTextManager",
            "MatchBurstVFX",
            "CascadeSparkleVFX",
            "ElanLineVFX",
            "ExplosionVFX",
            "TornadeVFX",
            "DishCompleteVFX",
            "FireEmberVFXController",
            "ComboMultiplierDisplay",
            "PowerUpVFXController",
            "CameraShake",
            "ScreenFlash",
            "ScreenBorderGlow",
            "CameraZoom",
            "MatchQualityTextController",
            "ContextualMessageController",
        };

        [MenuItem("Mamie Cuisine/VFX/3 - Create VFX GameObjects in Scene")]
        public static void CreateVFXGameObjects()
        {
            if (IsPlayMode()) return;

            // Find or create a parent container
            var container = GameObject.Find("--- VFX Controllers ---");
            if (container == null)
            {
                container = new GameObject("--- VFX Controllers ---");
                Debug.Log("[VFXSetup] Created '--- VFX Controllers ---' parent in scene.");
            }

            int created = 0;

            foreach (string typeName in VFX_SCENE_COMPONENTS)
            {
                var type = FindType(typeName);
                if (type == null)
                {
                    Debug.LogWarning($"[VFXSetup] Type '{typeName}' not found. Scripts may not be compiled.");
                    continue;
                }

                // Skip if already in scene
                var existing = UnityEngine.Object.FindAnyObjectByType(type, FindObjectsInactive.Include);
                if (existing != null)
                {
                    Debug.Log($"[VFXSetup] {typeName} already in scene on '{(existing as Component)?.gameObject.name}'");
                    continue;
                }

                var go = new GameObject(typeName);
                go.transform.SetParent(container.transform);
                go.AddComponent(type);
                created++;
                Debug.Log($"[VFXSetup] Created {typeName} GameObject.");
            }

            if (created > 0)
            {
                EditorSceneManager.MarkSceneDirty(container.scene);
            }

            EditorUtility.DisplayDialog("VFX Scene Setup",
                $"Created {created} VFX GameObject(s) under '--- VFX Controllers ---'.\n\n" +
                "Next: Run 'Mamie Cuisine > VFX > 2 - Wire VFX Components'\n" +
                "Then save the scene (Cmd+S).",
                "OK");
        }

        // ------------------------------------------------------------------
        //  4. Full setup (create prefabs + scene GOs + wire)
        // ------------------------------------------------------------------

        [MenuItem("Mamie Cuisine/VFX/Full VFX Setup (Create + Wire)")]
        public static void FullVFXSetup()
        {
            if (IsPlayMode()) return;

            CreateVFXPrefabs();
            CreatePowerUpVFXPrefabs();
            CreateVFXGameObjects();
            WireVFXComponents();
            WirePowerUpVFX();
        }

        // ------------------------------------------------------------------
        //  5. Verify compilation and scene references
        // ------------------------------------------------------------------

        [MenuItem("Mamie Cuisine/VFX/Verify VFX Setup")]
        public static void VerifyVFXSetup()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("=== VFX Setup Verification ===\n");

            int issues = 0;

            // Check prefabs exist
            sb.AppendLine("[Prefabs]");
            foreach (var def in VFX_DEFS)
            {
                string path = PREFAB_PATH + def.prefabName + ".prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null)
                    sb.AppendLine($"  OK  {def.prefabName}");
                else
                {
                    sb.AppendLine($"  MISSING  {def.prefabName}");
                    issues++;
                }
            }

            // Check TornadeTileSprite
            if (AssetDatabase.LoadAssetAtPath<GameObject>(TORNADE_SPRITE_PATH) != null)
                sb.AppendLine("  OK  TornadeTileSprite");
            else
            {
                sb.AppendLine("  MISSING  TornadeTileSprite");
                issues++;
            }

            // Check VFXPoolManager in scene
            sb.AppendLine("\n[Scene Components]");
            var poolManagerType = FindType("VFXPoolManager");
            if (poolManagerType != null)
            {
                var poolMgr = UnityEngine.Object.FindAnyObjectByType(poolManagerType, FindObjectsInactive.Include);
                if (poolMgr != null)
                {
                    sb.AppendLine($"  OK  VFXPoolManager on '{(poolMgr as Component)?.gameObject.name}'");
                    var so = new SerializedObject(poolMgr);
                    foreach (var def in VFX_DEFS)
                    {
                        var prop = so.FindProperty(def.fieldName);
                        if (prop != null && prop.objectReferenceValue != null)
                            sb.AppendLine($"    OK  {def.fieldName}");
                        else
                        {
                            sb.AppendLine($"    NOT WIRED  {def.fieldName}");
                            issues++;
                        }
                    }
                }
                else
                {
                    sb.AppendLine("  NOT IN SCENE  VFXPoolManager (will auto-create at runtime via Singleton)");
                }
            }
            else
            {
                sb.AppendLine("  TYPE NOT FOUND  VFXPoolManager — scripts may not be compiled");
                issues++;
            }

            // Check TornadeVFX
            var tornadeType = FindType("TornadeVFX");
            if (tornadeType != null)
            {
                var tornadeVFX = UnityEngine.Object.FindAnyObjectByType(tornadeType, FindObjectsInactive.Include);
                if (tornadeVFX != null)
                {
                    var so = new SerializedObject(tornadeVFX);
                    var prop = so.FindProperty("_tornadeTileSpritePrefab");
                    if (prop != null && prop.objectReferenceValue != null)
                        sb.AppendLine($"  OK  TornadeVFX._tornadeTileSpritePrefab");
                    else
                    {
                        sb.AppendLine($"  NOT WIRED  TornadeVFX._tornadeTileSpritePrefab");
                        issues++;
                    }
                }
                else
                    sb.AppendLine("  NOT IN SCENE  TornadeVFX");
            }

            // Check ScorePopupUI
            var scoreType = FindType("ScorePopupUI");
            if (scoreType != null)
            {
                var scoreUI = UnityEngine.Object.FindAnyObjectByType(scoreType, FindObjectsInactive.Include);
                if (scoreUI != null)
                {
                    var so = new SerializedObject(scoreUI);
                    var prop = so.FindProperty("_scoreCounterTarget");
                    if (prop != null && prop.objectReferenceValue != null)
                        sb.AppendLine($"  OK  ScorePopupUI._scoreCounterTarget");
                    else
                        sb.AppendLine($"  INFO  ScorePopupUI._scoreCounterTarget not wired (optional — straight-up fallback used)");
                }
                else
                    sb.AppendLine("  NOT IN SCENE  ScorePopupUI");
            }

            // Summary
            sb.AppendLine($"\n--- {(issues == 0 ? "All checks passed!" : $"{issues} issue(s) found")} ---");

            Debug.Log(sb.ToString());
            EditorUtility.DisplayDialog("VFX Verification",
                issues == 0
                    ? "All VFX prefabs and wiring verified!"
                    : $"{issues} issue(s) found. Check the Console for details.",
                "OK");
        }

        // ==================================================================
        //  Private wiring methods
        // ==================================================================

        private static int WireVFXPoolManager()
        {
            var type = FindType("VFXPoolManager");
            if (type == null)
            {
                Debug.LogWarning("[VFXSetup] VFXPoolManager type not found. Compile scripts first.");
                return 0;
            }

            // Find or create in scene
            var comp = UnityEngine.Object.FindAnyObjectByType(type, FindObjectsInactive.Include) as Component;
            if (comp == null)
            {
                var go = new GameObject("[VFXPoolManager]");
                comp = go.AddComponent(type) as Component;
                Debug.Log("[VFXSetup] Created VFXPoolManager GameObject in scene.");
            }

            var so = new SerializedObject(comp);
            int wired = 0;

            foreach (var def in VFX_DEFS)
            {
                var prop = so.FindProperty(def.fieldName);
                if (prop == null) continue;
                if (prop.objectReferenceValue != null) continue;

                string path = PREFAB_PATH + def.prefabName + ".prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    Debug.LogWarning($"[VFXSetup] Prefab not found: {path}. Run 'Create VFX Prefabs' first.");
                    continue;
                }

                // Field expects ParticleSystem, get it from the prefab root
                var ps = prefab.GetComponent<ParticleSystem>();
                if (ps != null)
                {
                    prop.objectReferenceValue = ps;
                    wired++;
                    Debug.Log($"[VFXSetup] VFXPoolManager.{def.fieldName} -> {def.prefabName}");
                }
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(comp);
            SafeMarkDirty(comp);

            return wired;
        }

        private static int WireTornadeVFX()
        {
            var type = FindType("TornadeVFX");
            if (type == null)
            {
                Debug.LogWarning("[VFXSetup] TornadeVFX type not found.");
                return 0;
            }

            var comp = UnityEngine.Object.FindAnyObjectByType(type, FindObjectsInactive.Include) as Component;
            if (comp == null)
            {
                // Create TornadeVFX on a new GO
                var go = new GameObject("TornadeVFX");
                comp = go.AddComponent(type) as Component;
                Debug.Log("[VFXSetup] Created TornadeVFX GameObject in scene.");
            }

            var so = new SerializedObject(comp);
            var prop = so.FindProperty("_tornadeTileSpritePrefab");
            if (prop == null || prop.objectReferenceValue != null)
                return 0;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TORNADE_SPRITE_PATH);
            if (prefab == null)
            {
                Debug.LogWarning("[VFXSetup] TornadeTileSprite prefab not found. Run 'Create VFX Prefabs' first.");
                return 0;
            }

            prop.objectReferenceValue = prefab;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(comp);
            SafeMarkDirty(comp);

            Debug.Log("[VFXSetup] TornadeVFX._tornadeTileSpritePrefab -> TornadeTileSprite");
            return 1;
        }

        private static int WireScorePopupUI()
        {
            var type = FindType("ScorePopupUI");
            if (type == null)
            {
                Debug.LogWarning("[VFXSetup] ScorePopupUI type not found.");
                return 0;
            }

            var comp = UnityEngine.Object.FindAnyObjectByType(type, FindObjectsInactive.Include) as Component;
            if (comp == null)
            {
                Debug.LogWarning("[VFXSetup] ScorePopupUI not found in scene. Add it to a Canvas first.");
                return 0;
            }

            var so = new SerializedObject(comp);
            var prop = so.FindProperty("_scoreCounterTarget");
            if (prop == null || prop.objectReferenceValue != null)
                return 0;

            // Try to find a score counter text by common names
            string[] scoreCounterNames = { "ScoreText", "ScoreCounter", "Score_Text", "ScoreValue", "ScoreLabel" };
            RectTransform target = null;

            foreach (string name in scoreCounterNames)
            {
                // Search active
                var go = GameObject.Find(name);
                if (go == null)
                {
                    // Search inactive
                    var allGOs = Resources.FindObjectsOfTypeAll<GameObject>();
                    go = Array.Find(allGOs, g => g.name == name && g.scene.IsValid());
                }

                if (go != null)
                {
                    target = go.GetComponent<RectTransform>();
                    if (target != null)
                    {
                        Debug.Log($"[VFXSetup] Found score counter candidate: '{go.name}'");
                        break;
                    }
                }
            }

            // Fallback: look for any TextMeshProUGUI containing "score" in its parent hierarchy
            if (target == null)
            {
                var tmpType = FindType("TextMeshProUGUI");
                if (tmpType != null)
                {
                    var allTMPs = UnityEngine.Object.FindObjectsByType(tmpType, FindObjectsInactive.Include, FindObjectsSortMode.None);
                    foreach (var tmp in allTMPs)
                    {
                        var c = tmp as Component;
                        if (c != null && c.gameObject.name.IndexOf("score", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            target = c.GetComponent<RectTransform>();
                            Debug.Log($"[VFXSetup] Found score counter via TMP search: '{c.gameObject.name}'");
                            break;
                        }
                    }
                }
            }

            if (target == null)
            {
                Debug.LogWarning("[VFXSetup] Could not find a score counter RectTransform. " +
                                 "Wire ScorePopupUI._scoreCounterTarget manually in the Inspector.");
                return 0;
            }

            prop.objectReferenceValue = target;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(comp);
            SafeMarkDirty(comp);

            Debug.Log($"[VFXSetup] ScorePopupUI._scoreCounterTarget -> {target.gameObject.name}");
            return 1;
        }

        // ==================================================================
        //  Utility
        // ==================================================================

        private static bool IsPlayMode()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("VFX Setup",
                    "This tool cannot run during Play Mode.\nExit Play Mode first.", "OK");
                return true;
            }
            return false;
        }

        private static void SafeMarkDirty(Component comp)
        {
            if (!EditorApplication.isPlaying && comp != null && comp.gameObject.scene.IsValid())
                EditorSceneManager.MarkSceneDirty(comp.gameObject.scene);
        }

        private static Type FindType(string typeName) =>
            AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .FirstOrDefault(t => t.Name == typeName && typeof(Component).IsAssignableFrom(t));

        /// <summary>
        /// Finds the URP default particle material. Tries several known paths.
        /// </summary>
        private static Material FindURPParticleMaterial()
        {
            // Common URP particle material paths
            string[] candidates =
            {
                "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Particles/ParticleUnlit.mat",
                "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticleUnlit.mat",
            };

            foreach (string path in candidates)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat != null) return mat;
            }

            // Fallback: search by name in project
            string[] guids = AssetDatabase.FindAssets("t:Material ParticleUnlit");
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<Material>(path);
            }

            // Last resort: find any material with "particle" in name using URP shader
            guids = AssetDatabase.FindAssets("t:Material Particle");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat != null && mat.shader != null &&
                    mat.shader.name.Contains("Universal Render Pipeline"))
                    return mat;
            }

            // Create a simple one with the URP particle shader
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader != null)
            {
                var newMat = new Material(shader);
                newMat.name = "VFX_DefaultParticle";
                EnsureFolder(PREFAB_PATH);
                string matPath = PREFAB_PATH + "VFX_DefaultParticle.mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(matPath) == null)
                {
                    AssetDatabase.CreateAsset(newMat, matPath);
                    Debug.Log("[VFXSetup] Created URP particle material: VFX_DefaultParticle.mat");
                }
                return AssetDatabase.LoadAssetAtPath<Material>(matPath) ?? newMat;
            }

            Debug.LogWarning("[VFXSetup] Could not find or create URP particle material. " +
                             "Particles may appear pink. Assign material manually.");
            return null;
        }

        private static void EnsureFolder(string path)
        {
            // Remove trailing slash
            path = path.TrimEnd('/');
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        // ------------------------------------------------------------------
        //  5b. Create Power-Up VFX Prefabs + Wire to PowerUpVFXController
        // ------------------------------------------------------------------

        // Each power-up VFX definition: (serialized field name, prefab name, particle color, burst count, lifetime)
        private static readonly (string fieldName, string prefabName, Color color, int burstCount, float lifetime)[] POWERUP_VFX_DEFS =
        {
            ("_eventailDeMamieVFX",     "VFX_PowerUp_EventailDeMamie",     new Color(0.6f, 0.9f, 1f),    12, 0.6f),   // Cooling fan — light blue burst
            ("_oeilDeMamieVFX",         "VFX_PowerUp_OeilDeMamie",         new Color(1f, 1f, 0.4f),       8, 0.5f),   // Eye — yellow sparkle
            ("_charbonArdentVFX",       "VFX_PowerUp_CharbonArdent",       new Color(1f, 0.3f, 0.05f),   15, 0.5f),   // Burning charcoal — deep orange
            ("_loucheDeMamieVFX",       "VFX_PowerUp_LoucheDeMamie",       new Color(0.9f, 0.8f, 0.3f),  10, 0.4f),   // Ladle shuffle — golden swirl
            ("_pilonDestructeurVFX",    "VFX_PowerUp_PilonDestructeur",    new Color(0.8f, 0.5f, 0.2f),  20, 0.4f),   // Mortar impact — brown slam
            ("_pimentAtomiqueVFX",      "VFX_PowerUp_PimentAtomique",      new Color(1f, 0.15f, 0.05f),  18, 0.5f),   // Atomic pepper — intense red
            ("_coupDePouceDeMamieVFX",  "VFX_PowerUp_CoupDePouceDeMamie",  new Color(0.9f, 0.7f, 1f),    12, 0.6f),   // Helping hand — soft purple
            ("_maggiSecretVFX",         "VFX_PowerUp_MaggiSecret",         new Color(1f, 0.9f, 0.1f),    14, 0.5f),   // Maggi cube — bright yellow
            ("_canariDeGrandMereVFX",   "VFX_PowerUp_CanariDeGrandMere",   new Color(1f, 0.6f, 0.15f),   10, 0.8f),   // Grandmother's pot — warm orange glow
            ("_mamieAdjouaVFX",         "VFX_PowerUp_MamieAdjoua",         new Color(1f, 0.85f, 0.5f),   25, 1.0f),   // Legendary Mamie — golden radiant
            ("_derniereChanceVFX",      "VFX_PowerUp_DerniereChance",      new Color(1f, 1f, 1f),        30, 0.8f),   // Last chance — bright white flash
        };

        [MenuItem("Mamie Cuisine/VFX/5 - Create Power-Up VFX Prefabs")]
        public static void CreatePowerUpVFXPrefabs()
        {
            CreatePowerUpVFXPrefabsInternal(forceRecreate: false);
        }

        [MenuItem("Mamie Cuisine/VFX/5b - Force Recreate Power-Up VFX Prefabs")]
        public static void ForceRecreatePowerUpVFXPrefabs()
        {
            CreatePowerUpVFXPrefabsInternal(forceRecreate: true);
        }

        private static void CreatePowerUpVFXPrefabsInternal(bool forceRecreate)
        {
            EnsureFolder(PREFAB_PATH);

            int created = 0;
            var urpMat = FindURPParticleMaterial();
            if (urpMat == null)
                Debug.LogError("[VFXSetup] Could not find URP particle material! Power-up particles will be invisible.");

            foreach (var def in POWERUP_VFX_DEFS)
            {
                string path = PREFAB_PATH + def.prefabName + ".prefab";

                if (forceRecreate && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
                {
                    AssetDatabase.DeleteAsset(path);
                }
                else if (!forceRecreate && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
                {
                    Debug.Log($"[VFXSetup] Power-Up prefab already exists: {def.prefabName}");
                    continue;
                }

                var go = new GameObject(def.prefabName);
                var ps = go.AddComponent<ParticleSystem>();

                // Emission: single burst
                var emission = ps.emission;
                emission.rateOverTime = 0f;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)def.burstCount) });

                // Main module
                var main = ps.main;
                main.duration = def.lifetime;
                main.startLifetime = def.lifetime;
                main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 4f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.4f);
                main.startColor = def.color;
                main.loop = false;
                main.playOnAwake = true; // Plays on Instantiate, destroyed after 2s by PowerUpVFXController
                main.maxParticles = def.burstCount * 2;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.stopAction = ParticleSystemStopAction.None;
                main.gravityModifier = 0.15f;

                // Shape: hemisphere (upward burst)
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Hemisphere;
                shape.radius = 0.4f;

                // Size over lifetime: shrink to zero
                var sol = ps.sizeOverLifetime;
                sol.enabled = true;
                sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

                // Color over lifetime: hold then fade alpha
                var col = ps.colorOverLifetime;
                col.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(
                    new[] { new GradientColorKey(def.color, 0f), new GradientColorKey(def.color, 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) }
                );
                col.color = gradient;

                // Renderer: URP material
                var renderer = go.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                renderer.sortingOrder = 110; // Above tiles and base VFX
                if (urpMat != null)
                    renderer.sharedMaterial = urpMat;

                // Save prefab
                PrefabUtility.SaveAsPrefabAsset(go, path);
                UnityEngine.Object.DestroyImmediate(go);
                created++;
                Debug.Log($"[VFXSetup] Created power-up VFX prefab: {def.prefabName}");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog("Power-Up VFX Prefabs",
                $"Created {created} power-up VFX prefab(s) in {PREFAB_PATH}\n\n" +
                "Next: Run 'Mamie Cuisine > VFX > 6 - Wire Power-Up VFX'",
                "OK");
        }

        // ------------------------------------------------------------------
        //  6. Wire PowerUpVFXController in scene
        // ------------------------------------------------------------------

        [MenuItem("Mamie Cuisine/VFX/6 - Wire Power-Up VFX")]
        public static void WirePowerUpVFX()
        {
            if (IsPlayMode()) return;

            int wired = WirePowerUpVFXController();

            EditorUtility.DisplayDialog("Wire Power-Up VFX",
                $"Done! {wired} field(s) wired on PowerUpVFXController.\n\nSave the scene (Cmd+S) to persist.",
                "OK");
        }

        private static int WirePowerUpVFXController()
        {
            var type = FindType("PowerUpVFXController");
            if (type == null)
            {
                Debug.LogWarning("[VFXSetup] PowerUpVFXController type not found. Compile scripts first.");
                return 0;
            }

            var comp = UnityEngine.Object.FindAnyObjectByType(type, FindObjectsInactive.Include) as Component;
            if (comp == null)
            {
                Debug.LogWarning("[VFXSetup] PowerUpVFXController not found in scene. " +
                                 "Run 'Mamie Cuisine > VFX > 3 - Create VFX GameObjects in Scene' first.");
                return 0;
            }

            var so = new SerializedObject(comp);
            int wired = 0;

            foreach (var def in POWERUP_VFX_DEFS)
            {
                var prop = so.FindProperty(def.fieldName);
                if (prop == null)
                {
                    Debug.LogWarning($"[VFXSetup] Field '{def.fieldName}' not found on PowerUpVFXController.");
                    continue;
                }
                if (prop.objectReferenceValue != null)
                {
                    Debug.Log($"[VFXSetup] PowerUpVFXController.{def.fieldName} already wired.");
                    continue;
                }

                string path = PREFAB_PATH + def.prefabName + ".prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    Debug.LogWarning($"[VFXSetup] Prefab not found: {path}. Run 'Create Power-Up VFX Prefabs' first.");
                    continue;
                }

                prop.objectReferenceValue = prefab;
                wired++;
                Debug.Log($"[VFXSetup] PowerUpVFXController.{def.fieldName} -> {def.prefabName}");
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(comp);
            SafeMarkDirty(comp);

            return wired;
        }

        // ------------------------------------------------------------------
        //  7. Verify Power-Up VFX
        // ------------------------------------------------------------------

        [MenuItem("Mamie Cuisine/VFX/7 - Verify Power-Up VFX")]
        public static void VerifyPowerUpVFX()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("=== Power-Up VFX Verification ===\n");
            int issues = 0;

            // Check prefabs
            sb.AppendLine("[Power-Up VFX Prefabs]");
            foreach (var def in POWERUP_VFX_DEFS)
            {
                string path = PREFAB_PATH + def.prefabName + ".prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
                    sb.AppendLine($"  OK  {def.prefabName}");
                else
                {
                    sb.AppendLine($"  MISSING  {def.prefabName}");
                    issues++;
                }
            }

            // Check wiring
            sb.AppendLine("\n[PowerUpVFXController Wiring]");
            var type = FindType("PowerUpVFXController");
            if (type != null)
            {
                var comp = UnityEngine.Object.FindAnyObjectByType(type, FindObjectsInactive.Include);
                if (comp != null)
                {
                    var so = new SerializedObject(comp);
                    foreach (var def in POWERUP_VFX_DEFS)
                    {
                        var prop = so.FindProperty(def.fieldName);
                        if (prop != null && prop.objectReferenceValue != null)
                            sb.AppendLine($"  OK  {def.fieldName} -> {prop.objectReferenceValue.name}");
                        else
                        {
                            sb.AppendLine($"  NOT WIRED  {def.fieldName}");
                            issues++;
                        }
                    }
                }
                else
                {
                    sb.AppendLine("  NOT IN SCENE  PowerUpVFXController");
                    issues++;
                }
            }
            else
            {
                sb.AppendLine("  TYPE NOT FOUND  PowerUpVFXController");
                issues++;
            }

            sb.AppendLine($"\n--- {(issues == 0 ? "All Power-Up VFX checks passed!" : $"{issues} issue(s) found")} ---");

            Debug.Log(sb.ToString());
            EditorUtility.DisplayDialog("Power-Up VFX Verification",
                issues == 0
                    ? "All 11 power-up VFX prefabs created and wired!"
                    : $"{issues} issue(s) found. Check the Console for details.",
                "OK");
        }

        // ==================================================================
        //  Shader Material Creator
        // ==================================================================

        private const string MATERIAL_PATH = "Assets/_Project/Materials/VFX/";

        private static readonly (string shaderName, string matName, (string prop, float val)[] floats, (string prop, Color val)[] colors)[] SHADER_MATERIALS =
        {
            ("MamieCuisine/UIGlow", "MAT_UIGlow", new[]
            {
                ("_GlowIntensity", 1.5f),
                ("_GlowRadius", 3f),
            }, new[]
            {
                ("_GlowColor", new Color(1f, 0.85f, 0.2f, 1f)),
            }),

            ("MamieCuisine/TileDissolve", "MAT_TileDissolve", new[]
            {
                ("_DissolveAmount", 0f),
                ("_EdgeWidth", 0.05f),
            }, new[]
            {
                ("_EdgeColor", new Color(1f, 0.5f, 0.1f, 1f)),
            }),

            ("MamieCuisine/OutlinePulse", "MAT_OutlinePulse", new[]
            {
                ("_OutlineWidth", 2f),
                ("_PulseSpeed", 2f),
            }, new[]
            {
                ("_OutlineColor", new Color(1f, 1f, 0f, 1f)),
            }),

            ("MamieCuisine/GradientBar", "MAT_GradientBar", new[]
            {
                ("_FillAmount", 0.7f),
                ("_Threshold1", 0.33f),
                ("_Threshold2", 0.55f),
                ("_Threshold3", 0.8f),
                ("_GlowPulse", 1f),
            }, new[]
            {
                ("_Color1", new Color(0.2f, 0.8f, 0.2f, 1f)),
                ("_Color2", new Color(1f, 1f, 0.2f, 1f)),
                ("_Color3", new Color(1f, 0.6f, 0.1f, 1f)),
                ("_Color4", new Color(1f, 0.2f, 0.1f, 1f)),
            }),

            ("MamieCuisine/KawaseBlur", "MAT_KawaseBlur", new[]
            {
                ("_BlurOffset", 1.5f),
            }, new[]
            {
                ("_Tint", new Color(1f, 0.98f, 0.95f, 1f)),
            }),

            ("MamieCuisine/Shimmer", "MAT_Shimmer", new[]
            {
                ("_ShimmerSpeed", 1f),
                ("_ShimmerAngle", 45f),
                ("_ShimmerWidth", 0.1f),
            }, new[]
            {
                ("_ShimmerColor", new Color(1f, 1f, 1f, 0.6f)),
            }),

            ("MamieCuisine/WaxPattern", "MAT_WaxPattern", new[]
            {
                ("_PatternScale", 4f),
                ("_Progress", 0f),
                ("_AspectRatio", 0.5625f),
            }, new[]
            {
                ("_Color1", new Color(1f, 0.6f, 0.1f, 1f)),
                ("_Color2", new Color(0.2f, 0.5f, 0.1f, 1f)),
            }),
        };

        [MenuItem("Mamie Cuisine/VFX/4 - Create Shader Materials")]
        public static void CreateShaderMaterials()
        {
            EnsureFolder(MATERIAL_PATH);

            int created = 0;

            foreach (var def in SHADER_MATERIALS)
            {
                string path = MATERIAL_PATH + def.matName + ".mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
                {
                    Debug.Log($"[VFXSetup] Material already exists: {def.matName}");
                    continue;
                }

                var shader = Shader.Find(def.shaderName);
                if (shader == null)
                {
                    Debug.LogWarning($"[VFXSetup] Shader '{def.shaderName}' not found. Skipping {def.matName}.");
                    continue;
                }

                var mat = new Material(shader);
                mat.name = def.matName;

                foreach (var (prop, val) in def.floats)
                {
                    if (mat.HasProperty(prop))
                        mat.SetFloat(prop, val);
                }

                foreach (var (prop, val) in def.colors)
                {
                    if (mat.HasProperty(prop))
                        mat.SetColor(prop, val);
                }

                AssetDatabase.CreateAsset(mat, path);
                created++;
                Debug.Log($"[VFXSetup] Created material: {def.matName} (shader: {def.shaderName})");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog("Shader Materials",
                $"Created {created} material(s) in {MATERIAL_PATH}\n\n" +
                "You can now:\n" +
                "- Select any material in Project to preview in Inspector\n" +
                "- Drag MAT_TileDissolve onto a tile sprite and slide _DissolveAmount\n" +
                "- Drag MAT_GradientBar onto a UI Image and slide _FillAmount\n" +
                "- Enter Play Mode to see animated shaders (OutlinePulse, Shimmer, WaxPattern)",
                "OK");
        }
    }
}

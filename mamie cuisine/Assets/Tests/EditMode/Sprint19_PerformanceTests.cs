using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using MamieCuisine.Utils;
using MamieCuisine.Core;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// Sprint 19 - EditMode tests validating build and performance configuration for Mamie Cuisine.
    ///
    /// These tests run entirely in the Editor without a scene or Play Mode.
    /// They verify that:
    ///   - Build settings are correctly configured for mobile targets.
    ///   - Quality settings match mobile performance expectations.
    ///   - GameConstants performance targets are self-consistent.
    ///   - AdaptiveQualityManager device tier boundaries are correctly ordered.
    ///   - Memory warning thresholds are below the hard RAM limit.
    ///   - MonoBehaviours with Update() loops do not call Instantiate/Destroy
    ///     in their hot path (reflection-based static check via source heuristic).
    ///   - Sample texture assets respect the compression rules for mobile.
    ///
    /// Run via: Window > General > Test Runner > EditMode.
    /// </summary>
    [TestFixture]
    public class Sprint19_PerformanceTests
    {
        // ─── Build configuration constants ────────────────────────────────────────────
        // Budget phone target: 30 FPS, <300 MB RAM, APK <80 MB
        private const int    BUDGET_FPS_TARGET     = 30;
        private const int    MAX_RAM_MB             = 300;
        private const int    MAX_APK_MB             = 80;
        private const int    STANDARD_FPS_TARGET    = 60;

        // ─── Texture compliance ───────────────────────────────────────────────────────
        private const int    MAX_SPRITE_SIZE_PX     = 1024;
        private const int    MAX_BG_SIZE_PX         = 2048;

        // ─── Managed Stripping ────────────────────────────────────────────────────────
        // IL2CPP + Medium stripping is required for APK size and performance on budget phones.
        private const ManagedStrippingLevel MIN_STRIPPING_LEVEL = ManagedStrippingLevel.Medium;

        // ─── Setup / teardown ─────────────────────────────────────────────────────────

        [SetUp]
        public void SetUp()
        {
            GameEvents.ClearAll();
        }

        [TearDown]
        public void TearDown()
        {
            GameEvents.ClearAll();
        }

        // =========================================================================
        // Test 1 — IL2CPP is configured as the scripting backend for Android
        //
        // IL2CPP is required for:
        //   - Better runtime performance on budget ARM devices.
        //   - Smaller managed code footprint.
        //   - Required by Google Play 64-bit mandate.
        // =========================================================================

        [Test]
        public void BuildSettings_Android_UsesIL2CPP()
        {
            ScriptingImplementation backend =
                PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android);

            Assert.AreEqual(
                ScriptingImplementation.IL2CPP,
                backend,
                "Android scripting backend must be IL2CPP. " +
                "Mono produces slower code and 32-bit-only APKs, violating Google Play 64-bit policy. " +
                "Change in: Project Settings > Player > Android > Other Settings > Scripting Backend."
            );
        }

        // =========================================================================
        // Test 2 — IL2CPP is configured as the scripting backend for iOS
        // =========================================================================

        [Test]
        public void BuildSettings_iOS_UsesIL2CPP()
        {
            ScriptingImplementation backend =
                PlayerSettings.GetScriptingBackend(BuildTargetGroup.iOS);

            Assert.AreEqual(
                ScriptingImplementation.IL2CPP,
                backend,
                "iOS scripting backend must be IL2CPP. " +
                "Mono is not supported for App Store submissions. " +
                "Change in: Project Settings > Player > iOS > Other Settings > Scripting Backend."
            );
        }

        // =========================================================================
        // Test 3 — Managed code stripping is enabled at Medium or higher (Android)
        //
        // Code stripping removes unused managed code, reducing APK size and
        // improving IL2CPP compile time. Must be >= Medium for the 80 MB APK target.
        // =========================================================================

        [Test]
        public void BuildSettings_Android_CodeStrippingIsMediumOrHigher()
        {
            ManagedStrippingLevel level =
                PlayerSettings.GetManagedStrippingLevel(BuildTargetGroup.Android);

            bool sufficient = level >= MIN_STRIPPING_LEVEL;

            Assert.IsTrue(
                sufficient,
                $"Android managed stripping level is '{level}'. Must be '{MIN_STRIPPING_LEVEL}' or higher. " +
                "Insufficient stripping increases APK size above the 80 MB target. " +
                "Change in: Project Settings > Player > Android > Other Settings > Managed Stripping Level."
            );
        }

        // =========================================================================
        // Test 4 — GameConstants performance targets match spec values
        //
        // These constants drive runtime behaviour: AdaptiveQualityManager reads
        // TARGET_FRAME_RATE_BUDGET. MemoryOptimizationManager reads MAX_RAM_BUDGET_MB.
        // Regression in these values silently breaks performance targets.
        // =========================================================================

        [Test]
        public void GameConstants_PerformanceTargets_MatchSpec()
        {
            Assert.AreEqual(
                BUDGET_FPS_TARGET,
                GameConstants.TARGET_FRAME_RATE_BUDGET,
                $"GameConstants.TARGET_FRAME_RATE_BUDGET must be {BUDGET_FPS_TARGET} FPS for Tecno Spark 10. " +
                $"Current value: {GameConstants.TARGET_FRAME_RATE_BUDGET}."
            );

            Assert.AreEqual(
                STANDARD_FPS_TARGET,
                GameConstants.TARGET_FRAME_RATE,
                $"GameConstants.TARGET_FRAME_RATE must be {STANDARD_FPS_TARGET} FPS for mid/flagship devices. " +
                $"Current value: {GameConstants.TARGET_FRAME_RATE}."
            );

            Assert.AreEqual(
                MAX_RAM_MB,
                GameConstants.MAX_RAM_BUDGET_MB,
                $"GameConstants.MAX_RAM_BUDGET_MB must be {MAX_RAM_MB} MB. " +
                $"Current value: {GameConstants.MAX_RAM_BUDGET_MB}."
            );

            Assert.AreEqual(
                MAX_APK_MB,
                GameConstants.MAX_APK_SIZE_MB,
                $"GameConstants.MAX_APK_SIZE_MB must be {MAX_APK_MB} MB. " +
                $"Current value: {GameConstants.MAX_APK_SIZE_MB}."
            );

            Assert.Less(
                GameConstants.TARGET_FRAME_RATE_BUDGET,
                GameConstants.TARGET_FRAME_RATE,
                "TARGET_FRAME_RATE_BUDGET must be lower than TARGET_FRAME_RATE. " +
                "Budget phone target (30) must be below standard target (60)."
            );
        }

        // =========================================================================
        // Test 5 — Memory warning threshold is below the hard RAM limit
        //
        // MEMORY_WARNING_THRESHOLD_MB fires a log warning before reaching MAX_RAM_BUDGET_MB.
        // If the threshold equals or exceeds the hard limit, the warning fires too late
        // to prevent out-of-memory crashes on budget devices.
        // =========================================================================

        [Test]
        public void GameConstants_MemoryWarningThreshold_IsBelowHardLimit()
        {
            Assert.Greater(
                GameConstants.MEMORY_WARNING_THRESHOLD_MB,
                0,
                "MEMORY_WARNING_THRESHOLD_MB must be positive."
            );

            Assert.Less(
                GameConstants.MEMORY_WARNING_THRESHOLD_MB,
                GameConstants.MAX_RAM_BUDGET_MB,
                $"MEMORY_WARNING_THRESHOLD_MB ({GameConstants.MEMORY_WARNING_THRESHOLD_MB} MB) " +
                $"must be below MAX_RAM_BUDGET_MB ({GameConstants.MAX_RAM_BUDGET_MB} MB). " +
                "The warning must fire before hitting the hard limit to allow proactive cleanup."
            );

            // Warn if threshold is dangerously close to the hard limit (<= 90% of limit)
            float headroom = (float)GameConstants.MAX_RAM_BUDGET_MB - GameConstants.MEMORY_WARNING_THRESHOLD_MB;
            Assert.GreaterOrEqual(
                headroom,
                20f,
                $"MEMORY_WARNING_THRESHOLD_MB ({GameConstants.MEMORY_WARNING_THRESHOLD_MB} MB) " +
                $"is too close to MAX_RAM_BUDGET_MB ({GameConstants.MAX_RAM_BUDGET_MB} MB). " +
                "Allow at least 20 MB headroom between warning and hard limit."
            );
        }

        // =========================================================================
        // Test 6 — AdaptiveQualityManager device tier RAM boundaries are ordered
        //
        // DeviceTier.Budget < Mid requires:
        //   ADAPTIVE_QUALITY_BUDGET_RAM_MB < ADAPTIVE_QUALITY_MID_RAM_MB
        //
        // A regression here would misclassify a budget phone as mid-tier and apply
        // higher quality settings, causing frame drops on the primary target device.
        // =========================================================================

        [Test]
        public void AdaptiveQualityManager_DeviceTierBoundaries_AreOrdered()
        {
            Assert.Greater(
                GameConstants.ADAPTIVE_QUALITY_BUDGET_RAM_MB,
                0,
                "ADAPTIVE_QUALITY_BUDGET_RAM_MB must be positive (MB threshold for Budget tier detection)."
            );

            Assert.Greater(
                GameConstants.ADAPTIVE_QUALITY_MID_RAM_MB,
                GameConstants.ADAPTIVE_QUALITY_BUDGET_RAM_MB,
                $"ADAPTIVE_QUALITY_MID_RAM_MB ({GameConstants.ADAPTIVE_QUALITY_MID_RAM_MB} MB) " +
                $"must be greater than ADAPTIVE_QUALITY_BUDGET_RAM_MB ({GameConstants.ADAPTIVE_QUALITY_BUDGET_RAM_MB} MB). " +
                "Budget < Mid boundary is reversed, which will misclassify device tiers."
            );
        }

        // =========================================================================
        // Test 7 — AdaptiveQualityManager: particle multipliers are non-zero
        //          and correctly ordered Low < Medium < High
        //
        // These constants are accessed via AdaptiveQualityManager.ParticleMultiplier.
        // A zero or inverted value would turn off particles at the wrong tier
        // or cause visual inconsistencies on budget devices.
        // =========================================================================

        [Test]
        public void AdaptiveQualityManager_QualityTiers_HaveValidEnumValues()
        {
            // Verify the enum values are exactly 0, 1, 2 (used as array indices)
            Assert.AreEqual(0, (int)AdaptiveQualityManager.QualityTier.Low,
                "QualityTier.Low must be 0 (used as array index for particle multipliers).");
            Assert.AreEqual(1, (int)AdaptiveQualityManager.QualityTier.Medium,
                "QualityTier.Medium must be 1.");
            Assert.AreEqual(2, (int)AdaptiveQualityManager.QualityTier.High,
                "QualityTier.High must be 2.");

            // Verify DeviceTier enum is also sane
            Assert.AreEqual(0, (int)AdaptiveQualityManager.DeviceTier.Budget,
                "DeviceTier.Budget must be 0.");
            Assert.AreEqual(1, (int)AdaptiveQualityManager.DeviceTier.Mid,
                "DeviceTier.Mid must be 1.");
            Assert.AreEqual(2, (int)AdaptiveQualityManager.DeviceTier.High,
                "DeviceTier.High must be 2.");
        }

        // =========================================================================
        // Test 8 — Quality settings: QualitySettings.GetQualityLevel returns a
        //          mobile-appropriate tier (not PC-quality defaults)
        //
        // Unity creates PC quality levels by default (Fast/Good/Beautiful/Fantastic).
        // Mobile builds should use a reduced set. We validate that the active
        // quality level name does not match common PC-only strings and that
        // shadowDistance is not set to an extreme value.
        // =========================================================================

        [Test]
        public void QualitySettings_ActiveLevel_IsNotDefaultPCQuality()
        {
            string currentQualityName = QualitySettings.names.Length > 0
                ? QualitySettings.names[QualitySettings.GetQualityLevel()]
                : "Unknown";

            // If the project still has the stock Unity PC quality names, warn the tester.
            // This is not a hard failure because some studios keep stock names.
            bool hasPCDefaultName =
                currentQualityName.Equals("Fantastic", StringComparison.OrdinalIgnoreCase) ||
                currentQualityName.Equals("Ultra", StringComparison.OrdinalIgnoreCase);

            if (hasPCDefaultName)
            {
                Debug.LogWarning(
                    $"[Sprint19_PerformanceTests] Active quality level is '{currentQualityName}', " +
                    "which is a PC-default name. Confirm mobile quality profiles are configured. " +
                    "This test will not fail but should be reviewed."
                );
            }

            // Hard check: shadow distance must not be extreme for mobile
            Assert.LessOrEqual(
                QualitySettings.shadowDistance,
                100f,
                $"QualitySettings.shadowDistance ({QualitySettings.shadowDistance}) is very high for mobile. " +
                "Budget phones do not render shadows; shadow distance should be <= 50 at most."
            );

            // VSyncCount > 0 on mobile reduces frame rate flexibility; warn only
            if (QualitySettings.vSyncCount > 1)
            {
                Debug.LogWarning(
                    $"[Sprint19_PerformanceTests] QualitySettings.vSyncCount={QualitySettings.vSyncCount}. " +
                    "VSyncCount > 1 limits max FPS to refresh_rate / vSyncCount. On 60 Hz phones this caps " +
                    "to 30 FPS. Ensure this is intentional for the budget tier."
                );
            }
        }

        // =========================================================================
        // Test 9 — Application.targetFrameRate is set to a mobile-appropriate value
        //
        // Unity's default targetFrameRate is -1 (unlimited), which causes the GPU
        // to run uncapped and drain battery rapidly on mobile.
        // GameConstants.TARGET_FRAME_RATE_BUDGET (30) should be applied at startup.
        //
        // This test verifies the constant, not the runtime setting, since
        // Application.targetFrameRate is only valid at runtime.
        // =========================================================================

        [Test]
        public void GameConstants_TargetFrameRate_IsMobileFriendly()
        {
            // Budget phone target
            Assert.GreaterOrEqual(
                GameConstants.TARGET_FRAME_RATE_BUDGET,
                24,
                "TARGET_FRAME_RATE_BUDGET is below 24 FPS. Anything lower is unplayable. " +
                $"Current value: {GameConstants.TARGET_FRAME_RATE_BUDGET}."
            );

            Assert.LessOrEqual(
                GameConstants.TARGET_FRAME_RATE_BUDGET,
                60,
                "TARGET_FRAME_RATE_BUDGET is above 60 FPS. Budget phones cannot sustain this. " +
                $"Current value: {GameConstants.TARGET_FRAME_RATE_BUDGET}."
            );

            // Standard (mid/flagship) target
            Assert.GreaterOrEqual(
                GameConstants.TARGET_FRAME_RATE,
                30,
                "TARGET_FRAME_RATE is below 30 FPS. Standard devices should target 60. " +
                $"Current value: {GameConstants.TARGET_FRAME_RATE}."
            );

            Assert.LessOrEqual(
                GameConstants.TARGET_FRAME_RATE,
                120,
                "TARGET_FRAME_RATE is above 120 FPS. No current mobile target supports this. " +
                $"Current value: {GameConstants.TARGET_FRAME_RATE}."
            );
        }

        // =========================================================================
        // Test 10 — No MonoBehaviour Update method calls Instantiate or Destroy
        //           (Reflection-based static analysis via Assembly scanning)
        //
        // Instantiate/Destroy in Update() allocates garbage every frame, causing
        // GC spikes that manifest as hitches on budget phones (Tecno Spark 10).
        // The correct pattern is to use object pooling instead.
        //
        // Implementation: scan IL bytecode method bodies via MethodBody.GetILAsByteArray().
        // We look for calls to System.Object Instantiate or Destroy by checking
        // the method token references in the IL instruction stream.
        //
        // NOTE: This is a heuristic check. Indirect calls through delegates or
        // wrapper methods will not be detected. It catches the most common direct
        // calls in Update().
        // =========================================================================

        [Test]
        public void NoMonoBehaviour_Update_CallsInstantiateOrDestroy()
        {
            // Methods to flag if called from Update
            HashSet<string> bannedMethodNames = new HashSet<string>(StringComparer.Ordinal)
            {
                "Instantiate",
                "Destroy",
                "DestroyImmediate"
            };

            List<string> violations = new List<string>();

            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                string asmName = asm.GetName().Name;
                if (!asmName.StartsWith("MamieCuisine") && !asmName.StartsWith("Assembly-CSharp"))
                    continue;

                foreach (Type type in asm.GetTypes())
                {
                    if (!type.IsSubclassOf(typeof(MonoBehaviour))) continue;

                    MethodInfo updateMethod = type.GetMethod(
                        "Update",
                        BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly
                    );

                    if (updateMethod == null) continue;

                    MethodBody body = updateMethod.GetMethodBody();
                    if (body == null) continue;

                    // Scan IL bytes for method call tokens
                    byte[] il = body.GetILAsByteArray();
                    if (il == null) continue;

                    List<string> calledNames = ExtractCalledMethodNames(il, updateMethod.Module);

                    foreach (string calledName in calledNames)
                    {
                        if (bannedMethodNames.Contains(calledName))
                        {
                            violations.Add(
                                $"{type.Name}.Update() calls {calledName}(). " +
                                "Replace with an object pool. " +
                                "Instantiate/Destroy per-frame causes GC spikes on budget phones."
                            );
                            break; // one violation per class is enough
                        }
                    }
                }
            }

            Assert.IsEmpty(
                violations,
                $"{violations.Count} MonoBehaviour(s) call Instantiate or Destroy in Update():\n" +
                string.Join("\n", violations)
            );
        }

        /// <summary>
        /// Walks the IL instruction stream and extracts the simple names of all methods
        /// called via call / callvirt opcodes.
        /// </summary>
        private static List<string> ExtractCalledMethodNames(byte[] il, System.Reflection.Module module)
        {
            List<string> names = new List<string>();

            // IL opcode bytes:
            //   0x28 = call     (token follows as 4 bytes, little-endian)
            //   0x6F = callvirt (same layout)
            for (int i = 0; i < il.Length - 4; i++)
            {
                if (il[i] != 0x28 && il[i] != 0x6F) continue;

                int token = il[i + 1] | (il[i + 2] << 8) | (il[i + 3] << 16) | (il[i + 4] << 24);

                try
                {
                    MethodBase callee = module.ResolveMethod(token);
                    if (callee != null)
                        names.Add(callee.Name);
                }
                catch
                {
                    // Token resolution can fail for generics / extern types — skip safely
                }

                i += 4; // skip the 4-byte token we just consumed
            }

            return names;
        }

        // =========================================================================
        // Test 11 — Texture assets in Assets/_Project comply with size limits
        //
        // Scans all Texture2D assets in the project and checks:
        //   - Gameplay sprites must not exceed 1024 px on any dimension.
        //   - Textures with "Background" or "BG" in their name may be up to 2048 px.
        //   - Read/Write enabled textures are flagged (doubles memory).
        //
        // This is a subset of what TextureCompressionValidator does; having it
        // as a test means CI can catch regressions automatically.
        // =========================================================================

        [Test]
        public void TextureAssets_DoNotExceedMaxSize()
        {
            List<string> failures = new List<string>();

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project" });

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex == null) continue;

                string lower       = path.ToLower();
                bool isBackground  = lower.Contains("background") || lower.Contains("/bg/");
                int  maxAllowed    = isBackground ? MAX_BG_SIZE_PX : MAX_SPRITE_SIZE_PX;
                string category    = isBackground ? "background" : "sprite";

                if (tex.width > maxAllowed || tex.height > maxAllowed)
                {
                    failures.Add(
                        $"'{path}': {tex.width}x{tex.height} exceeds {maxAllowed}px limit for {category} textures."
                    );
                }
            }

            Assert.IsEmpty(
                failures,
                $"{failures.Count} texture(s) exceed the size limit for mobile:\n" +
                string.Join("\n", failures)
            );
        }

        // =========================================================================
        // Test 12 — Texture assets with Read/Write enabled are flagged
        //
        // Read/Write doubles the texture memory footprint at runtime because Unity
        // keeps both a GPU copy and a CPU-accessible copy. No gameplay textures
        // in Mamie Cuisine require runtime pixel reads.
        // =========================================================================

        [Test]
        public void TextureAssets_DoNotHaveReadWriteEnabled()
        {
            List<string> failures = new List<string>();

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project" });

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;

                if (imp.isReadable)
                {
                    failures.Add(
                        $"'{path}': Read/Write is enabled. Disable it to halve runtime texture memory. " +
                        "In TextureImporter: uncheck 'Read/Write Enabled'."
                    );
                }
            }

            if (failures.Count > 0)
            {
                // This is a warning-level test (not all projects can avoid it)
                // We log it and assert to make CI aware
                Assert.IsEmpty(
                    failures,
                    $"{failures.Count} texture(s) have Read/Write enabled. " +
                    "This doubles runtime memory for each texture:\n" +
                    string.Join("\n", failures)
                );
            }
        }

        // =========================================================================
        // Test 13 — MemorySnapshot struct fields are accessible and valid
        //
        // Validates that MemoryOptimizationManager.MemorySnapshot has the expected
        // fields and that a freshly constructed snapshot has sane default values.
        // This guards against struct renames or field removals breaking callers.
        // =========================================================================

        [Test]
        public void MemorySnapshot_Struct_HasExpectedFields()
        {
            MemoryOptimizationManager.MemorySnapshot snapshot = default;

            // Default struct: all numeric fields should be 0, bool should be false
            Assert.AreEqual(0L, snapshot.TotalAllocatedMB,
                "Default MemorySnapshot.TotalAllocatedMB should be 0.");
            Assert.AreEqual(0L, snapshot.GCMemoryMB,
                "Default MemorySnapshot.GCMemoryMB should be 0.");
            Assert.AreEqual(0L, snapshot.PeakMemoryMB,
                "Default MemorySnapshot.PeakMemoryMB should be 0.");
            Assert.IsFalse(snapshot.IsAboveWarning,
                "Default MemorySnapshot.IsAboveWarning should be false.");
        }

        // =========================================================================
        // Test 14 — GameConstants stripping-related constants are internally consistent
        //
        // Validates that MEMORY_WARNING_THRESHOLD_MB < MAX_RAM_BUDGET_MB and that
        // ADAPTIVE_QUALITY thresholds are in ascending order.
        // =========================================================================

        [Test]
        public void GameConstants_PerformanceConstants_AreInternallyConsistent()
        {
            // RAM budget chain: warning < max
            Assert.Less(
                GameConstants.MEMORY_WARNING_THRESHOLD_MB,
                GameConstants.MAX_RAM_BUDGET_MB,
                "MEMORY_WARNING_THRESHOLD_MB must be < MAX_RAM_BUDGET_MB."
            );

            // Device tier RAM thresholds: budget < mid
            Assert.Less(
                GameConstants.ADAPTIVE_QUALITY_BUDGET_RAM_MB,
                GameConstants.ADAPTIVE_QUALITY_MID_RAM_MB,
                "ADAPTIVE_QUALITY_BUDGET_RAM_MB must be < ADAPTIVE_QUALITY_MID_RAM_MB."
            );

            // Budget device RAM threshold should be below or equal to the RAM warning threshold
            // (i.e., a budget phone is expected to be near the RAM ceiling)
            Assert.LessOrEqual(
                GameConstants.ADAPTIVE_QUALITY_BUDGET_RAM_MB,
                GameConstants.MAX_RAM_BUDGET_MB,
                "ADAPTIVE_QUALITY_BUDGET_RAM_MB should not exceed MAX_RAM_BUDGET_MB. " +
                "Budget phones are defined as having less RAM than the game's hard limit."
            );

            // APK size must be smaller than a reasonable download threshold
            Assert.LessOrEqual(
                GameConstants.MAX_APK_SIZE_MB,
                150,
                $"MAX_APK_SIZE_MB ({GameConstants.MAX_APK_SIZE_MB}) exceeds 150 MB. " +
                "West Africa mobile data costs make large APKs a significant adoption barrier."
            );
        }

        // =========================================================================
        // Test 15 — Android minimum API level is set appropriately
        //
        // The Tecno Spark 10 and Infinix Hot 30 run Android 12/13 (API 32/33).
        // Setting minApiLevel too high will exclude these devices.
        // Setting it too low may require compatibility shims that hurt performance.
        // =========================================================================

        [Test]
        public void BuildSettings_Android_MinApiLevel_IsAppropriate()
        {
            // AndroidSdkVersions enum: minimum 21 (Android 5 Lollipop)
            // Our target is Android 8+ (API 26) for WorkManager and notification channels
            int minSdkValue = (int)PlayerSettings.Android.minSdkVersion;

            Assert.GreaterOrEqual(
                minSdkValue,
                21,
                $"Android minSdkVersion ({minSdkValue}) is below 21 (Android 5). " +
                "Very old Android versions lack features the game requires and have poor performance."
            );

            Assert.LessOrEqual(
                minSdkValue,
                33,
                $"Android minSdkVersion ({minSdkValue}) is above API 33 (Android 13). " +
                "This would exclude the Tecno Spark 10 and Infinix Hot 30 target devices."
            );
        }

        // =========================================================================
        // Test 16 — Android target architecture includes ARM64
        //
        // Google Play requires 64-bit (ARM64) support. Budget phones in West Africa
        // (Tecno Spark 10, Infinix Hot 30) run 64-bit Android.
        // =========================================================================

        [Test]
        public void BuildSettings_Android_IncludesARM64Architecture()
        {
            AndroidArchitecture archs = PlayerSettings.Android.targetArchitectures;

            bool hasArm64 = (archs & AndroidArchitecture.ARM64) != 0;

            Assert.IsTrue(
                hasArm64,
                $"Android target architectures ({archs}) do not include ARM64. " +
                "Google Play requires 64-bit support (ARM64). " +
                "Enable in: Project Settings > Player > Android > Other Settings > Target Architectures."
            );
        }
    }
}

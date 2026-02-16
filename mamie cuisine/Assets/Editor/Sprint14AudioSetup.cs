using UnityEditor;
using UnityEngine;
using System.IO;
using System.Reflection;

/// <summary>
/// Sprint 14 editor setup tool: creates AudioManager prefab hierarchy,
/// generates silent placeholder audio clips, auto-assigns them,
/// validates all Sprint 14 deliverables.
///
/// Menu: Mamie Cuisine > Sprint 14 > Setup Complet (Placeholders + AudioManager)
/// Menu: Mamie Cuisine > Sprint 14 > Validate Deliverables
/// Menu: Mamie Cuisine > Sprint 14 > Log Deliverables Summary
/// </summary>
public static class Sprint14AudioSetup
{
    private const string AUDIO_ROOT = "Assets/_Project/Audio";
    private const string SFX_FOLDER = "Assets/_Project/Audio/SFX";
    private const string MUSIC_FOLDER = "Assets/_Project/Audio/Music";

    #region Placeholder Audio Names

    private static readonly string[] SfxNames = new string[]
    {
        "SFX_Swap",
        "SFX_MatchFiller",
        "SFX_MatchRecipe",
        "SFX_Match4Elan",
        "SFX_Match5Tornade",
        "SFX_ActivationElan",
        "SFX_ActivationExplosion",
        "SFX_ActivationTornade",
        "SFX_TornadeMega",
        "SFX_CascadeX3",
        "SFX_CascadeX5Djakouadjo",
        "SFX_CaurisCoins",
        "SFX_StarWon",
        "SFX_FireLow",
        "SFX_FireOut",
        "SFX_MarketAmbiance",
        "SFX_KitchenAmbiance"
    };

    private static readonly string[] MusicNames = new string[]
    {
        "Music_Menu",
        "Music_Market",
        "Music_KitchenLayer0",
        "Music_KitchenLayer1",
        "Music_KitchenLayer2",
        "Music_KitchenLayer3",
        "Music_MamieChallenge",
        "Music_VictoryStinger",
        "Music_DefeatStinger"
    };

    #endregion

    #region Menu Items

    [MenuItem("Mamie Cuisine/Sprint 14/Setup Complet (Placeholders + AudioManager)")]
    public static void SetupComplet()
    {
        // Step 1: Create placeholder audio files
        CreatePlaceholderAudioFiles();

        // Step 2: Create AudioManager in scene
        SetupAudioManagerInScene();

        // Step 3: Auto-assign clips
        AssignClipsToComponents();

        EditorUtility.DisplayDialog("Sprint 14 - Setup Complet",
            "Setup termine !\n\n" +
            "1. Fichiers audio placeholder crees dans Assets/_Project/Audio/\n" +
            "2. [AudioManager] cree dans la scene\n" +
            "3. Clips auto-assignes aux composants\n\n" +
            "Sauvegarde la scene (Ctrl+S) pour persister.\n" +
            "Remplace les placeholders par tes vrais sons plus tard.",
            "OK");
    }

    [MenuItem("Mamie Cuisine/Sprint 14/1. Creer Placeholders Audio")]
    public static void CreatePlaceholderAudioFiles()
    {
        EnsureDirectoryExists(AUDIO_ROOT);
        EnsureDirectoryExists(SFX_FOLDER);
        EnsureDirectoryExists(MUSIC_FOLDER);

        int created = 0;

        // Create SFX placeholders (short: 0.1s)
        foreach (string name in SfxNames)
        {
            string path = $"{SFX_FOLDER}/{name}.wav";
            if (!File.Exists(PathToAbsolute(path)))
            {
                CreateSilentWav(PathToAbsolute(path), 0.1f);
                created++;
            }
        }

        // Create Music placeholders (longer: 2s for stingers, 5s for loops)
        foreach (string name in MusicNames)
        {
            string path = $"{MUSIC_FOLDER}/{name}.wav";
            if (!File.Exists(PathToAbsolute(path)))
            {
                float duration = name.Contains("Stinger") ? 2f : 5f;
                CreateSilentWav(PathToAbsolute(path), duration);
                created++;
            }
        }

        AssetDatabase.Refresh();
        Debug.Log($"[Sprint14] Cree {created} fichiers audio placeholder.");
    }

    [MenuItem("Mamie Cuisine/Sprint 14/2. Setup AudioManager dans Scene")]
    public static void SetupAudioManagerInScene()
    {
        var existing = Object.FindFirstObjectByType<MamieCuisine.Audio.AudioManager>();
        if (existing != null)
        {
            Debug.Log("[Sprint14] AudioManager existe deja dans la scene.");
            return;
        }

        var audioManagerGO = new GameObject("[AudioManager]");
        Undo.RegisterCreatedObjectUndo(audioManagerGO, "Create AudioManager");

        audioManagerGO.AddComponent<MamieCuisine.Audio.AudioManager>();

        var musicCtrl = new GameObject("MusicController");
        musicCtrl.transform.SetParent(audioManagerGO.transform, false);
        musicCtrl.AddComponent<MamieCuisine.Audio.MusicController>();

        var sfxCtrl = new GameObject("SFXController");
        sfxCtrl.transform.SetParent(audioManagerGO.transform, false);
        sfxCtrl.AddComponent<MamieCuisine.Audio.SFXController>();

        var hapticCtrl = new GameObject("HapticFeedbackController");
        hapticCtrl.transform.SetParent(audioManagerGO.transform, false);
        hapticCtrl.AddComponent<MamieCuisine.Audio.HapticFeedbackController>();

        var feedbackOrch = new GameObject("FeedbackOrchestrator");
        feedbackOrch.transform.SetParent(audioManagerGO.transform, false);
        feedbackOrch.AddComponent<MamieCuisine.Audio.FeedbackOrchestrator>();

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());

        Debug.Log("[Sprint14] [AudioManager] cree avec 4 controllers enfants.");
    }

    [MenuItem("Mamie Cuisine/Sprint 14/3. Assigner Clips aux Composants")]
    public static void AssignClipsToComponents()
    {
        var audioManager = Object.FindFirstObjectByType<MamieCuisine.Audio.AudioManager>();
        if (audioManager == null)
        {
            Debug.LogError("[Sprint14] AudioManager introuvable dans la scene. Lance 'Setup AudioManager' d'abord.");
            return;
        }

        // Assign music clips to AudioManager via SerializedObject
        var amSO = new SerializedObject(audioManager);

        SetClipField(amSO, "_menuMusic", $"{MUSIC_FOLDER}/Music_Menu.wav");
        SetClipField(amSO, "_marketMusic", $"{MUSIC_FOLDER}/Music_Market.wav");
        SetClipField(amSO, "_mamieChallengeMusic", $"{MUSIC_FOLDER}/Music_MamieChallenge.wav");
        SetClipField(amSO, "_victoryStinger", $"{MUSIC_FOLDER}/Music_VictoryStinger.wav");
        SetClipField(amSO, "_defeatStinger", $"{MUSIC_FOLDER}/Music_DefeatStinger.wav");

        // Kitchen layers array
        var kitchenProp = amSO.FindProperty("_kitchenLayers");
        if (kitchenProp != null)
        {
            kitchenProp.arraySize = 4;
            for (int i = 0; i < 4; i++)
            {
                string fileName = $"Music_KitchenLayer{i}.wav";
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{MUSIC_FOLDER}/{fileName}");
                if (clip == null)
                    clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{SFX_FOLDER}/{fileName}");
                kitchenProp.GetArrayElementAtIndex(i).objectReferenceValue = clip;
            }
        }

        amSO.ApplyModifiedProperties();
        Debug.Log("[Sprint14] Clips musique assignes a AudioManager.");

        // Assign SFX clips to SFXController
        var sfxController = Object.FindFirstObjectByType<MamieCuisine.Audio.SFXController>();
        if (sfxController != null)
        {
            var sfxSO = new SerializedObject(sfxController);

            SetClipField(sfxSO, "_sfxSwap", $"{SFX_FOLDER}/SFX_Swap.wav");
            SetClipField(sfxSO, "_sfxMatchFiller", $"{SFX_FOLDER}/SFX_MatchFiller.wav");
            SetClipField(sfxSO, "_sfxMatchRecipe", $"{SFX_FOLDER}/SFX_MatchRecipe.wav");
            SetClipField(sfxSO, "_sfxMatch4Elan", $"{SFX_FOLDER}/SFX_Match4Elan.wav");
            SetClipField(sfxSO, "_sfxMatch5Tornade", $"{SFX_FOLDER}/SFX_Match5Tornade.wav");
            SetClipField(sfxSO, "_sfxActivationElan", $"{SFX_FOLDER}/SFX_ActivationElan.wav");
            SetClipField(sfxSO, "_sfxActivationExplosion", $"{SFX_FOLDER}/SFX_ActivationExplosion.wav");
            SetClipField(sfxSO, "_sfxActivationTornade", $"{SFX_FOLDER}/SFX_ActivationTornade.wav");
            SetClipField(sfxSO, "_sfxTornadeMega", $"{SFX_FOLDER}/SFX_TornadeMega.wav");
            SetClipField(sfxSO, "_sfxCascadeX3", $"{SFX_FOLDER}/SFX_CascadeX3.wav");
            SetClipField(sfxSO, "_sfxCascadeX5Djakouadjo", $"{SFX_FOLDER}/SFX_CascadeX5Djakouadjo.wav");
            SetClipField(sfxSO, "_sfxCaurisCoins", $"{SFX_FOLDER}/SFX_CaurisCoins.wav");
            SetClipField(sfxSO, "_sfxStarWon", $"{SFX_FOLDER}/SFX_StarWon.wav");
            SetClipField(sfxSO, "_sfxFireLow", $"{SFX_FOLDER}/SFX_FireLow.wav");
            SetClipField(sfxSO, "_sfxFireOut", $"{SFX_FOLDER}/SFX_FireOut.wav");
            SetClipField(sfxSO, "_sfxMarketAmbiance", $"{SFX_FOLDER}/SFX_MarketAmbiance.wav");
            SetClipField(sfxSO, "_sfxKitchenAmbiance", $"{SFX_FOLDER}/SFX_KitchenAmbiance.wav");

            sfxSO.ApplyModifiedProperties();
            Debug.Log("[Sprint14] Clips SFX assignes a SFXController.");
        }
        else
        {
            Debug.LogWarning("[Sprint14] SFXController introuvable dans la scene.");
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
    }

    [MenuItem("Mamie Cuisine/Sprint 14/Validate Deliverables")]
    public static void ValidateDeliverables()
    {
        int issues = 0;
        string report = "=== Sprint 14 Validation Report ===\n\n";

        // 1. Check AudioManager exists in scene
        report += "[Scene Objects]\n";
        var audioManager = Object.FindFirstObjectByType<MamieCuisine.Audio.AudioManager>();
        report += $"  AudioManager: {(audioManager != null ? "FOUND" : "MISSING")}\n";
        if (audioManager == null) issues++;

        // 2. Check audio files exist
        report += "\n[Audio Files]\n";
        foreach (string name in SfxNames)
        {
            string path = $"{SFX_FOLDER}/{name}.wav";
            bool exists = AssetDatabase.LoadAssetAtPath<AudioClip>(path) != null;
            if (!exists) { report += $"  MISSING: {path}\n"; issues++; }
        }
        foreach (string name in MusicNames)
        {
            string path = $"{MUSIC_FOLDER}/{name}.wav";
            bool exists = AssetDatabase.LoadAssetAtPath<AudioClip>(path) != null;
            if (!exists) { report += $"  MISSING: {path}\n"; issues++; }
        }
        if (issues == 0) report += "  All 26 audio files: OK\n";

        // 3. Check clips assigned
        report += "\n[Clip Assignments]\n";
        if (audioManager != null)
        {
            var amSO = new SerializedObject(audioManager);
            string[] musicFields = { "_menuMusic", "_marketMusic", "_mamieChallengeMusic", "_victoryStinger", "_defeatStinger" };
            foreach (string field in musicFields)
            {
                var prop = amSO.FindProperty(field);
                bool assigned = prop != null && prop.objectReferenceValue != null;
                if (!assigned) { report += $"  AudioManager.{field}: NOT ASSIGNED\n"; issues++; }
            }

            var kitchenProp = amSO.FindProperty("_kitchenLayers");
            if (kitchenProp != null && kitchenProp.arraySize == 4)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (kitchenProp.GetArrayElementAtIndex(i).objectReferenceValue == null)
                    {
                        report += $"  AudioManager._kitchenLayers[{i}]: NOT ASSIGNED\n";
                        issues++;
                    }
                }
            }
            else { report += "  AudioManager._kitchenLayers: MISSING/WRONG SIZE\n"; issues++; }
        }

        var sfxCtrl = Object.FindFirstObjectByType<MamieCuisine.Audio.SFXController>();
        if (sfxCtrl != null)
        {
            var sfxSO = new SerializedObject(sfxCtrl);
            string[] sfxFields = {
                "_sfxSwap", "_sfxMatchFiller", "_sfxMatchRecipe", "_sfxMatch4Elan", "_sfxMatch5Tornade",
                "_sfxActivationElan", "_sfxActivationExplosion", "_sfxActivationTornade", "_sfxTornadeMega",
                "_sfxCascadeX3", "_sfxCascadeX5Djakouadjo", "_sfxCaurisCoins", "_sfxStarWon",
                "_sfxFireLow", "_sfxFireOut", "_sfxMarketAmbiance", "_sfxKitchenAmbiance"
            };
            foreach (string field in sfxFields)
            {
                var prop = sfxSO.FindProperty(field);
                bool assigned = prop != null && prop.objectReferenceValue != null;
                if (!assigned) { report += $"  SFXController.{field}: NOT ASSIGNED\n"; issues++; }
            }
        }
        else { report += "  SFXController: NOT IN SCENE\n"; issues++; }

        if (issues == 0) report += "  All clips assigned: OK\n";

        // 4. Check scripts
        report += "\n[Audio Scripts]\n";
        string[] audioScripts = {
            "Assets/_Project/Scripts/Audio/AudioManager.cs",
            "Assets/_Project/Scripts/Audio/MusicController.cs",
            "Assets/_Project/Scripts/Audio/SFXController.cs",
            "Assets/_Project/Scripts/Audio/HapticFeedbackController.cs",
            "Assets/_Project/Scripts/Audio/FeedbackOrchestrator.cs"
        };
        foreach (string scriptPath in audioScripts)
        {
            bool exists = File.Exists(Path.Combine(Application.dataPath, "..", scriptPath));
            if (!exists) { report += $"  MISSING: {scriptPath}\n"; issues++; }
        }
        if (issues == 0) report += "  All 5 audio scripts: OK\n";

        // 5. Check GameEvents Sprint 14 events
        report += "\n[GameEvents - Sprint 14]\n";
        var gameEventsType = typeof(MamieCuisine.Core.GameEvents);
        string[] eventNames = { "AudioVolumeChangedEvent", "ScreenShakeEvent", "MusicContextChangedEvent" };
        foreach (string evtName in eventNames)
        {
            var nested = gameEventsType.GetNestedType(evtName, BindingFlags.Public);
            if (nested == null) { report += $"  MISSING: {evtName}\n"; issues++; }
        }
        if (issues == 0) report += "  All 3 new events: OK\n";

        report += $"\n=== {issues} issue(s) found ===";
        Debug.Log(report);

        EditorUtility.DisplayDialog("Sprint 14 Validation",
            issues == 0
                ? "Tout est OK ! Voir la Console pour le rapport complet."
                : $"{issues} probleme(s) detecte(s). Voir la Console.",
            "OK");
    }

    #endregion

    #region Helpers

    private static void SetClipField(SerializedObject so, string fieldName, string assetPath)
    {
        var prop = so.FindProperty(fieldName);
        if (prop == null)
        {
            Debug.LogWarning($"[Sprint14] Champ '{fieldName}' introuvable.");
            return;
        }

        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);

        // Fallback: if clip not found in Music/, try SFX/ (and vice versa)
        if (clip == null && assetPath.Contains(MUSIC_FOLDER))
        {
            string fileName = Path.GetFileName(assetPath);
            clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{SFX_FOLDER}/{fileName}");
        }
        else if (clip == null && assetPath.Contains(SFX_FOLDER))
        {
            string fileName = Path.GetFileName(assetPath);
            clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{MUSIC_FOLDER}/{fileName}");
        }

        if (clip == null)
        {
            Debug.LogWarning($"[Sprint14] Clip introuvable: {assetPath}");
            return;
        }

        prop.objectReferenceValue = clip;
    }

    private static void EnsureDirectoryExists(string assetPath)
    {
        string fullPath = PathToAbsolute(assetPath);
        if (!Directory.Exists(fullPath))
        {
            Directory.CreateDirectory(fullPath);
            Debug.Log($"[Sprint14] Dossier cree: {assetPath}");
        }
    }

    private static string PathToAbsolute(string assetPath)
    {
        return Path.Combine(Application.dataPath, "..", assetPath);
    }

    /// <summary>
    /// Creates a silent WAV file (16-bit PCM, 44100Hz, mono).
    /// </summary>
    private static void CreateSilentWav(string absolutePath, float durationSeconds)
    {
        int sampleRate = 44100;
        short bitsPerSample = 16;
        short channels = 1;
        int numSamples = (int)(sampleRate * durationSeconds);
        int dataSize = numSamples * channels * (bitsPerSample / 8);

        using (var stream = new FileStream(absolutePath, FileMode.Create))
        using (var writer = new BinaryWriter(stream))
        {
            // RIFF header
            writer.Write(new char[] { 'R', 'I', 'F', 'F' });
            writer.Write(36 + dataSize); // file size - 8
            writer.Write(new char[] { 'W', 'A', 'V', 'E' });

            // fmt chunk
            writer.Write(new char[] { 'f', 'm', 't', ' ' });
            writer.Write(16); // chunk size
            writer.Write((short)1); // PCM format
            writer.Write(channels);
            writer.Write(sampleRate);
            writer.Write(sampleRate * channels * (bitsPerSample / 8)); // byte rate
            writer.Write((short)(channels * (bitsPerSample / 8))); // block align
            writer.Write(bitsPerSample);

            // data chunk (all zeros = silence)
            writer.Write(new char[] { 'd', 'a', 't', 'a' });
            writer.Write(dataSize);
            writer.Write(new byte[dataSize]);
        }
    }

    #endregion
}

using UnityEditor;
using UnityEngine;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Debug tools to reset game state (PlayerPrefs) for testing.
    /// Menu: Mamie Cuisine / Debug / ...
    /// </summary>
    public static class DebugResetEditor
    {
        // ── All known PlayerPrefs keys ───────────────────────────────────
        private static readonly string[] AllKeys =
        {
            // Progression
            "LevelProgress",
            "PlayerProgression",
            "player_data",

            // Economy
            "PlayerCauris",
            "PowerUpInventory_v2",
            "StarterKitGranted_v2",
            "CaurisTransactionLog",
            "DerniereChanceCount",

            // Lives
            "Lives_Count",
            "Lives_LastLossTimestamp",

            // Tutorial
            // TutorialLevel_{N}_Complete — cleared dynamically below
            // PowerUpTutorialSeen_{type} — cleared dynamically below

            // Mamie Stars
            "MamieStars",
            "LegendaryIngredients",

            // Daily Rewards
            "DailyReward_Streak",
            "DailyReward_LastClaimDate",

            // Credit Mamie
            "CreditMamie_LastClaimDate",

            // VIP
            "VIPStatus",
            "VIPExpiry",
            "VIPDailyClaim",
            "VIPWeeklyClaim",

            // Free Chest
            "FreeChestNextTime",

            // Audio (preserved by default, deleted in full reset)
            "MusicVolume",
            "SFXVolume",
            "VoiceVolume",

            // Offline
            "OfflineQueue",
        };

        // ================================================================
        //  FULL RESET (everything)
        // ================================================================

        [MenuItem("Mamie Cuisine/Debug/Reset TOUT le jeu (PlayerPrefs)")]
        public static void ResetAll()
        {
            if (!EditorUtility.DisplayDialog(
                "Reset complet",
                "Cela va supprimer TOUTES les données de sauvegarde :\n\n" +
                "• Progression (niveaux, étoiles)\n" +
                "• Cauris et inventaire\n" +
                "• Vies\n" +
                "• Tutorial (re-montre tout)\n" +
                "• Daily rewards\n" +
                "• VIP status\n" +
                "• Volumes audio\n\n" +
                "Continuer ?",
                "Oui, tout reset", "Annuler"))
            {
                return;
            }

            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();

            Debug.Log("[DebugReset] PlayerPrefs.DeleteAll() — TOUT supprimé. Relancez le jeu.");
            EditorUtility.DisplayDialog("Reset complet", "Toutes les données ont été supprimées.\nRelancez Play Mode.", "OK");
        }

        // ================================================================
        //  CLEAN ORPHANED KEYS (legacy splash flag, etc.)
        // ================================================================

        [MenuItem("Mamie Cuisine/Debug/Clean Orphan PlayerPrefs (splash_seen_v1)")]
        public static void CleanOrphans()
        {
            string[] orphanKeys = { "splash_seen_v1" };
            int deleted = 0;

            foreach (var key in orphanKeys)
            {
                if (PlayerPrefs.HasKey(key))
                {
                    PlayerPrefs.DeleteKey(key);
                    deleted++;
                    Debug.Log($"[DebugReset] Deleted orphan key: {key}");
                }
            }

            PlayerPrefs.Save();

            string msg = deleted > 0
                ? $"{deleted} clé(s) orpheline(s) supprimée(s)."
                : "Aucune clé orpheline trouvée.";

            EditorUtility.DisplayDialog("Clean Orphans", msg, "OK");
        }

        // ================================================================
        //  TUTORIAL ONLY
        // ================================================================

        [MenuItem("Mamie Cuisine/Debug/Reset Tutorial uniquement")]
        public static void ResetTutorial()
        {
            int deleted = 0;

            // Tutorial completion flags: TutorialLevel_1_Complete, TutorialLevel_2_Complete, etc.
            for (int i = 1; i <= 10; i++)
            {
                string key = $"TutorialLevel_{i}_Complete";
                if (PlayerPrefs.HasKey(key))
                {
                    PlayerPrefs.DeleteKey(key);
                    deleted++;
                    Debug.Log($"[DebugReset] Deleted: {key}");
                }
            }

            // PowerUp first-use tutorials: PowerUpTutorialSeen_EventailDeMamie, etc.
            string[] powerUpTypes = {
                "EventailDeMamie", "MarmiteMagique", "CoupeCoupe",
                "PimentFort", "EauMagique", "GriGri"
            };
            foreach (var type in powerUpTypes)
            {
                string key = $"PowerUpTutorialSeen_{type}";
                if (PlayerPrefs.HasKey(key))
                {
                    PlayerPrefs.DeleteKey(key);
                    deleted++;
                    Debug.Log($"[DebugReset] Deleted: {key}");
                }
            }

            PlayerPrefs.Save();

            string msg = deleted > 0
                ? $"Tutorial reset : {deleted} clé(s) supprimée(s).\nLe tuto sera re-montré au prochain Play."
                : "Aucune clé tutorial trouvée — le tuto n'a jamais été complété.";

            Debug.Log($"[DebugReset] Tutorial reset: {deleted} key(s) deleted.");
            EditorUtility.DisplayDialog("Reset Tutorial", msg, "OK");
        }

        // ================================================================
        //  PROGRESSION ONLY
        // ================================================================

        [MenuItem("Mamie Cuisine/Debug/Reset Progression uniquement")]
        public static void ResetProgression()
        {
            string[] keys = { "LevelProgress", "PlayerProgression", "player_data", "MamieStars", "LegendaryIngredients" };
            int deleted = 0;

            foreach (var key in keys)
            {
                if (PlayerPrefs.HasKey(key))
                {
                    PlayerPrefs.DeleteKey(key);
                    deleted++;
                    Debug.Log($"[DebugReset] Deleted: {key}");
                }
            }

            PlayerPrefs.Save();
            Debug.Log($"[DebugReset] Progression reset: {deleted} key(s) deleted.");
            EditorUtility.DisplayDialog("Reset Progression",
                $"{deleted} clé(s) supprimée(s).\nVous repartez au niveau 1.", "OK");
        }

        // ================================================================
        //  ECONOMY ONLY
        // ================================================================

        [MenuItem("Mamie Cuisine/Debug/Reset Economie (cauris, inventaire, vies)")]
        public static void ResetEconomy()
        {
            string[] keys = {
                "PlayerCauris", "PowerUpInventory_v2", "StarterKitGranted_v2",
                "CaurisTransactionLog", "DerniereChanceCount",
                "Lives_Count", "Lives_LastLossTimestamp",
                "FreeChestNextTime",
                "DailyReward_Streak", "DailyReward_LastClaimDate",
                "CreditMamie_LastClaimDate",
                "VIPStatus", "VIPExpiry", "VIPDailyClaim", "VIPWeeklyClaim"
            };
            int deleted = 0;

            foreach (var key in keys)
            {
                if (PlayerPrefs.HasKey(key))
                {
                    PlayerPrefs.DeleteKey(key);
                    deleted++;
                    Debug.Log($"[DebugReset] Deleted: {key}");
                }
            }

            PlayerPrefs.Save();
            Debug.Log($"[DebugReset] Economy reset: {deleted} key(s) deleted.");
            EditorUtility.DisplayDialog("Reset Economie",
                $"{deleted} clé(s) supprimée(s).\nCauris, vies, inventaire remis à zéro.", "OK");
        }

        // ================================================================
        //  DIAGNOSTIC
        // ================================================================

        [MenuItem("Mamie Cuisine/Debug/Afficher toutes les PlayerPrefs connues")]
        public static void DumpPlayerPrefs()
        {
            Debug.Log("═══════════════════════════════════════════");
            Debug.Log("[DebugReset] PlayerPrefs Dump:");
            Debug.Log("═══════════════════════════════════════════");

            int found = 0;

            foreach (var key in AllKeys)
            {
                if (PlayerPrefs.HasKey(key))
                {
                    // Try int first, then float, then string
                    string val = PlayerPrefs.GetString(key, "");
                    if (string.IsNullOrEmpty(val))
                    {
                        int intVal = PlayerPrefs.GetInt(key, int.MinValue);
                        if (intVal != int.MinValue)
                            val = intVal.ToString();
                        else
                            val = PlayerPrefs.GetFloat(key, float.MinValue).ToString("F2");
                    }

                    Debug.Log($"  {key} = {(val.Length > 80 ? val.Substring(0, 80) + "..." : val)}");
                    found++;
                }
            }

            // Tutorial keys (dynamic)
            for (int i = 1; i <= 10; i++)
            {
                string key = $"TutorialLevel_{i}_Complete";
                if (PlayerPrefs.HasKey(key))
                {
                    Debug.Log($"  {key} = {PlayerPrefs.GetInt(key)}");
                    found++;
                }
            }

            Debug.Log($"───────────────────────────────────────────");
            Debug.Log($"[DebugReset] Total: {found} key(s) found.");
            Debug.Log($"═══════════════════════════════════════════");
        }
    }
}

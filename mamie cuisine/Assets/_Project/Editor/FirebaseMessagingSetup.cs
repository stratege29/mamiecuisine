using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor tool that checks whether Firebase Messaging SDK is properly installed
    /// and guides the developer through setup if it's missing.
    /// Runs automatically on domain reload and is also accessible via menu.
    /// </summary>
    [InitializeOnLoad]
    public static class FirebaseMessagingSetup
    {
        private const string MESSAGING_DLL = "Firebase.Messaging.dll";
        private const string DEFINE_SYMBOL = "FIREBASE_MESSAGING";
        private const string PREF_KEY = "FirebaseMessagingSetup_Dismissed";
        private const string FIREBASE_SDK_VERSION = "13.7.0";

        static FirebaseMessagingSetup()
        {
            // Only check on explicit menu call — auto-check is too intrusive during development
            // EditorApplication.delayCall += CheckMessagingSetup;
        }

        [MenuItem("Mamie Cuisine/Firebase/Check Messaging Setup")]
        public static void CheckMessagingSetupMenu()
        {
            EditorPrefs.DeleteKey(PREF_KEY);
            CheckMessagingSetup();
        }

        [MenuItem("Mamie Cuisine/Firebase/Import Messaging Package")]
        public static void ImportMessagingPackage()
        {
            string searchPath = EditorUtility.OpenFilePanel(
                "Select FirebaseMessaging.unitypackage",
                "",
                "unitypackage");

            if (!string.IsNullOrEmpty(searchPath))
            {
                AssetDatabase.ImportPackage(searchPath, true);
            }
        }

        private static void CheckMessagingSetup()
        {
            if (EditorPrefs.GetBool(PREF_KEY, false)) return;

            bool hasDll = HasMessagingDll();
            bool hasDefine = HasDefineSymbol();

            if (hasDll && hasDefine)
            {
                // Everything is good
                return;
            }

            if (hasDll && !hasDefine)
            {
                // DLL present but define missing — auto-add it
                AddDefineSymbol(BuildTargetGroup.Android);
                AddDefineSymbol(BuildTargetGroup.iOS);
                Debug.Log($"[FirebaseMessagingSetup] Auto-added {DEFINE_SYMBOL} define symbol for Android and iOS.");
                return;
            }

            // DLL is missing — show setup dialog
            int choice = EditorUtility.DisplayDialogComplex(
                "Firebase Messaging Not Found",
                $"Firebase Messaging SDK is not installed.\n\n" +
                $"The project uses Firebase {FIREBASE_SDK_VERSION} (App, Auth, Analytics, Crashlytics).\n" +
                $"You need to import FirebaseMessaging.unitypackage (same version) for push notifications.\n\n" +
                "Download from:\nhttps://firebase.google.com/download/unity\n\n" +
                "After downloading, select 'Import Package' to add it.",
                "Import Package...",
                "Dismiss (remind later)",
                "Don't remind again");

            switch (choice)
            {
                case 0: // Import Package
                    ImportMessagingPackage();
                    break;
                case 1: // Dismiss
                    break;
                case 2: // Don't remind
                    EditorPrefs.SetBool(PREF_KEY, true);
                    break;
            }
        }

        private static bool HasMessagingDll()
        {
            // Search in Firebase/Plugins for the Messaging DLL
            string[] guids = AssetDatabase.FindAssets("Firebase.Messaging t:DefaultAsset");
            if (guids.Length > 0) return true;

            // Fallback: manual search
            string firebasePlugins = Path.Combine(Application.dataPath, "Firebase", "Plugins");
            if (Directory.Exists(firebasePlugins))
            {
                return Directory.GetFiles(firebasePlugins, MESSAGING_DLL, SearchOption.AllDirectories).Length > 0;
            }

            return false;
        }

        private static bool HasDefineSymbol()
        {
            string defines = PlayerSettings.GetScriptingDefineSymbolsForGroup(BuildTargetGroup.Android);
            return defines.Split(';').Contains(DEFINE_SYMBOL);
        }

        private static void AddDefineSymbol(BuildTargetGroup group)
        {
            string defines = PlayerSettings.GetScriptingDefineSymbolsForGroup(group);
            if (defines.Split(';').Contains(DEFINE_SYMBOL)) return;

            defines = string.IsNullOrEmpty(defines) ? DEFINE_SYMBOL : $"{defines};{DEFINE_SYMBOL}";
            PlayerSettings.SetScriptingDefineSymbolsForGroup(group, defines);
        }
    }
}

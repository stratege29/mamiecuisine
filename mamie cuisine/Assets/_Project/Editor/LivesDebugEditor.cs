using UnityEditor;
using UnityEngine;
using MamieCuisine.Gameplay;
using MamieCuisine.Utils;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Debug menu to manage lives from the Unity Editor.
    /// Menu: Mamie Cuisine → Debug → Lives
    /// </summary>
    public static class LivesDebugEditor
    {
        [MenuItem("Mamie Cuisine/Debug/Lives/Reset to Max (5)")]
        public static void ResetLives()
        {
            LivesManager.ResetToDefault();
            Debug.Log($"[LivesDebug] Lives reset to {GameConstants.MAX_LIVES}/{GameConstants.MAX_LIVES}");
        }

        [MenuItem("Mamie Cuisine/Debug/Lives/Set to 0")]
        public static void SetLivesToZero()
        {
            PlayerPrefs.SetInt("Lives_Count", 0);
            PlayerPrefs.Save();
            Debug.Log("[LivesDebug] Lives set to 0");
        }

        [MenuItem("Mamie Cuisine/Debug/Lives/Add +1 Life")]
        public static void AddOneLife()
        {
            LivesManager.AddLife(1);
            Debug.Log($"[LivesDebug] Added 1 life. Current: {LivesManager.CurrentLives}");
        }

        [MenuItem("Mamie Cuisine/Debug/Lives/Consume -1 Life")]
        public static void ConsumeOneLife()
        {
            LivesManager.ConsumeLife();
            Debug.Log($"[LivesDebug] Consumed 1 life. Current: {LivesManager.CurrentLives}");
        }

        [MenuItem("Mamie Cuisine/Debug/Lives/Show Current Status")]
        public static void ShowStatus()
        {
            int lives = LivesManager.CurrentLives;
            float nextLife = LivesManager.GetSecondsUntilNextLife();
            string timerText = nextLife < 0
                ? "Full"
                : $"{(int)(nextLife / 60)}m {(int)(nextLife % 60)}s";

            EditorUtility.DisplayDialog("Lives Status",
                $"Lives: {lives}/{GameConstants.MAX_LIVES}\n" +
                $"Next life in: {timerText}",
                "OK");
        }
    }
}

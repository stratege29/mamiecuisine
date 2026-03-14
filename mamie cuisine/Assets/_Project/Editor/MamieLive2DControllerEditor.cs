using UnityEngine;
using UnityEditor;
using MamieCuisine.UI;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Custom Inspector pour MamieLive2DController avec boutons de test
    /// </summary>
    [CustomEditor(typeof(MamieLive2DController))]
    public class MamieLive2DControllerEditor : UnityEditor.Editor
    {
        private MamieLive2DController controller;

        private void OnEnable()
        {
            controller = (MamieLive2DController)target;
        }

        public override void OnInspectorGUI()
        {
            // Afficher l'inspector par défaut
            DrawDefaultInspector();

            GUILayout.Space(20);

            // Section de test
            EditorGUILayout.LabelField("🎭 Test des Émotions", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Appuyez sur Play pour tester les émotions en temps réel.", MessageType.Info);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("😊 Happy", GUILayout.Height(40)))
            {
                controller.SetEmotion(MamieLive2DController.Emotion.Happy, true);
            }
            if (GUILayout.Button("😢 Sad", GUILayout.Height(40)))
            {
                controller.SetEmotion(MamieLive2DController.Emotion.Sad, true);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("😠 Angry", GUILayout.Height(40)))
            {
                controller.SetEmotion(MamieLive2DController.Emotion.Angry, true);
            }
            if (GUILayout.Button("😲 Surprised", GUILayout.Height(40)))
            {
                controller.SetEmotion(MamieLive2DController.Emotion.Surprised, true);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("🤔 Thinking", GUILayout.Height(40)))
            {
                controller.SetEmotion(MamieLive2DController.Emotion.Thinking, true);
            }
            if (GUILayout.Button("😐 Idle", GUILayout.Height(40)))
            {
                controller.SetEmotion(MamieLive2DController.Emotion.Idle, true);
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(10);

            // Section clignement
            EditorGUILayout.LabelField("👁️ Test du Clignement", EditorStyles.boldLabel);
            if (GUILayout.Button("Déclencher un clignement", GUILayout.Height(30)))
            {
                controller.TriggerBlink();
            }

            GUILayout.Space(10);

            // Section lip-sync
            EditorGUILayout.LabelField("🎤 Lip-Sync", EditorStyles.boldLabel);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Activer Lip-Sync"))
            {
                controller.SetLipSyncEnabled(true);
            }
            if (GUILayout.Button("Désactiver Lip-Sync"))
            {
                controller.SetLipSyncEnabled(false);
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(20);

            // Informations
            if (Application.isPlaying)
            {
                EditorGUILayout.HelpBox("✅ Mode Play actif - Les boutons de test sont fonctionnels", MessageType.Info);
            }
            else
            {
                EditorGUILayout.HelpBox("⚠️ Appuyez sur Play pour tester les animations", MessageType.Warning);
            }
        }
    }
}
